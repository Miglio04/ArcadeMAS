using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Seats and queue of an artifact that a limited number of agents, or the VR user, use at a time (Java
/// SharedAccessArtifact), child of the artifact. An arcade cabinet or the token machine has one seat, the first
/// place of the queue; a game table has one use socket per seat (useSockets, e.g. around the table), where its
/// owners stand while they use it.
/// The socket stands on the floor where the queue starts, with its forward pointing away from the artifact: the
/// first place of the queue is at the first point of the NavMesh along the forward (on the socket, if the socket
/// is on the NavMesh), the others follow every spacing metres.
/// Its trigger collider is the queue zone of the VR user: when the head of the user (the camera tagged MainCamera)
/// enters it, the user joins the queue (joinQueue); when it leaves it, the user leaves the queue (leaveQueue). With
/// use sockets, the zone has to include them, so that the user stays in the zone while using the artifact.
/// The order is decided by the Java artifact, which sends queueChanged (owner of every seat and wait list) at every
/// change: the socket then places the agents (QueueFormation), marks the place of the user and writes the state of
/// the queue on its label. The zone is outlined on the floor, so that the user can see where to stand. Agents that
/// walk to the artifact stop on a free seat or at the end of its queue (TryGetEndOfQueue, used by the movement
/// models).
/// </summary>
[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class QueueSocket : MonoBehaviour
{
    // Name of the VR user in the queue, the same as in the Java artifact.
    public const string User = "user";
    // Owner of a free seat, the same as in the Java artifact.
    private const string Free = "";

    [Tooltip("Where the owners of the artifact stand while they use it, one per seat (e.g. around a game " +
             "table); they face the artifact. If empty, the artifact has one seat: the first place of the queue.")]
    public Transform[] useSockets = new Transform[0];

    [Tooltip("Distance between two places of the queue, in metres. Keep it above the size of an agent (1 m).")]
    public float spacing = 1.2f;

    [Tooltip("Places drawn in the Scene view. The queue can grow beyond them.")]
    public int places = 4;

    [Tooltip("Seconds the head of the user can stay out of the zone before the user leaves the queue " +
             "(leaning out, turning around).")]
    public float exitDelay = 1f;

    [Tooltip("Stopping distance of the agents while they are in the queue, so that they stop on their place. " +
             "Their own value is restored when they leave the queue.")]
    public float agentStoppingDistance = 0.1f;

    [Tooltip("Text that shows the state of the queue. If empty, one is created above the first place.")]
    public TMP_Text statusLabel;

    [Tooltip("Marks the place of the user on the floor. If empty, a flat disc is created.")]
    public GameObject userMarker;

    [Tooltip("Draws the outline of the zone of the user on the floor.")]
    public bool showZoneOutline = true;

    [Tooltip("Colour of the outline of the zone, and of the marker created for the place of the user.")]
    public Color zoneOutlineColor = new Color(0.2f, 0.8f, 1f);

    [Tooltip("Width of the lines of the outline, in metres.")]
    public float zoneOutlineWidth = 0.05f;

    // Artifact of the queue (the parent with an Artifact component).
    private Artifact artifact;
    public string ArtifactName => artifact != null ? artifact.name : transform.parent.name;

    // Owner of every seat (Free if nobody sits there) and the wait list, as sent by the Java artifact.
    private string[] seatOwners;
    private readonly List<string> waitList = new List<string>();
    // Slot of every agent (and of the user) in the queue: seat i is slot i, the k-th in the wait list is slot
    // SeatCount + k (see SlotPosition).
    private readonly Dictionary<string, int> slots = new Dictionary<string, int>();

    // Seats of the artifact: one per use socket, one without them. Until the Java artifact sends its seats.
    public int SeatCount => seatOwners?.Length ?? Mathf.Max(1, useSockets.Length);
    // Seats taken now.
    public int TakenSeats => seatOwners?.Count(owner => owner != Free) ?? 0;

    // Extra line of the label, written by the artifact (e.g. the state of a match).
    private string artifactStatus = "";

    // Whether the head of the user is in the zone.
    private bool userInside;

    // Stopping distances of the agents in the queue, given back when they leave it.
    private readonly Dictionary<string, float> savedStoppingDistances = new Dictionary<string, float>();

    // Distance of the first place of the queue from the socket along the forward, found once at Play (see
    // StartOffset).
    private float? playStartOffset;

    // Finds the artifact, makes the collider a trigger and lets the user use the artifact only when the user has a
    // seat (the artifact enables it again when Java gives a seat to the user). All the seats are free at the start.
    private void Start()
    {
        artifact = GetComponentInParent<Artifact>();
        GetComponent<BoxCollider>().isTrigger = true;
        var body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        if (artifact == null)
        {
            Debug.LogWarning($"[QueueSocket] {name} has no Artifact among its parents: the queue is disabled.");
            enabled = false;
            return;
        }

        seatOwners ??= Enumerable.Repeat(Free, SeatCount).ToArray();
        artifact.SetUserInteractionEnabled(false);
        EnsureStatusLabel();
        EnsureUserMarker();
        if (showZoneOutline) CreateZoneOutline();
        UpdateUserFeedback();
    }

    #region Zone of the user

    // The head of the user enters the zone: the user joins the queue, unless it is back from a short exit.
    private void OnTriggerEnter(Collider other)
    {
        if (!enabled || !other.CompareTag("MainCamera")) return;
        CancelInvoke(nameof(LeaveQueue));
        if (userInside) return;

        userInside = true;
        JoinQueue();
    }

    // The head of the user leaves the zone: the user leaves the queue after exitDelay seconds, unless it comes back.
    private void OnTriggerExit(Collider other)
    {
        if (!enabled || !other.CompareTag("MainCamera")) return;
        Invoke(nameof(LeaveQueue), exitDelay);
    }

    // Asks the Java artifact to put the user in the queue. Sending it twice is harmless: Java ignores a user
    // already in the queue.
    private void JoinQueue()
    {
        Debug.Log($"[QueueSocket] The user joins the queue of {ArtifactName}");
        artifact.SendActionToJacamo("joinQueue");
    }

    // Asks the Java artifact to take the user out of the queue; if the user had a seat, the user's turn ends.
    private void LeaveQueue()
    {
        userInside = false;
        Debug.Log($"[QueueSocket] The user leaves the queue of {ArtifactName}");
        artifact.SendActionToJacamo("leaveQueue");
    }

    #endregion

    #region State of the queue

    /// <summary>
    /// New state of the queue, sent by the Java artifact (queueChanged): the owner of every seat, "" if the seat is
    /// free, and the wait list. It moves the agents whose place changed (QueueFormation), gives the agents that left
    /// the queue their stopping distance back, puts the user back in the queue if the user is still in the zone,
    /// and updates the label and the marker.
    /// </summary>
    public void OnQueueChanged(IList<string> owners, IList<string> newWaitList)
    {
        var previousSlots = new Dictionary<string, int>(slots);

        seatOwners = owners.Select(owner => owner ?? Free).ToArray();
        if (useSockets.Length > 0 && seatOwners.Length != useSockets.Length)
            Debug.LogWarning($"[QueueSocket] {ArtifactName} has {seatOwners.Length} seats in JaCaMo and " +
                             $"{useSockets.Length} use sockets.");

        waitList.Clear();
        slots.Clear();
        for (int seat = 0; seat < seatOwners.Length; seat++)
        {
            if (seatOwners[seat] != Free) slots[seatOwners[seat]] = seat;
        }
        foreach (var name in newWaitList)
        {
            if (slots.ContainsKey(name)) continue;
            slots[name] = seatOwners.Length + waitList.Count;
            waitList.Add(name);
        }

        Debug.Log($"[QueueSocket] Queue of {ArtifactName}: seats [{string.Join(", ", seatOwners)}], " +
                  $"waiting [{string.Join(", ", waitList)}]");

        foreach (var name in previousSlots.Keys)
        {
            if (!slots.ContainsKey(name)) RestoreStoppingDistance(name);
        }

        QueueFormation.ChangeFormation(this, slots, previousSlots);

        // Being in the zone means being in the queue: a user who has finished, or whose turn has passed on, is
        // queued again, at the end.
        if (userInside && !slots.ContainsKey(User)) JoinQueue();

        UpdateUserFeedback();
    }

    // Sets the extra line of the label (e.g. "Match in progress"); empty to remove it.
    public void SetArtifactStatus(string status)
    {
        artifactStatus = status ?? "";
        UpdateUserFeedback();
    }

    /// <summary>
    /// Position of a slot of the queue (see slots): the use socket of the seat, or the place of the queue. Without
    /// use sockets the only seat is the first place of the queue, so slot k is place k.
    /// </summary>
    public Vector3 SlotPosition(int slot)
    {
        if (useSockets.Length == 0) return PlacePosition(slot);
        if (slot < SeatCount) return SeatPosition(slot);
        return PlacePosition(slot - SeatCount);
    }

    // Position of the use socket of a seat, on the NavMesh if one is near.
    private Vector3 SeatPosition(int seat)
    {
        Transform socket = useSockets[Mathf.Min(seat, useSockets.Length - 1)];
        return OnNavMesh(socket.position);
    }

    // Position of a place of the queue: place 0 at the start of the queue, then every spacing metres along the
    // forward, on the floor. It is moved onto the NavMesh when one is near.
    public Vector3 PlacePosition(int place)
    {
        return OnNavMesh(RawPlacePosition(place));
    }

    // The nearest point of the NavMesh, within half a place; the position itself if there is none.
    private Vector3 OnNavMesh(Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, spacing / 2f, NavMesh.AllAreas))
            position = hit.position;
        return position;
    }

    // Place along the forward of the socket, without the NavMesh.
    private Vector3 RawPlacePosition(int place)
    {
        return transform.position + FlatForward() * (StartOffset + spacing * place);
    }

    // Distance along the forward from the socket to place 0. The socket of an arcade cabinet stands on its
    // AnchorPoint, which is often in the margin that the NavMesh leaves around the artifact (the radius of the
    // agents). Moving only place 0 onto the NavMesh would shorten the first gap, so the whole queue starts at the
    // first point of the NavMesh along the forward instead. At Play it is found once; in the editor at every call,
    // for the gizmos.
    private float StartOffset
    {
        get
        {
            if (!Application.isPlaying) return FindStartOffset();
            playStartOffset ??= FindStartOffset();
            return playStartOffset.Value;
        }
    }

    // First point along the forward, within one spacing, that is on the NavMesh (0 if there is none).
    private float FindStartOffset()
    {
        const float step = 0.05f;
        Vector3 forward = FlatForward();
        for (float offset = 0f; offset <= spacing; offset += step)
        {
            Vector3 point = transform.position + forward * offset;
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 0.5f, NavMesh.AllAreas)) continue;

            Vector3 shift = hit.position - point;
            shift.y = 0f;
            if (shift.magnitude <= 0.01f) return offset;
        }
        return 0f;
    }

    // Where an agent that walks to the artifact stops before requesting it: a free seat if nobody is waiting,
    // otherwise the first free place of the queue.
    public Vector3 EndOfQueue
    {
        get
        {
            int freeSeat = seatOwners != null ? System.Array.IndexOf(seatOwners, Free) : 0;
            return freeSeat >= 0 && waitList.Count == 0
                ? SlotPosition(freeSeat)
                : SlotPosition(SeatCount + waitList.Count);
        }
    }

    /// <summary>
    /// End of the queue of the target, if the target has a QueueSocket among its children. Used by the movement
    /// models, so that an agent that walks to the artifact stops on a free seat or at the end of its queue instead
    /// of on its AnchorPoint; the mind still receives reached(place, &lt;artifact&gt;).
    /// </summary>
    public static bool TryGetEndOfQueue(GameObject target, out Vector3 position)
    {
        var socket = target != null ? target.GetComponentInChildren<QueueSocket>() : null;
        if (socket == null || !socket.isActiveAndEnabled)
        {
            position = default;
            return false;
        }

        position = socket.EndOfQueue;
        return true;
    }

    // While the agent is in the queue it stops right on its place, instead of its usual stopping distance away.
    public void KeepOnPlace(GameObject agentObj)
    {
        var navAgent = agentObj.GetComponent<NavMeshAgent>();
        if (navAgent == null) return;

        if (!savedStoppingDistances.ContainsKey(agentObj.name))
            savedStoppingDistances[agentObj.name] = navAgent.stoppingDistance;
        navAgent.stoppingDistance = agentStoppingDistance;
    }

    // The agent left the queue: its own stopping distance comes back.
    private void RestoreStoppingDistance(string agentName)
    {
        if (!savedStoppingDistances.Remove(agentName, out float stoppingDistance)) return;

        var agentObj = GameObject.Find(agentName);
        var navAgent = agentObj != null ? agentObj.GetComponent<NavMeshAgent>() : null;
        if (navAgent != null) navAgent.stoppingDistance = stoppingDistance;
    }

    #endregion

    #region What the user sees

    // Shows the marker on the place of the user (hidden when the user is not in the queue) and writes the state of
    // the queue on the label.
    private void UpdateUserFeedback()
    {
        int userSlot = slots.TryGetValue(User, out int slot) ? slot : -1;

        if (userMarker != null)
        {
            userMarker.SetActive(userSlot >= 0);
            if (userSlot >= 0) userMarker.transform.position = SlotPosition(userSlot) + Vector3.up * 0.01f;
        }

        if (statusLabel != null) statusLabel.text = StatusText(userSlot);
    }

    // "Your turn" (one seat) or "Your seat", "You are number N in the queue", "In use by X, N waiting", or nothing
    // when the artifact is free; then the line of the artifact, if any.
    private string StatusText(int userSlot)
    {
        var owners = (seatOwners ?? new string[0]).Where(owner => owner != Free).ToList();
        string text;
        if (userSlot >= 0 && userSlot < SeatCount)
            text = SeatCount == 1 ? "Your turn" : "Your seat";
        else if (userSlot >= 0)
            text = $"In use by {string.Join(", ", owners)}\nYou are number {userSlot - SeatCount + 1} in the queue";
        else if (owners.Count == 0)
            text = "";
        else
            text = waitList.Count > 0
                ? $"In use by {string.Join(", ", owners)}\n{waitList.Count} waiting"
                : $"In use by {string.Join(", ", owners)}";

        if (artifactStatus == "") return text;
        return text == "" ? artifactStatus : $"{text}\n{artifactStatus}";
    }

    // Creates the label above the first place, readable from the queue, if none was assigned.
    private void EnsureStatusLabel()
    {
        if (statusLabel != null) return;

        var labelObj = new GameObject($"{ArtifactName}_QueueStatus");
        labelObj.transform.SetPositionAndRotation(
            RawPlacePosition(0) + Vector3.up * 2.3f,
            Quaternion.LookRotation(-FlatForward()));

        var text = labelObj.AddComponent<TextMeshPro>();
        text.fontSize = 2f;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(3f, 1f);
        statusLabel = text;
    }

    // Creates a flat disc for the place of the user, without collider and of the colour of the outline, if none was
    // assigned.
    private void EnsureUserMarker()
    {
        if (userMarker != null) return;

        userMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        userMarker.name = $"{ArtifactName}_UserPlace";
        Destroy(userMarker.GetComponent<Collider>());
        userMarker.transform.localScale = new Vector3(0.6f, 0.005f, 0.6f);
        userMarker.GetComponent<Renderer>().material.color = zoneOutlineColor;
        userMarker.SetActive(false);
    }

    // Outlines the zone of the user on the floor: four thin strips, without colliders, along the edges of the base of
    // the trigger collider, at the height of the floor under place 0.
    private void CreateZoneOutline()
    {
        var zone = GetComponent<BoxCollider>();
        Vector3 center = zone.center, half = zone.size / 2f;
        float bottom = center.y - half.y;
        Vector3[] corners =
        {
            transform.TransformPoint(new Vector3(center.x - half.x, bottom, center.z - half.z)),
            transform.TransformPoint(new Vector3(center.x + half.x, bottom, center.z - half.z)),
            transform.TransformPoint(new Vector3(center.x + half.x, bottom, center.z + half.z)),
            transform.TransformPoint(new Vector3(center.x - half.x, bottom, center.z + half.z)),
        };
        float floor = PlacePosition(0).y + 0.01f;

        var outline = new GameObject($"{ArtifactName}_QueueZone");
        Material material = null;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 from = corners[i], to = corners[(i + 1) % corners.Length];
            from.y = to.y = floor;

            var edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(edge.GetComponent<Collider>());
            edge.name = $"Edge{i}";
            edge.transform.SetParent(outline.transform, false);
            edge.transform.SetPositionAndRotation((from + to) / 2f, Quaternion.LookRotation(to - from));
            // Each strip is longer by one width, so that the corners are closed.
            float length = Vector3.Distance(from, to) + zoneOutlineWidth;
            edge.transform.localScale = new Vector3(zoneOutlineWidth, 0.005f, length);

            var edgeRenderer = edge.GetComponent<Renderer>();
            edgeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material == null)
            {
                material = edgeRenderer.material;
                material.color = zoneOutlineColor;
            }
            edgeRenderer.sharedMaterial = material;
        }
    }

    // Forward of the socket on the floor.
    private Vector3 FlatForward()
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
    }

    #endregion

    // Draws the seats and the places of the queue in the Scene view: the seats in green (without use sockets the
    // first place is the only seat), the places in cyan. Place 0 is drawn where the queue starts, on the NavMesh (see
    // StartOffset).
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        foreach (var socket in useSockets)
        {
            if (socket != null) Gizmos.DrawWireSphere(socket.position + Vector3.up * 0.05f, 0.3f);
        }

        int count = Mathf.Max(1, places);
        for (int i = 0; i < count; i++)
        {
            Gizmos.color = i == 0 && useSockets.Length == 0 ? Color.green : Color.cyan;
            Gizmos.DrawWireSphere(RawPlacePosition(i) + Vector3.up * 0.05f, 0.3f);
        }
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(RawPlacePosition(0), RawPlacePosition(count - 1));
    }
}
