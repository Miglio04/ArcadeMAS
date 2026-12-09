using System.Collections.Generic;
using script.avatar;
using UnityEngine;

/// <summary>
/// Turns the live graph (TopologicalGraph) into a BuildingSnapshot that can be saved to disk. Its only job is
/// to map the runtime types (GraphNode, GraphEdge, Vector3, enums) to the DTOs of BuildingSnapshot; it knows
/// nothing about files or JaCaMo, except reading the WebSocket ports of the door bridges. To extend it: a new
/// field of GraphNode/GraphEdge needs its mapping in NodeFrom/EdgeFrom and its field in the DTO; a new node
/// type needs a branch in NodeFrom only if it has fields of its own; a new kind of link between floors needs
/// its own converter, called in Build.
/// </summary>

public static class GraphSnapshotBuilder
{
    /// <summary>
    /// Builds a full snapshot of the building from the runtime data of the exploration. The artifacts found
    /// in each room are listed on its node.
    /// </summary>
    /// <param name="floorGraphs">Floor → topological graph.</param>
    /// <param name="connectorLinks">Links between floors (stairs, lifts).</param>
    /// <param name="roomDistances">NavMesh distances between adjacent nodes.</param>
    /// <param name="roomArtifacts">Room → artifacts found in it.</param>
    /// <param name="buildingId">Logical name/ID of the building (e.g. "Building_A").</param>
    public static BuildingSnapshot Build(
        Dictionary<int, TopologicalGraph> floorGraphs,
        List<FloorConnectorLink>          connectorLinks,
        List<RoomDistancePair>            roomDistances,
        Dictionary<string, HashSet<string>> roomArtifacts,
        string                            buildingId = "building")
    {
        var snapshot = new BuildingSnapshot
        {
            buildingId   = buildingId,
            capturedAt   = System.DateTime.UtcNow.ToString("O"),
            unityVersion = Application.unityVersion,
        };

        // Floors
        var sortedFloors = new List<int>(floorGraphs.Keys);
        sortedFloors.Sort();

        foreach (int floorIndex in sortedFloors)
        {
            var floor    = new FloorSnapshot { floorIndex = floorIndex };
            var graph    = floorGraphs[floorIndex];

            foreach (var node in graph.AllNodes())
            {
                if (node == null) continue;
                var nodeSnap = NodeFrom(node); 

               if (roomArtifacts != null)
                {
                    // Ordinary nodes are looked up by node.id; corridor poles also by
                    // corridorId (e.g. "Corridoio2"), because the roomId of the artifacts
                    // points to the corridor, not to one of its poles.
                    string lookupKey = node.id;
                    if (node is CorridorPoleNode pole && !roomArtifacts.ContainsKey(node.id))
                        lookupKey = pole.corridorId;

                    if (roomArtifacts.TryGetValue(lookupKey, out var artifactNames))
                        nodeSnap.artifacts.AddRange(artifactNames);
                }

                floor.nodes.Add(nodeSnap);


                foreach (var edge in node.edges)
                {
                    if (edge == null) continue;
                    // The edges are saved inside their floor, so that they are linked
                    // to the right floor when loaded.
                    floor.edges.Add(EdgeFrom(edge));
                }
            }

            snapshot.floors.Add(floor);
        }

        // Connectors between floors
        foreach (var link in connectorLinks)
            snapshot.connectorLinks.Add(ConnectorLinkFrom(link));

        // Distances between nodes
        foreach (var pair in roomDistances)
            snapshot.roomDistances.Add(RoomDistFrom(pair));

        
        Debug.Log($"[SnapshotBuilder] Snapshot created: " +
                  $"{snapshot.floors.Count} floors, " +
                  $"{snapshot.connectorLinks.Count} links, " +
                  $"{snapshot.roomDistances.Count} door distances.");

       
        return snapshot;

    }

    // Converters: each one maps one runtime type to its DTO.
    // Node: id, type, position; corridor poles also get their corridor, label and port.
    private static NodeSnapshot NodeFrom(GraphNode node)
    {
        var s = new NodeSnapshot
        {
            nodeId           = node.id,
            nodeType         = node.type.ToString(),
            x                = node.position.x,
            y                = node.position.y,
            z                = node.position.z,
            
        };

        // Fields of the corridor pole nodes only
        if (node is CorridorPoleNode pole)
        {
            s.corridorId = pole.corridorId;
            s.poleLabel  = pole.poleLabel;
           if (int.TryParse(PortAssigner.GetPort(pole.corridorId), out int p))
                s.wsPort = p;
        }

        return s;
    }

    // Edge: Central edges have no door state; corridor door edges get side, distances and orders; door
    // edges get the port of their DoorVarcoArtifactBridge, if any.
   private static EdgeSnapshot EdgeFrom(GraphEdge edge)
{
    var s = new EdgeSnapshot
    {
        edgeId         = edge.id,
        fromNodeId     = edge.fromNodeId,
        toNodeId       = edge.toNodeId ?? "unknown",
        edgeType       = edge.edgeType.ToString(),
        edgeState      = edge.state.ToString(),
        /*doorState      = edge.doorState.ToString(),
        isCorridorLink = edge.isCorridorLink,*/
        x              = edge.position.x,
        y              = edge.position.y,
        z              = edge.position.z,
    };

    // Fields left out of Central edges
    if (edge.edgeType != EdgeType.Central)
    {
        s.doorState      = edge.doorState.ToString();
        s.isCorridorLink = edge.isCorridorLink;
    }

    // isPhysical reflects the real elementType (Door/Varco) set in the
    // Inspector on DoorVarcoScript, not the name of the GameObject.
    s.isPhysical = edge.isPhysical;

    // Corridor door edges only
    if (edge.edgeType == EdgeType.DoorFW ||
        edge.edgeType == EdgeType.DoorBW)
    {
        s.side             = edge.side;
        s.distFromA        = edge.distFromA;
        s.distFromB        = edge.distFromB;
        s.orderFW          = edge.orderFW;
        s.orderBW          = edge.orderBW;
        s.explorationOrder = edge.explorationOrder;
    }

    if (edge.edgeType == EdgeType.Central)
    {
        s.distance = edge.distFromA; // distFromA holds the total length of the corridor
    }
    string goName = ResolveGameObjectName(edge.id);
    if (goName != null)
    {
        var go = GameObject.Find(goName);
        if (go != null)
        {
            var bridge = go.GetComponent<DoorVarcoArtifactBridge>();
            if (bridge != null && int.TryParse(bridge.port, out int p))
                s.wsPort = p;
        }
    }

        return s;
    }
    // Link between floors.
   private static ConnectorLinkSnapshot ConnectorLinkFrom(FloorConnectorLink link)
    {
        return new ConnectorLinkSnapshot
        {
            connectorId   = link.connectorId,
            floorA        = link.floorFrom,
            floorB        = link.floorTo,
            bidirectional = link.bidirectional,
            posAx         = link.posFrom.x,
            posAy         = link.posFrom.y,
            posAz         = link.posFrom.z,
            posBx         = link.posTo.x,
            posBy         = link.posTo.y,
            posBz         = link.posTo.z,
        };
    }

    // Distance between two nodes.
    private static RoomDistSnapshot RoomDistFrom(RoomDistancePair pair)
    {
        return new RoomDistSnapshot
        {
            roomA    = pair.roomA,
            roomB    = pair.roomB,
            floor    = pair.floor,
            distance = pair.distance,
            doorName = pair.doorName,
        };
    }
    // Name of the door GameObject of an edge (fw_/bw_/seg_ prefix removed); null for central edges.
    private static string ResolveGameObjectName(string edgeId)
{
    if (edgeId.StartsWith("fw_"))      return edgeId.Substring(3);
    if (edgeId.StartsWith("bw_"))      return edgeId.Substring(3);
    if (edgeId.StartsWith("seg_"))     return edgeId.Substring(4);
    if (edgeId.StartsWith("central_")) return null;
    return edgeId;
}
}
