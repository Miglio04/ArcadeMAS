using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Queue of an artifact that one agent or the VR user uses at a time (Java ExclusiveAccessArtifact: arcade
/// cabinet, token machine), child of the artifact. It stands on the floor in front of the artifact, with its
/// forward pointing away from it: place 0, the owner's, is at the first point of the NavMesh along the forward
/// (on the socket, if the socket is on the NavMesh), the others follow every spacing metres.
/// Its trigger collider is the queue zone of the VR user: when the head of the user (the camera tagged MainCamera)
/// enters it, the user joins the queue (joinQueue); when it leaves it, the user leaves the queue (leaveQueue).
/// The order is decided by the Java artifact, which sends queueChanged (owner and wait list) at every change: the
/// socket then places the agents (QueueFormation), marks the place of the user and writes the state of the queue
/// on its label. The zone is outlined on the floor, so that the user can see where to stand. Agents that walk to
/// the artifact stop at the end of its queue (TryGetEndOfQueue, used by the movement models).
/// </summary>
[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class QueueSocket : MonoBehaviour
{
    // Name of the VR user in the queue, the same as in the Java artifact.
    public const string User = "user";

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

    // Owner of the artifact ("" if free), then the wait list, as sent by the Java artifact.
    private string owner = "";
    private readonly List<string> participants = new List<string>();

    // Whether the head of the user is in the zone.
    private bool userInside;

    // Stopping distances of the agents in the queue, given back when they leave it.
    private readonly Dictionary<string, float> savedStoppingDistances = new Dictionary<string, float>();

    // Distance of place 0 from the socket along the forward, found once at Play (see StartOffset).
    private float? playStartOffset;

    // Finds the artifact, makes the collider a trigger and lets the user use the artifact only during the user's
    // turn (the artifact enables it again when Java gives the turn to the user).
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

    // Asks the Java artifact to take the user out of the queue; if it was the user's turn, the turn ends.
    private void LeaveQueue()
    {
        userInside = false;
        Debug.Log($"[QueueSocket] The user leaves the queue of {ArtifactName}");
        artifact.SendActionToJacamo("leaveQueue");
    }

    #endregion

    #region State of the queue

    /// <summary>
    /// New state of the queue, sent by the Java artifact (queueChanged): the owner, "" if the artifact is free,
    /// and the wait list. It moves the agents whose place changed (QueueFormation), gives the agents that left the
    /// queue their stopping distance back, puts the user back in the queue if the user is still in the zone, and
    /// updates the label and the marker.
    /// </summary>
    public void OnQueueChanged(string newOwner, IList<string> waitList)
    {
        var previousPlaces = new Dictionary<string, int>();
        for (int i = 0; i < participants.Count; i++) previousPlaces[participants[i]] = i;

        owner = newOwner ?? "";
        participants.Clear();
        if (owner != "") participants.Add(owner);
        foreach (var name in waitList)
        {
            if (!participants.Contains(name)) participants.Add(name);
        }

        Debug.Log($"[QueueSocket] Queue of {ArtifactName}: owner '{owner}', " +
                  $"waiting [{string.Join(", ", waitList)}]");

        foreach (var name in previousPlaces.Keys)
        {
            if (!participants.Contains(name)) RestoreStoppingDistance(name);
        }

        QueueFormation.ChangeFormation(this, participants, previousPlaces);

        // Being in the zone means being in the queue: a user who has finished, or whose turn has passed on, is
        // queued again, at the end.
        if (userInside && !participants.Contains(User)) JoinQueue();

        UpdateUserFeedback();
    }

    // Position of a place of the queue: place 0 at the start of the queue, then every spacing metres along the
    // forward, on the floor. It is moved onto the NavMesh when one is near.
    public Vector3 PlacePosition(int place)
    {
        Vector3 position = RawPlacePosition(place);
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, spacing / 2f, NavMesh.AllAreas))
            position = hit.position;
        return position;
    }

    // Place along the forward of the socket, without the NavMesh.
    private Vector3 RawPlacePosition(int place)
    {
        return transform.position + FlatForward() * (StartOffset + spacing * place);
    }

    // Distance along the forward from the socket to place 0. The socket stands on the AnchorPoint, which is often
    // in the margin that the NavMesh leaves around the artifact (the radius of the agents). Moving only place 0
    // onto the NavMesh would shorten the first gap, so the whole queue starts at the first point of the NavMesh
    // along the forward instead. At Play it is found once; in the editor at every call, for the gizmos.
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

    // First free place, where an agent that walks to the artifact stops before requesting it.
    public Vector3 EndOfQueue => PlacePosition(participants.Count);

    /// <summary>
    /// End of the queue of the target, if the target has a QueueSocket among its children. Used by the movement
    /// models, so that an agent that walks to the artifact stops at the end of its queue instead of on its
    /// AnchorPoint; the mind still receives reached(place, &lt;artifact&gt;).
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
        int userPlace = participants.IndexOf(User);

        if (userMarker != null)
        {
            userMarker.SetActive(userPlace >= 0);
            if (userPlace >= 0) userMarker.transform.position = PlacePosition(userPlace) + Vector3.up * 0.01f;
        }

        if (statusLabel != null) statusLabel.text = StatusText(userPlace);
    }

    // "Your turn", "You are number N in the queue", "In use by X, N waiting", or nothing when the artifact is free.
    private string StatusText(int userPlace)
    {
        if (owner == User) return "Your turn";
        if (userPlace > 0) return $"In use by {owner}\nYou are number {userPlace} in the queue";
        if (owner == "") return "";
        return participants.Count > 1 ? $"In use by {owner}\n{participants.Count - 1} waiting" : $"In use by {owner}";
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

    // Draws the places of the queue in the Scene view: the first one, the owner's, in green. Place 0 is drawn where
    // the queue starts, on the NavMesh (see StartOffset).
    private void OnDrawGizmos()
    {
        int count = Mathf.Max(1, places);
        for (int i = 0; i < count; i++)
        {
            Gizmos.color = i == 0 ? Color.green : Color.cyan;
            Gizmos.DrawWireSphere(RawPlacePosition(i) + Vector3.up * 0.05f, 0.3f);
        }
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(RawPlacePosition(0), RawPlacePosition(count - 1));
    }
}
