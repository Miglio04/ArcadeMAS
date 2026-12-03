using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// One script for physical doors and open passages ("varco"). A door has TWO sides: roomFront is the room on
/// the side its normal (transform.forward) points to, roomBack the opposite one. Convention: turn the door so
/// that forward points into the room, not the corridor (Front = room, Back = corridor/outside); e.g. a door
/// between corridoio_1 and stanza_101 has roomFront = stanza_101 and roomBack = corridoio_1. The names of the
/// two GameObjects are the node ids of the graph. GetRoomNameBeyondDoor tells the exploration which room lies
/// beyond the door, seen from the agent. A door between two corridor-like rooms (by keyword in their names)
/// is marked as a corridor link.
/// </summary>
public class DoorVarcoScript : MonoBehaviour
{
    // Door: it can be opened, closed and locked. Varco: an open passage.
    public enum ElementType { Door, Varco }

    [Header("Tipo fisico")]
    public ElementType elementType = ElementType.Door;

    [Header("Stato fisico")]
    public bool isOpen   = false;
    public bool isLocked = false;

    // True if the door joins two corridors (set in OnValidate).
    public bool isCorridorLink = false;

    [Header("Modello 3D (Da disattivare all'apertura)")]
    public GameObject physicalModel;

    [Header("Stanze collegate — trascina i GameObject dall'Inspector")]
    [Tooltip("GameObject della stanza/corridoio sul lato FRONT (dove punta transform.forward).\n" +
             "Orienta la porta in modo che forward punti verso la stanza.\n" +
             "Il nome del GameObject viene usato come ID nodo nel grafo.")]
    public GameObject roomFront;

    [Tooltip("GameObject della stanza/corridoio sul lato BACK (opposto al forward).\n" +
             "Tipicamente il corridoio o l'ambiente esterno.\n" +
             "Il nome del GameObject viene usato come ID nodo nel grafo.")]
    public GameObject roomBack;

    // Names taken from the GameObjects, used by the graph.
    // Never type them by hand: drag roomFront/roomBack in from the Inspector.
    public string roomNameFront => roomFront != null ? roomFront.name : gameObject.name + "_front";
    public string roomNameBack  => roomBack  != null ? roomBack.name  : gameObject.name + "_back";

    // A passage is always traversable; a door when it is open and not locked.
    public bool IsTraversable =>
        elementType == ElementType.Varco || (isOpen && !isLocked);

    // A locked door (never a passage).
    public bool IsBlocked =>
        elementType != ElementType.Varco && isLocked;

    // Geometric data, computed by the exploration at runtime.
    [HideInInspector] public float  distFromA  = -1f;
    [HideInInspector] public float  distFromB  = -1f;
    [HideInInspector] public string side       = "";
    [HideInInspector] public int    orderFW    = -1;
    [HideInInspector] public bool   discovered = false;

    // Words that make a room name a corridor (Italian and English).
    private static readonly string[] corridorKeywords = {
    "corridoio", "corridor", "disimpegno", "ingresso", "entrance", "entry",
    "atrio", "hall", "hallway", "lobby", "pianerottolo", "landing",
    "ballatoio", "galleria", "passaggio", "passage"
    };

    // True if the name contains one of the keywords.
    private bool IsCorridorLike(string roomName)
    {
        string lower = roomName.ToLower();
        foreach (var keyword in corridorKeywords)
            if (lower.Contains(keyword)) return true;
        return false;
    }

    // Room BEYOND the door, seen from the agent.
    // dot = dot(transform.forward, (agentPos - doorPos))
    //   dot >= 0: the agent is on the FRONT side -> it enters BACK
    //   dot < 0:  the agent is on the BACK side  -> it enters FRONT
    public string GetRoomNameBeyondDoor(Vector3 agentPos)
    {
        Vector3 toAgent = (agentPos - transform.position).normalized;
        float   dot     = Vector3.Dot(transform.forward, toAgent);
        return dot >= 0f ? roomNameBack : roomNameFront;
    }

    // Room on the side of the agent
    // (the "from" node of the edge in the graph)
    public string GetRoomNameAgentSide(Vector3 agentPos)
    {
        Vector3 toAgent = (agentPos - transform.position).normalized;
        float   dot     = Vector3.Dot(transform.forward, toAgent);
        return dot >= 0f ? roomNameFront : roomNameBack;
    }

    
    // Opens the door (the Door animation if the model has one, otherwise the model is hidden).
    // False if it is locked; a passage is always open.
    public bool TryOpen()
{
    if (elementType == ElementType.Varco) return true;
    if (isLocked) return false;

    isOpen = true;

    if (physicalModel != null)
    {
        var doorScript = physicalModel.GetComponent<DoorScript.Door>();
        if (doorScript != null)
            doorScript.open = true;
        else
            physicalModel.SetActive(false);
    }

    NotifyPhysicalStateChanged();
    return true;
}

    // Closes the door and shows its model again.
    public void Close()
    {
        if (elementType == ElementType.Varco) return;
        
        isOpen = false;
        
        
        if (physicalModel != null)
        {
            physicalModel.SetActive(true);
        }

        NotifyPhysicalStateChanged();
    }

    // Called when the door opens or closes.
    private void NotifyPhysicalStateChanged()
    {
        // The DoorVarcoArtifactBridge polls isOpen/isLocked every frame
        // and notifies JaCaMo by itself when they change.
        // Nothing to do here: the bridge takes care of it.
        // This method is only a hook for future extensions.
    }

    // Forgets the data of the exploration.
    public void ResetExplorationData()
    {
        distFromA  = -1f;
        distFromB  = -1f;
        side       = "";
        orderFW    = -1;
        discovered = false;
    }

    // NavMesh distance from a point to the door (straight distance if there is no complete path).
    public float NavMeshDistanceTo(Vector3 from)
    {
        var path = new NavMeshPath();
        if (NavMesh.CalculatePath(from, transform.position, NavMesh.AllAreas, path)
            && path.status == NavMeshPathStatus.PathComplete)
        {
            float d = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                d += Vector3.Distance(path.corners[i-1], path.corners[i]);
            return d;
        }
        return Vector3.Distance(from, transform.position);
    }

  

    // A passage is always open; a door between two corridor-like rooms becomes a corridor link.
    private void OnValidate()
    {
        if (elementType == ElementType.Varco)
        {
            isOpen   = true;
            isLocked = false;
        }

       if (roomFront != null && roomBack != null)
        {
            if (IsCorridorLike(roomFront.name) && IsCorridorLike(roomBack.name))
                isCorridorLink = true;
        }
    }
}
