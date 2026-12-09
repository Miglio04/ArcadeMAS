using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using script.avatar;

/// <summary>
/// Finds the room the agent starts in and tells the mind (current_room, through AgentJacamoBridge). At start
/// it checks the room collider it stands in, turns 360 degrees so the vision cone sees the rooms around, and
/// picks that room or the nearest room seen. The room is sent every 3 seconds for 10 seconds; after an
/// arrival, the node reached is sent instead.
/// </summary>
public class LocalizationTest : MonoBehaviour
{
    public VisionCone visionCone;   // vision cone of THIS avatar (set in the Inspector)

    [Header("Localization through colliders")]
    public LayerMask roomColliderMask;   // "RoomNode" layer (= roomNodeLayers of the cone)
    public float searchRadius = 100f;    // radius to search for room colliders in

    // Rooms seen by the cone (name -> position), current room and bridge to the mind.
    private Dictionary<string, Vector3> seenRooms = new Dictionary<string, Vector3>();
    private string currentRoom = null;
    private AgentJacamoBridge _bridge;
    
    // Current room, readable and settable by other scripts.
    public string CurrentRoom => currentRoom;

    private bool _explorationEnded = false;
    
    public void SetCurrentRoom(string roomId)
    {
        currentRoom = roomId;
    }

    private void Awake()
    {
        ExplorationManager.OnExplorationEnded += OnExplorationEnded;
    }

    private void OnExplorationEnded()
    {
        _explorationEnded = true;
    }

    // Listens to the rooms seen by the cone and starts the localization.
    void Start()
    {
        // if there is no ExplorationManager in the scene, the scene was already explored
        _explorationEnded = _explorationEnded || !ExplorationManager.Instance; 
        
        if (visionCone != null) visionCone.OnRoomNodeVisible += OnRoomSeen;
        _bridge = GetComponent<AgentJacamoBridge>();
        
        // Localizes once at start
        RunLocalization();
    }

    // Stops listening to the cone.
    void OnDestroy()
    {
        ExplorationManager.OnExplorationEnded -= OnExplorationEnded;
        if (visionCone != null) visionCone.OnRoomNodeVisible -= OnRoomSeen;
    }

    // Localizes again; other scripts can call it when needed.
    public void RunLocalization()
    {
        StopAllCoroutines(); // Stops any previous search and sending
        seenRooms.Clear();   // Forgets the rooms seen before
        StartCoroutine(LocalizeRoutine());
    }
    // Sets the room known by ExplorationManager and sends it at once. It skips the cone and the retry
    // coroutine, so a stale LastArrivedNode cannot overwrite the right node at the end of the exploration.
    public void ForceCurrentRoomAndSend(string roomId)
    {
        if (string.IsNullOrEmpty(roomId)) return;

        StopAllCoroutines();   // stops any previous sending (the one at start)
        seenRooms.Clear();
        currentRoom = roomId;

        Debug.Log($"[Localization] current_room updated at the end of the exploration = {roomId}");
        _bridge?.SendCurrentRoom(roomId);
    }

    // Room node seen by the cone: kept if it is really in sight.
    private void OnRoomSeen(string roomName, Vector3 position)
    {
        if (visionCone == null) return;

        GameObject go = ResolveRoomNode(roomName, position);
        if (go == null) return; 
        if (!visionCone.IsInSight(go)) return; 

        if (!seenRooms.ContainsKey(roomName))
        {
            seenRooms[roomName] = position;
        }
    }

    // GameObject of the room node at that position.
    private GameObject ResolveRoomNode(string roomName, Vector3 position)
    {
        Collider[] near = Physics.OverlapSphere(
            position, 0.2f, roomColliderMask, QueryTriggerInteraction.Collide);

        foreach (var c in near)
            if (c.gameObject.name == roomName)
                return c.gameObject;

        return null;
    }

    // Coroutine of the localization: collider, 360-degree turn, choice of the room, sending.
    private IEnumerator LocalizeRoutine()
    {
        // Wait for the exploration to end
        while (!_explorationEnded)
            yield return null;
        yield return new WaitForSeconds(1f);

        // Room collider the agent stands in, before turning
        Collider[] overlapping = Physics.OverlapSphere(
            transform.position, 0.1f, roomColliderMask, QueryTriggerInteraction.Collide);
        string insideCollider = overlapping.Length > 0 ? overlapping[0].gameObject.name : null;

        // 360 degrees, so every room around enters the cone
        float rotated = 0f;
        float speed = 90f;
        while (rotated < 360f)
        {
            float step = speed * Time.deltaTime;
            transform.Rotate(0, step, 0);
            rotated += step;
            yield return null;
        }

        // waits until at least one room is seen
        float timeout = 5f;
        while (seenRooms.Count == 0 && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        // The collider the agent stands in, if any; otherwise the nearest room seen
        if (insideCollider != null)
        {
            currentRoom = insideCollider;
            Debug.Log($"[Localization] Inside collider: {currentRoom}");
        }
        else
        {
            if (seenRooms.Count == 0) yield break;
            currentRoom = NearestVisibleRoomByCollider();
        }

        if (currentRoom == null) yield break;
    
        Debug.Log($"[Localization] Current room = {currentRoom}");
        
        // Sends it repeatedly (10 seconds in all)
        StartCoroutine(SendRoomDataWithRetries());
    }

    // Among the rooms SEEN by the cone, the nearest one by distance from its collider (from its position if no collider is found).
    private string NearestVisibleRoomByCollider()
    {
        Collider[] cols = Physics.OverlapSphere(
            transform.position, searchRadius, roomColliderMask, QueryTriggerInteraction.Collide);

        string best = null;
        float minDist = float.MaxValue;

        foreach (var col in cols)
        {
            if (!seenRooms.ContainsKey(col.gameObject.name)) continue;

            Vector3 cp = col.ClosestPoint(transform.position);
            float d = Vector3.Distance(transform.position, cp);

            if (d < minDist)
            {
                minDist = d;
                best = col.gameObject.name;   
                if (d == 0f) break;           
            }
        }

        if (best == null)
        {
            foreach (var kv in seenRooms)
            {
                float d = Vector3.Distance(transform.position, kv.Value);
                if (d < minDist) { minDist = d; best = kv.Key; }
            }
        }

        return best;
    }

    // Sends the current room every 3 seconds for 10 seconds (the last node reached, if any).
    private IEnumerator SendRoomDataWithRetries()
    {
        float elapsed = 0f;
        float maxDuration = 10f; // maximum duration of the attempts

        while (elapsed <= maxDuration)
        {
            string roomToSend = _bridge?.LastArrivedNode ?? currentRoom;

            if (roomToSend != null)
            {
                _bridge?.SendCurrentRoom(roomToSend);
            }

            yield return new WaitForSeconds(3f);
            elapsed += 3f;
        }
    }
}