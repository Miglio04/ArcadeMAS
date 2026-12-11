using System.Collections.Generic;
using script.avatar.ExplorationHelpers;
using UnityEngine;

/// <summary>
/// Vision cone of the explorer: a subclass of VisionCone (left unchanged) that is both the visual sensor for
/// corridors and doors (the old VisionCone v2) and the door detector of the transit from A to B (the old
/// DoorSensor). On top of the base cone it adds:
/// 1. exploration mode: SetExplorationMode(true/false), called by ExplorationManager; when false the cone
///    does nothing new (JaCaMo planning);
/// 2. corridor poles: scans the "corridor" layer and raises OnCorridorPoleVisible once per pole;
/// 3. doors in a room: scans the "doors" layer while turning 360 degrees in a room (inRoomMode) and raises
///    OnDoorVisibleInRoom;
/// 4. transit scan: between StartTransitScan (pole A) and StopTransitScan (pole B) it finds the doors along
///    the corridor, computes distFromA, distFromB, side and orderFW, and raises OnDoorDiscovered;
/// 5. objects: artifacts on objectLayers are reported once (OnDiscoveredObject and BeliefTransmitter), and
///    again when seen in another room.
/// Inspector: doorLayers ("doors"), corridorLayers ("corridor"), objectLayers, occlusionLayers (walls),
/// explorationMode (initial value), transitScanFrequency (scans per second during the transit).
/// ExplorationManager subscribes to the events, enables the exploration mode at start and starts/stops the
/// transit scan at the poles.
/// </summary>

[ExecuteInEditMode]
public class ExplorationVisionCone : VisionCone
{
    // Extra layers (the base already has "layers" and "occlusionLayers")
    [Header("Exploration layers")]
    public LayerMask doorLayers;        // layer "doors"    — DoorVarcoScript
    public LayerMask corridorLayers;    // layer "corridor" — CorridorPoleScript
    public LayerMask objectLayers; 

    [Header("Mode")]
    public bool explorationMode = false;

    [Header("Transit A→B (formerly DoorSensor)")]
    public int transitScanFrequency = 10;

    // Internal state: main scan (own timers, those of the base are private)
    private float exploScanInterval;
    private float exploScanTimer;

    // Internal state: poles already reported, and data of the exploration
    private HashSet<string>     reportedPoles = new HashSet<string>();
    private ExplorationData  explorationData;

    // Internal state: transit scan (formerly DoorSensor)
    private bool      isTransitScanning    = false;
    private Vector3   transitPoleAPos;
    private Vector3   transitPoleBPos;
    private string    transitCorridorId;
    private int       transitFwCounter     = 1;
    private HashSet<string> transitSeen    = new HashSet<string>();
    private float     transitScanInterval;
    private float     transitScanTimer;

    // Static events
    /// <summary>
    /// The agent sees a corridor pole not reported yet.
    /// ExplorationManager listens to walk to it.
    /// </summary>
    public static new event System.Action<string, string, Vector3> OnCorridorPoleVisible;

    /// <summary>
    /// The agent sees a door/passage while turning 360 degrees in a room.
    /// ExplorationManager listens to add the edge to the graph.
    /// </summary>
    public static new event System.Action<DoorVarcoScript> OnDoorVisibleInRoom;

    /// <summary>
    /// Door found during the transit from A to B (formerly DoorSensor.OnDoorDiscovered).
    /// ExplorationManager listens to register it in the graph.
    /// </summary>
    public static event System.Action<DoorVarcoScript, string, int> OnDoorDiscovered;

    /// <summary>
    /// Object discovered during exploration: id, room, type, port, position.
    /// </summary>
    public static event System.Action<string, string, string, int, float, float, float> OnDiscoveredObject;

    // Unity lifecycle.
    // NOTE: Start() and Update() of the base VisionCone are private, so base.Start() / base.Update()
    // cannot be called. Everything needed is set up again here, with the inherited public fields
    // (distance, angle, height, scanFrequency).

    protected new void Start()
    { 
        root = transform.parent.gameObject;
        mainAvatarScript = root.GetComponent<AgentAvatarWithEyesAndVoice>();
        // Same job as VisionCone.Start() (private in the base)
        explorationData = transform.parent?.GetComponent<ExplorationData>();
        // Own timer fields (those of the base are private)
        exploScanInterval   = 1f / Mathf.Max(1, scanFrequency);
        transitScanInterval = 1f / Mathf.Max(1, transitScanFrequency);
    }

    protected new void Update()
{
    if (!Application.IsPlaying(gameObject)) return;

    // Calls the Scan() of the base, for roomNodeLayers and OnRoomNodeVisible.
    // Needed because base.Update() is private and hidden here with new, so the
    // base Scan() would never run without this line.
    Scan();

    if (explorationMode)
    {
        exploScanTimer -= Time.deltaTime;
        if (exploScanTimer < 0f)
        {
            exploScanTimer += exploScanInterval;
            ScanForCorridorPoles();
            ScanForRoomObjects();
            if (explorationData != null && explorationData.inRoomMode)
                ScanForDoorsInRoom();
        }
    }

    if (isTransitScanning)
    {
        transitScanTimer -= Time.deltaTime;
        if (transitScanTimer <= 0f)
        {
            transitScanTimer = transitScanInterval;
            TransitScan();
        }
    }
}

    // Public API: exploration mode
    /// <summary>
    /// Turns the exploration sensor on or off (off also forgets the poles reported).
    /// Called by ExplorationManager. During JaCaMo planning
    /// the cone is off (explorationMode = false).
    /// </summary>
    public void SetExplorationMode(bool active)
    {
        explorationMode = active;
        if (!active) reportedPoles.Clear();
        Debug.Log($"[ExplorationVisionCone] explorationMode = {active}");
    }

    /// <summary>
    /// Forgets the poles reported.
    /// Called by ExplorationManager when a new corridor starts.
    /// </summary>
    public void ResetPoleMemory() => reportedPoles.Clear();

    // Public API: transit scan (formerly DoorSensor)
    /// <summary>
    /// Starts scanning for doors during the transit from A to B.
    /// Called by ExplorationManager when the agent touches pole A.
    /// </summary>
    public void StartTransitScan(Vector3 poleA, Vector3 poleB, string corridorId)
    {
        transitPoleAPos     = poleA;
        transitPoleBPos     = poleB;
        transitCorridorId   = corridorId;
        isTransitScanning   = true;
        transitFwCounter    = 1;
        transitSeen.Clear();
        Debug.Log($"[ExplorationVisionCone] TransitScan started for {corridorId}");
    }

    /// <summary>
    /// Stops the transit scan.
    /// Called by ExplorationManager when the agent touches pole B.
    /// </summary>
    public void StopTransitScan()
    {
        isTransitScanning = false;
        Debug.Log("[ExplorationVisionCone] TransitScan stopped.");
    }

    // Scan: corridor poles in sight, each reported once.
    private void ScanForCorridorPoles()
    {
        Collider[] buffer = new Collider[50];
        int count = Physics.OverlapSphereNonAlloc(
            transform.position, distance, buffer,
            corridorLayers, QueryTriggerInteraction.Collide);

        for (int i = 0; i < count; i++)
        {
            var go   = buffer[i].gameObject;
            var pole = go.GetComponent<CorridorPoleScript>();
            if (pole == null) continue;

            string key = $"{pole.corridorId}_{pole.poleId}";
            if (reportedPoles.Contains(key)) continue;
            if (!IsInSight(go)) continue;

            reportedPoles.Add(key);
            Debug.Log($"[ExplorationVisionCone] Pole visible: {key}");
            OnCorridorPoleVisible?.Invoke(pole.corridorId, pole.poleId, go.transform.position);
        }
    }

    // Scan: doors not discovered yet, in sight from inside a room (while turning 360 degrees).
    private void ScanForDoorsInRoom()
{
    Collider[] buffer = new Collider[50];
    int doorCount = Physics.OverlapSphereNonAlloc(
        transform.position, distance, buffer,
        doorLayers, QueryTriggerInteraction.Collide);

    for (int i = 0; i < doorCount; i++)
    {
        var go = buffer[i].gameObject;
        var door = go.GetComponentInParent<DoorVarcoScript>();
        if (door == null) continue;
        if (door.discovered) continue;
        if (!IsInSight(go)) continue;

        OnDoorVisibleInRoom?.Invoke(door);
    }
}

    // Scan: doors along the corridor during the transit from A to B (formerly DoorSensor).
    private void TransitScan()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position, distance,
            doorLayers
        );

        foreach (Collider col in hits)
        {
            var door = col.GetComponentInParent<DoorVarcoScript>();
            if (door == null) continue;

            string doorName = door.gameObject.name;
            if (transitSeen.Contains(doorName)) continue;

            // Distance filter: skips doors beyond pole B
            float dAgentToB    = Vector3.Distance(transform.position, transitPoleBPos);
            float dAgentToDoor = Vector3.Distance(transform.position, door.transform.position);
            if (dAgentToDoor > dAgentToB + 0.55f) continue;

            // Geometry
            door.distFromA  = door.NavMeshDistanceTo(transitPoleAPos);
            door.distFromB  = door.NavMeshDistanceTo(transitPoleBPos);
            door.orderFW    = transitFwCounter;
            door.discovered = true;

            // Side: cross product of agent forward × direction of the door
            Vector3 toDoor = (door.transform.position - transform.position).normalized;
            Vector3 cross  = Vector3.Cross(transform.forward, toDoor);
            door.side = cross.y >= 0 ? "RIGHT" : "LEFT";

            transitSeen.Add(doorName);
            
            Debug.Log($"[ExplorationVisionCone] seen door: {doorName}");

            // Notifies ExplorationManager
            OnDoorDiscovered?.Invoke(door, transitCorridorId, transitFwCounter);
            transitFwCounter++;

            Debug.Log($"[ExplorationVisionCone] Transit door: {doorName} " +
                      $"dA={door.distFromA:F1} dB={door.distFromB:F1} " +
                      $"side={door.side} fw={door.orderFW}");
        }
    }

    // IsInSight with the exploration layers: within the angle, and not hidden by walls or by
    // another door (the target door itself and the corridor poles do not hide anything).
    // The base uses the generic "layers" (shops); this one is consistent with v2.

    public new bool IsInSight(GameObject targetObj)
{
    Vector3 origin = transform.position;
    origin.y += height / 2f;

    Vector3 dest = targetObj.transform.position;
    dest.y = origin.y;

    Vector3 direction = dest - origin;
    float dist = direction.magnitude;

    if (Vector3.Angle(direction, transform.forward) > angle) return false;

    RaycastHit hit;
    if (Physics.Raycast(origin, direction.normalized, out hit, dist,
                        occlusionLayers | doorLayers))
    {
        if (hit.collider.gameObject != targetObj)
        {
            // Ignores the collider of the target door itself and its children
            if (hit.collider.GetComponentInParent<DoorVarcoScript>() == 
                targetObj.GetComponentInParent<DoorVarcoScript>())
                return true;
                
            if (hit.collider.GetComponentInParent<CorridorPoleScript>() == null)
                return false;
        }
    }
    return true;
}

// Artifacts already seen, and the room each one was last seen in.
private HashSet<string> _seenObjects = new HashSet<string>();
private Dictionary<string, string> _lastSeenRoom = new Dictionary<string, string>();

// Scan: artifacts in sight. A new one is reported to ExplorationManager and to the mind
// (BeliefTransmitter); one seen again in another room is reported to ExplorationManager only.
private void ScanForRoomObjects()
{
    Collider[] buffer = new Collider[50];
    int count = Physics.OverlapSphereNonAlloc(
        transform.position, distance, buffer,
        objectLayers, QueryTriggerInteraction.Collide);

    for (int i = 0; i < count; i++)
    {
        // any Artifact (formerly RoomObjectArtifact)
        var artifact = buffer[i].GetComponent<Artifact>();
        if (artifact == null) continue;
        if (!IsInSight(buffer[i].gameObject)) continue;

        string id     = artifact.gameObject.name;
        string roomId = artifact.roomId;

        if (!_seenObjects.Contains(id))
        {
            Debug.Log($"[EVC] '{id}' SEEN in '{roomId}'");

            OnDiscoveredObject?.Invoke(
                id, roomId, artifact.ArtifactType.ToString(),
                int.Parse(artifact.port),
                artifact.transform.position.x,
                artifact.transform.position.y,
                artifact.transform.position.z);

            var bt = transform.parent?.GetComponent<BeliefTransmitter>();
            bt?.SendRoomObjectDiscovered(
                id, roomId, artifact.ArtifactType.ToString(),
                int.Parse(artifact.port),
                artifact.transform.position.x,
                artifact.transform.position.y,
                artifact.transform.position.z);

            _seenObjects.Add(id);
            _lastSeenRoom[id] = roomId;
        }
        else if (_lastSeenRoom.TryGetValue(id, out var lastRoom) && lastRoom != roomId)
        {
            OnDiscoveredObject?.Invoke(
                id, roomId, artifact.ArtifactType.ToString(),
                int.Parse(artifact.port),
                artifact.transform.position.x,
                artifact.transform.position.y,
                artifact.transform.position.z);

            _lastSeenRoom[id] = roomId;
        }
    }
}

}
