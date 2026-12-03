using System.Collections.Generic;using System.Collections.Generic;using System.Collections.Generic;
using script.environment;
using UnityEngine;

// Topological graph of one floor (v3).
// LEVEL 1 (floor): every corridor has TWO pole nodes, A and B.
//   corridorX_A ──[central_corridorX]──► corridorX_B
//   corridorX_A ──[fw_door]──► door    (distFromA, orderFW per side)
//   corridorX_B ──[bw_door]──► door    (distFromB, orderBW per side)
//   - orderFW and orderBW are PER SIDE (RIGHT and LEFT numbered apart),
//     e.g. bathroom=fw2R, bedroom=fw1R, kitchen=fw1L, with no gaps
//   - explorationOrder: real order of visit from pole B,
//     computed by ComputeExplorationOrder (clustering + R/L zigzag)
//   - NextCorridorEdgeToInspect uses only explorationOrder
// LEVEL 2 (room): room node with edges towards doors/passages.
//   roomNode ──[door]──► door      (navMeshDist, greedy)

// Types of node, state of an edge, state of a door and types of edge.
public enum NodeType  { Unknown, CorridorPoleA, CorridorPoleB, Room }
public enum EdgeState { Discovered, Explored }
public enum DoorState { Open, Closed, Locked }
public enum EdgeType  { Central, DoorFW, DoorBW, Door, Segment }

// Base node: id, type, position and outgoing edges.
[System.Serializable]
public abstract class GraphNode
{
    public string   id;
    public NodeType type;
    public Vector3  position;
    public bool     fullyExplored;

    public List<GraphEdge> edges = new List<GraphEdge>();

    /// <summary>
    /// True after the agent has really turned 360 degrees in this room. It tells the nodes added by code
    /// (e.g. ExecuteFloorChange) from the nodes really visited, so that "LOOP AVOIDED" does not block
    /// the way in.
    /// </summary>
    public bool physicallyVisited = false;

    // New node, not explored yet.
    protected GraphNode(string id, NodeType type, Vector3 position)
    {
        this.id       = id;
        this.type     = type;
        this.position = position;
        fullyExplored = false;
    }

    // True if one of its edges is not explored yet.
    public bool HasUnexploredEdges()
    {
        foreach (var e in edges)
            if (e != null && e.state == EdgeState.Discovered) return true;
        return false;
    }

    // Number of edges.
    public int EdgeCount => edges.Count;
}

// Room node.
[System.Serializable]
public class RoomNode : GraphNode
{
    // Room node at position.
    public RoomNode(string id, Vector3 position)
        : base(id, NodeType.Room, position) { }
}

// Corridor pole node (A or B).
[System.Serializable]
public class CorridorPoleNode : GraphNode
{
    public string corridorId;
    public string poleLabel;  // "A" or "B"

    // Pole of the corridor corridorId.
    public CorridorPoleNode(string id, NodeType type, Vector3 position,
                             string corridorId, string poleLabel)
        : base(id, type, position)
    {
        this.corridorId = corridorId;
        this.poleLabel  = poleLabel;
    }
}

// Edge from a node: towards a door (corridor or room), the central edge of a corridor, or a segment
// between two corridors.
[System.Serializable]
public class GraphEdge
{
    public string    id;
    public string    fromNodeId;
    public string    toNodeId;
    public EdgeState state;
    public EdgeType  edgeType;
    public DoorState doorState;
    public bool      isPhysical;
    public string    side;
    public float     distFromA;
    public float     distFromB;
    public int       orderFW;           // rank on its side from A (1 = first on that side)
    public int       orderBW;           // rank on its side from B (1 = first on that side)
    public int       explorationOrder;  // real order of visit from pole B
    public float     navMeshDist;
    public Vector3   position;

    public bool isCorridorLink; // added for passages that link two corridors; otherwise the structure of the graph changed

    public string doorName;
    // New edge, discovered and not explored; a physical door starts closed.
    public GraphEdge(string id, string fromNodeId, bool isPhysical,
                     EdgeType edgeType, Vector3 position)
    {
        this.id         = id;
        this.fromNodeId = fromNodeId;
        this.isPhysical = isPhysical;
        this.edgeType   = edgeType;
        this.position   = position;
        this.state      = EdgeState.Discovered;
        this.doorState  = isPhysical ? DoorState.Closed : DoorState.Open;
        this.toNodeId   = null;
    }
}

/// <summary>
/// Topological graph of one floor, built during the exploration: nodes by id, the DFS stack of the visit
/// (EnterNode/Backtrack), the orders of the corridor doors, and the queries of IGraphReader.
/// </summary>
public class TopologicalGraph : IGraphReader
{
    // Nodes by id, DFS stack of the visit, and current node.
    private Dictionary<string, GraphNode> nodes = new Dictionary<string, GraphNode>();
    private Stack<string> explorationStack       = new Stack<string>();

    public string CurrentNodeId { get; private set; }

    // Adds a room node (or returns the existing one).
    public RoomNode AddRoomNode(string id, Vector3 position)
    {
        if (string.IsNullOrEmpty(id))
        {
            Debug.LogWarning("[Graph] AddRoomNode: id nullo/vuoto ignorato.");
            return null;
        }
        if (nodes.TryGetValue(id, out _))
            return nodes[id] as RoomNode;

        var node = new RoomNode(id, position);
        nodes[id] = node;
        Debug.Log($"[Graph] Nodo aggiunto: {id} (Room)");
        return node;
    }

    // Adds a node (as a room node) unless it exists.
    public GraphNode AddNode(string id, NodeType type, Vector3 position)
    {
        if (string.IsNullOrEmpty(id))
        {
            Debug.LogWarning("[Graph] AddNode: id nullo/vuoto ignorato.");
            return null;
        }
        if (nodes.ContainsKey(id)) return nodes[id];
        return AddRoomNode(id, position);
    }

    // Creates pole A + pole B + central edge (idempotent)
    public (GraphNode poleA, GraphNode poleB) AddCorridorPoles(
        string corridorId, Vector3 posA, Vector3 posB, float centralLength)
    {
        string idA = $"{corridorId}_A";
        string idB = $"{corridorId}_B";

        GraphNode nodeA, nodeB;
        if (!nodes.ContainsKey(idA))
        {
            var poleA = new CorridorPoleNode(idA, NodeType.CorridorPoleA, posA, corridorId, "A");
            nodes[idA] = poleA;
            nodeA = poleA;
            Debug.Log($"[Graph] Nodo aggiunto: {idA} (CorridorPoleA)");
        }
        else nodeA = nodes[idA];

        if (!nodes.ContainsKey(idB))
        {
            var poleB = new CorridorPoleNode(idB, NodeType.CorridorPoleB, posB, corridorId, "B");
            nodes[idB] = poleB;
            nodeB = poleB;
            Debug.Log($"[Graph] Nodo aggiunto: {idB} (CorridorPoleB)");
        }
        else nodeB = nodes[idB];

        string centralId = $"central_{corridorId}";
        if (nodeA != null && nodeA.edges.Find(e => e?.id == centralId) == null)
        {
            var central = new GraphEdge(centralId, idA, false, EdgeType.Central, posB)
            {
                toNodeId  = idB,
                distFromA = centralLength,
                state     = EdgeState.Discovered
            };
            nodeA.edges.Add(central);
            Debug.Log($"[Graph] Arco centrale: {idA}→{idB} len={centralLength:F1}");
        }

        return (nodeA, nodeB);
    }

    // Door edges of a corridor: FW (from A) and BW (from B); the poles must exist. The orders are not
    // passed in: ComputeForwardOrders / ComputeBackwardOrders compute them per side.
    public void AddDoorEdges(string corridorId, string doorId, bool isPhysical,
                             Vector3 doorPos, string side,
                             float distFromA, float distFromB, bool isCorridorLink = false)
    {
        string idA = $"{corridorId}_A";
        string idB = $"{corridorId}_B";

        if (!nodes.ContainsKey(idA) || !nodes.ContainsKey(idB))
        {
            Debug.LogWarning($"[Graph] AddDoorEdges: poli {corridorId} non ancora creati!");
            return;
        }

        var nodeA = nodes[idA];
        var nodeB = nodes[idB];

        // FW edge: pole A → door
        string fwId = $"fw_{doorId}";
        if (nodeA.edges.Find(e => e?.id == fwId) == null)
        {
            nodeA.edges.Add(new GraphEdge(fwId, idA, isPhysical, EdgeType.DoorFW, doorPos)
            {
                toNodeId  = doorId,
                side      = side,
                distFromA = distFromA,
                distFromB = distFromB,
                orderFW   = 0,   // set by ComputeForwardOrders()
                 isCorridorLink = isCorridorLink,
                  doorName       = doorId 
            });
        }

        // BW edge: pole B → door
        string bwId = $"bw_{doorId}";
        string bwSide = (side == "LEFT") ? "RIGHT" : "LEFT";
        if (nodeB.edges.Find(e => e?.id == bwId) == null)
        {
            nodeB.edges.Add(new GraphEdge(bwId, idB, isPhysical, EdgeType.DoorBW, doorPos)
            {
                toNodeId       = doorId,
                side           = bwSide,   // opposite to the FW side
                distFromA      = distFromA,
                distFromB      = distFromB,
                orderBW        = 0,
                isCorridorLink = isCorridorLink,
                 doorName       = doorId 
            });
        }

        Debug.Log($"[Graph] DoorEdges: {corridorId}↔{doorId} side={side} dA={distFromA:F1} dB={distFromB:F1}");
    }

    // Edge from a room node to a door (found while turning 360 degrees inside); the existing one if any
    public GraphEdge AddRoomDoorEdge(string fromNodeId, string doorId, bool isPhysical,
                                     Vector3 doorPos, float navMeshDist, string toNodeId = null)
    {
        if (!nodes.ContainsKey(fromNodeId)) return null;
        var node  = nodes[fromNodeId];
        string eid = $"{doorId}";

        var existing = node.edges.Find(e => e?.id == eid);
        if (existing != null) return existing;
        var edge = new GraphEdge(eid, fromNodeId, isPhysical, EdgeType.Door, doorPos)
        {
            navMeshDist = navMeshDist,
            toNodeId    =  toNodeId ?? doorId,   // toNodeId if given
             doorName       = doorId 
        };
        node.edges.Add(edge);

        Debug.Log($"[Graph] Door: {fromNodeId}→{doorId}->{toNodeId} navDist={navMeshDist:F1}");
        return edge;
    }

    // Segment edge from the end of corridor N to the start of corridor N+1 (explored at once)
    public GraphEdge AddSegmentArc(string fromNodeId, string toNodeId,
                            float distance = 0.5f, string doorName = null,
                            Vector3 doorPos = default)
    {
        if (!nodes.ContainsKey(fromNodeId)) return null;
        var fromNode = nodes[fromNodeId];

        // Resolve doorName before building the id
        if (doorName == null)
        {
            var linkEdge = fromNode.edges.Find(
                e => e != null && e.isCorridorLink && e.state == EdgeState.Explored);
            doorName = linkEdge?.doorName ?? "";
        }

        // The id uses the name of the passage, if known
        string segId = !string.IsNullOrEmpty(doorName)
            ? $"seg_{doorName}"
            : $"seg_{fromNodeId}_to_{toNodeId}";

        if (fromNode.edges.Find(e => e?.id == segId) != null) return null;

        var toNode = nodes.ContainsKey(toNodeId) ? nodes[toNodeId] : null;

       var edge = new GraphEdge(segId, fromNodeId, false, EdgeType.Segment,
                        doorPos != default ? doorPos : toNode?.position ?? Vector3.zero)
        {
            toNodeId  = toNodeId,
            distFromA = distance,
            state     = EdgeState.Explored,
            doorName  = doorName,
            isCorridorLink = true
        };
        fromNode.edges.Add(edge);

        string doorLabel = !string.IsNullOrEmpty(doorName) ? $" [{doorName}]" : "";
        Debug.Log($"[Graph] Segmento: {fromNodeId}→{toNodeId}{doorLabel} dist={distance:F2}m");
        return edge;
    }
    // Navigation (DFS stack).
    // Enters a node: it goes on the stack and becomes the current node.

    public void EnterNode(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId)) return;
        if (!nodes.ContainsKey(nodeId))
        {
            Debug.LogError($"[Graph] EnterNode: nodo '{nodeId}' non esiste!");
            return;
        }
        explorationStack.Push(nodeId);
        CurrentNodeId = nodeId;
        Debug.Log($"[Graph] Enter: {nodeId} (depth={explorationStack.Count})");
    }

    // Leaves the current node: the previous node on the stack becomes current. Null when the stack is empty.
    public string Backtrack()
    {
        if (explorationStack.Count == 0) return null;
        explorationStack.Pop();
        if (explorationStack.Count == 0)
        {
            CurrentNodeId = null;
            Debug.Log("[Graph] Stack vuoto.");
            return null;
        }
        CurrentNodeId = explorationStack.Peek();
        Debug.Log($"[Graph] Backtrack → {CurrentNodeId}");
        return CurrentNodeId;
    }

    // Marks an edge explored, towards toNodeId if given.

    public void MarkEdgeExplored(string fromNodeId, string edgeId, string toNodeId = null)
    {
        if (!nodes.ContainsKey(fromNodeId)) return;
        var edge = nodes[fromNodeId].edges.Find(e => e?.id == edgeId);
        if (edge == null) return;
        edge.state = EdgeState.Explored;
        if (toNodeId != null) edge.toNodeId = toNodeId;
        Debug.Log($"[Graph] Explored: {fromNodeId}→{edgeId} (→{edge.toNodeId ?? "?"})");
    }

    // Door state of the edge, wherever it is.
    public void UpdateDoorState(string edgeId, DoorState state)
    {
        foreach (var node in nodes.Values)
        {
            var edge = node.edges.Find(e => e?.id == edgeId);
            if (edge != null) { edge.doorState = state; return; }
        }
    }

    // Orders of the corridor doors: three methods to call IN THIS ORDER
    // (see GraphConstruction.ComputeCorridorOrders):
    //   1. ComputeForwardOrders(corridorId)
    //   2. ComputeBackwardOrders(corridorId)
    //   3. ComputeExplorationOrder(corridorId)

    // 1. orderFW per side (RIGHT numbered apart from LEFT).
    // The door nearest to A on a side is fw1R or fw1L, then fw2R, fw2L, etc.
    // There are never gaps, because each side is numbered on its own.
    public void ComputeForwardOrders(string corridorId)
    {
        string idA = $"{corridorId}_A";
        if (!nodes.ContainsKey(idA))
        {
            Debug.Log($"[Graph] ComputeForwardOrders: idA={idA} not found!");
            return;
        }

        var fwEdges = nodes[idA].edges.FindAll(
    e => e != null && e.edgeType == EdgeType.DoorFW
                   && !e.isCorridorLink);

        foreach (var fwEdge in fwEdges)
        {
            Debug.Log($"[Graph] ComputeForwardOrders: fwNode={fwEdge.id}");
        }

        var fwRight = fwEdges.FindAll(e => e.side == "RIGHT");
        var fwLeft  = fwEdges.FindAll(e => e.side == "LEFT");

        // Ascending distFromA: the nearest to A comes first
        fwRight.Sort((a, b) => a.distFromA.CompareTo(b.distFromA));
        fwLeft .Sort((a, b) => a.distFromA.CompareTo(b.distFromA));

        for (int i = 0; i < fwRight.Count; i++) fwRight[i].orderFW = i + 1;
        for (int i = 0; i < fwLeft.Count;  i++) fwLeft[i].orderFW  = i + 1;

        // Copies orderFW to the twin BW edges (same toNodeId)
        string idB = $"{corridorId}_B";
        if (nodes.ContainsKey(idB))
        {
            foreach (var fw in fwEdges)
            {
                var bw = nodes[idB].edges.Find(
                    e => e != null && e.edgeType == EdgeType.DoorBW
                                   && e.toNodeId == fw.toNodeId);
                if (bw != null) bw.orderFW = fw.orderFW;
            }
        }

        Debug.Log($"[Graph] FW orders {corridorId} → " +
                  $"RIGHT:[{string.Join(",", fwRight.ConvertAll(e => $"fw{e.orderFW}R={e.toNodeId}(dA={e.distFromA:F1})"))}] " +
                  $"LEFT:[{string.Join(",",  fwLeft.ConvertAll( e => $"fw{e.orderFW}L={e.toNodeId}(dA={e.distFromA:F1})"))}]");
    }

    // 2. orderBW per side (RIGHT numbered apart from LEFT).
    // The door nearest to B on a side is bw1R or bw1L, then bw2R, bw2L, etc.
    public void ComputeBackwardOrders(string corridorId)
    {
        string idB = $"{corridorId}_B";
        if (!nodes.ContainsKey(idB)) return;

        var bwEdges = nodes[idB].edges.FindAll(
    e => e != null && e.edgeType == EdgeType.DoorBW
                   && !e.isCorridorLink);   // ← escludi

        var bwRight = bwEdges.FindAll(e => e.side == "RIGHT");
        var bwLeft  = bwEdges.FindAll(e => e.side == "LEFT");

        // Ascending distFromB: the nearest to B comes first
        bwRight.Sort((a, b) => a.distFromB.CompareTo(b.distFromB));
        bwLeft .Sort((a, b) => a.distFromB.CompareTo(b.distFromB));

        for (int i = 0; i < bwRight.Count; i++) bwRight[i].orderBW = i + 1;
        for (int i = 0; i < bwLeft.Count;  i++) bwLeft[i].orderBW  = i + 1;

        // Copies orderBW to the twin FW edges (same toNodeId)
        string idA = $"{corridorId}_A";
        if (nodes.ContainsKey(idA))
        {
            foreach (var bw in bwEdges)
            {
                var fw = nodes[idA].edges.Find(
                    e => e != null && e.edgeType == EdgeType.DoorFW
                                   && e.toNodeId == bw.toNodeId);
                if (fw != null) fw.orderBW = bw.orderBW;
            }
        }

        Debug.Log($"[Graph] BW orders {corridorId} → " +
                  $"RIGHT:[{string.Join(",", bwRight.ConvertAll(e => $"bw{e.orderBW}R={e.toNodeId}(dB={e.distFromB:F1})"))}] " +
                  $"LEFT:[{string.Join(",",  bwLeft.ConvertAll( e => $"bw{e.orderBW}L={e.toNodeId}(dB={e.distFromB:F1})"))}]");
    }

    // 3. explorationOrder: real order of visit from pole B.
    // Algorithm:
    //   a) Sort all the BW edges by ascending distFromB (nearest to B first)
    //   b) Group them in spatial clusters (doors within clusterEpsilon = same logical position)
    //   c) Inside each cluster: RIGHT first, then LEFT (zigzag, fewer turns)
    //   d) Number explorationOrder in sequence
    //
    // Example with bathroom(dB=0.1,R), bedroom(dB=2.0,L), kitchen(dB=2.1,R):
    //   Cluster1: bathroom(R) → exp=1
    //   Cluster2: kitchen(R)  → exp=2,  bedroom(L) → exp=3
    //   Visit: bathroom → kitchen → bedroom
    public void ComputeExplorationOrder(string corridorId)
    {
        string idB = $"{corridorId}_B";
        if (!nodes.ContainsKey(idB)) return;

       var bwEdges = nodes[idB].edges.FindAll(
    e => e != null && e.edgeType == EdgeType.DoorBW
                   && !e.isCorridorLink);   // ← escludi
        if (bwEdges.Count == 0) return;

        // a) Sort by ascending distFromB
        bwEdges.Sort((a, b) => a.distFromB.CompareTo(b.distFromB));

        // b) Spatial clustering
        const float clusterEpsilon = 0.25f;
        var clusters = new List<List<GraphEdge>>();
        var current  = new List<GraphEdge> { bwEdges[0] };

        for (int i = 1; i < bwEdges.Count; i++)
        {
            float gap = bwEdges[i].distFromB - bwEdges[i - 1].distFromB;
            if (gap <= clusterEpsilon)
                current.Add(bwEdges[i]);
            else
            {
                clusters.Add(current);
                current = new List<GraphEdge> { bwEdges[i] };
            }
        }
        clusters.Add(current);

        // c) Inside each cluster: RIGHT first (0), LEFT after (1)
        int order = 1;
        foreach (var cluster in clusters)
        {
            cluster.Sort((a, b) =>
            {
                int sA = (a.side == "RIGHT") ? 0 : 1;
                int sB = (b.side == "RIGHT") ? 0 : 1;
                return sA.CompareTo(sB);
            });
            foreach (var e in cluster)
                e.explorationOrder = order++;
        }

        // Readable log with the clusters
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"[Graph] explorationOrder {corridorId} — {clusters.Count} cluster:");
        int ci = 1;
        foreach (var cluster in clusters)
        {
            sb.Append($"  Cluster{ci++}(dB≈{cluster[0].distFromB:F1}): ");
            sb.AppendLine(string.Join(", ", cluster.ConvertAll(
                e => $"{e.toNodeId}→exp{e.explorationOrder}({e.side[0]})")));
        }
        Debug.Log(sb.ToString());
    }

    // Queries.
    // Node by id, or null.

    public GraphNode GetNode(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        nodes.TryGetValue(id, out var n);
        return n;
    }

    // Typed and full views of the nodes.
    public RoomNode       GetRoomNode(string id)         => GetNode(id) as RoomNode;
    public CorridorPoleNode GetCorridorPoleNode(string id) => GetNode(id) as CorridorPoleNode;

    public IEnumerable<GraphNode> AllNodes() => nodes.Values;

    // Next edge of the corridor from pole B.
    // explorationOrder is the only source of the order of visit; the rooms come first,
    // the links to other corridors (by distFromB) only when every room is explored.
    public GraphEdge NextCorridorEdgeToInspect(string poleBNodeId)
{
    if (!nodes.ContainsKey(poleBNodeId)) return null;
    var all = nodes[poleBNodeId].edges.FindAll(
        e => e != null
          && e.state    == EdgeState.Discovered
          && e.edgeType == EdgeType.DoorBW);
    if (all.Count == 0) return null;

    // Real rooms first (isCorridorLink=false), by explorationOrder
    var rooms = all.FindAll(e => !e.isCorridorLink);
    if (rooms.Count > 0)
    {
        rooms.Sort((a, b) => a.explorationOrder.CompareTo(b.explorationOrder));
        return rooms[0];
    }

    // Only when every room is explored → the corridor link
    var links = all.FindAll(e => e.isCorridorLink);
    links.Sort((a, b) => a.distFromB.CompareTo(b.distFromB));
    return links.Count > 0 ? links[0] : null;
}

    // Next edge of a room: the nearest door on the NavMesh (greedy).
    public GraphEdge NextRoomEdgeToInspect(string roomNodeId)
    {
        if (!nodes.ContainsKey(roomNodeId)) return null;
        var list = nodes[roomNodeId].edges.FindAll(
            e => e != null && e.state == EdgeState.Discovered && e.edgeType == EdgeType.Door);
        if (list.Count == 0) return null;
        list.Sort((a, b) => a.navMeshDist.CompareTo(b.navMeshDist));
        return list[0];
    }

    // Next edge of any node: by node type, otherwise any discovered edge.
    public GraphEdge NextEdgeToInspect(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId) || !nodes.ContainsKey(nodeId)) return null;
        var node = nodes[nodeId];
        if (node.type == NodeType.CorridorPoleB) return NextCorridorEdgeToInspect(nodeId);
        if (node.type == NodeType.Room)          return NextRoomEdgeToInspect(nodeId);
        var any = node.edges.FindAll(e => e != null && e.state == EdgeState.Discovered);
        if (any.Count == 0) return null;
        any.Sort((a, b) => a.distFromB.CompareTo(b.distFromB));
        return any[0];
    }

    // Number of discovered edges of a node (debug).
    public int GetDiscoveredEdgesCount(string nodeId)
    {
        if (string.IsNullOrEmpty(nodeId) || !nodes.ContainsKey(nodeId)) return 0;
        return nodes[nodeId].edges.FindAll(
            e => e != null && e.state == EdgeState.Discovered).Count;
    }

    // Nearest node that still has edges to explore.
    public string FindNearestNodeWithDiscoveredEdges(Vector3 agentPos)
    {
        string nearest = null;
        float  minDist = float.MaxValue;
        foreach (var node in nodes.Values)
        {
            if (node == null || !node.HasUnexploredEdges()) continue;
            float d = Vector3.Distance(agentPos, node.position);
            if (d < minDist) { minDist = d; nearest = node.id; }
        }
        return nearest;
    }

    // True if the node has room doors not explored.
    public bool HasUnexploredDoors(string nodeId)
    {
        return !IsNodeNull(nodeId) && GetNode(nodeId).edges.Exists(e => e != null &&
                                                                 e.state != EdgeState.Explored &&
                                                                 e.edgeType == EdgeType.Door);
    }

    // True if no edge of the floor is left to explore.
    public bool IsFullyExplored()
    {
        foreach (var node in nodes.Values)
            if (node != null && node.HasUnexploredEdges()) return false;
        return true;
    }
    
    // IGraphReader queries.
    public Vector3 GetNodePosition(string nodeId) => GetNode(nodeId).position;

    public bool IsNodeOfType(string nodeId, NodeType nodeType)
    {
        var node = GetNode(nodeId);
        return node != null && node.type == nodeType;
    }

    public bool IsNodePhysicallyVisited(string nodeId)
    {
        GraphNode node = GetNode(nodeId);
        return node is { physicallyVisited: true };
    }

    public bool IsNodeNull(string nodeId)
    {
        GraphNode node = GetNode(nodeId);
        return node == null;
    }
    
    // True if the central edge of the corridor is explored (from pole A).
    public bool HasCorridorAlreadyBeenExplored(string corridorId) =>
        GetCorridorPoleNode($"{corridorId}_A")?.edges
            ?.Exists(e => e?.id == $"central_{corridorId}" && e.state == EdgeState.Explored) ?? false;
        
    public bool HasUnexploredEdges(string nodeId) => nodeId != null && GetNode(nodeId).HasUnexploredEdges();
    
    // True if the door from the current room to roomId is explored, or roomId is a corridor already crossed.
    public bool HasRoomAlreadyBeenExplored(string currentRoomId, string roomId, string doorId)
    {
        if (string.IsNullOrEmpty(doorId)) return HasCorridorAlreadyBeenExplored(roomId);
        var currNode = GetNode(currentRoomId);
        if (currNode != null && currNode.edges.Exists(e =>
                e?.id == doorId && e.state == EdgeState.Explored))
            return true;

        return HasCorridorAlreadyBeenExplored(roomId);
    }
    
    // Pole of the corridor (A or B) nearest to pos.
    public string NearestPoleNode(string corridorId, Vector3 pos)
    {
        string best = null;
        float bestDist = float.MaxValue;
        foreach (string id in new[] { $"{corridorId}_A", $"{corridorId}_B" })
        {
            var node = GetNode(id);
            if (node == null) continue;
            float d = Vector3.Distance(pos, node.position);
            if (d < bestDist) { bestDist = d; best = id; }
        }
        return best;
    }

    // True if the central edge of the corridor is explored.
    public bool IsCorridorFullyTransited(string corridorId)
    {
        string idA = $"{corridorId}_A";
        if (!nodes.ContainsKey(idA)) return false;
        var centralEdge = nodes[idA].edges.Find(
            e => e != null && e.edgeType == EdgeType.Central);
        return centralEdge != null && centralEdge.state == EdgeState.Explored;
    }
    

   

}