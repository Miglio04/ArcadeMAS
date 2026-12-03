using System;
using System.Collections.Generic;

/// <summary>
/// Snapshot of the explored building, saved as JSON (building*.json) and read back by NodesPositionFinder
/// and by the mind: a plain DTO with no logic. GraphSnapshotBuilder fills it.
/// </summary>
[Serializable]
public class BuildingSnapshot
{
    // Metadata
    public const int SCHEMA_VERSION = 1;

    public int    schemaVersion = SCHEMA_VERSION;
    public string buildingId;           // id of the building (e.g. "Building_A")
    public string capturedAt;           // DateTime.UtcNow.ToString("O") when saved
    public string unityVersion;         // Application.unityVersion
    
    // Data of each floor. Each FloorSnapshot stands alone: adding a floor
    // does not change the format of the others.
    public List<FloorSnapshot>          floors          = new List<FloorSnapshot>();

    // Links between floors (stairs, lifts, ...)
    public List<ConnectorLinkSnapshot>  connectorLinks  = new List<ConnectorLinkSnapshot>();

    // Distances between rooms, and objects found
    public List<RoomDistSnapshot>       roomDistances   = new List<RoomDistSnapshot>();
    public List<RoomObjectSnapshot>     discoveredObjects = new List<RoomObjectSnapshot>();



}

// Snapshot of one floor: its nodes and edges.
[Serializable]
public class FloorSnapshot
{
    public int              floorIndex;
    public List<NodeSnapshot> nodes = new List<NodeSnapshot>();
    public List<EdgeSnapshot> edges = new List<EdgeSnapshot>();
}

// Node: rooms and corridor poles in one flat DTO.
// corridorId and poleLabel are set only when
// nodeType == "CorridorPoleA" or "CorridorPoleB".
[Serializable]
public class NodeSnapshot
{
    public string nodeId;
    public string nodeType;             // NodeType.ToString()
    public float  x, y, z;             // position (no Vector3)
    public List<string> artifacts = new List<string>(); 
   

    // Corridor pole nodes only
    public string corridorId;
    public string poleLabel;            // "A" or "B"
    public int wsPort;
}

// Edge.
[Serializable]
public class EdgeSnapshot
{
    public string edgeId;
    public string fromNodeId;
    public string toNodeId;             // null → "unknown"
    public string edgeType;             // EdgeType.ToString()
    public string edgeState;            // EdgeState.ToString()
    public string doorState;            // DoorState.ToString()
    
    public bool   isCorridorLink;
    public bool   isPhysical;          // from DoorVarcoScript.elementType (Door=true, Varco=false)
    // Corridor fields only, nullable
    public string side;
    public float? distance; // Central edges only
    public float? distFromA;
    public float? distFromB;
    public int?   orderFW;
    public int?   orderBW;
    public int?   explorationOrder;
    public float  x, y, z;             // position (no Vector3)
    public int wsPort; // WebSocket port of the matching bridge
}

// Link between two floors through a connector.
[Serializable]
public class ConnectorLinkSnapshot
{
    public string connectorId;
    public int    floorA;
    public int    floorB;
    public bool   bidirectional;
    public float  posAx, posAy, posAz;  // physical position on floorA
    public float  posBx, posBy, posBz;  // physical position on floorB
}

// Distance between two adjacent nodes, through a door (from RoomDistanceMap).
[Serializable]
public class RoomDistSnapshot
{
    public string roomA;
    public string roomB;
    public int    floor;
    public float  distance;
    public string doorName;
}

// Artifact found at runtime, saved when the vision cone sees it for the first
// time. roomId is the name of the room (e.g. "room_lobby"); if the object is
// seen later in another room, roomId is updated (FloorManager.RegisterDiscoveredObject).
[Serializable]
public class RoomObjectSnapshot
{
    public string artifactId;       // unique ID (e.g. "chair_lobby")
    public string roomId;           // room it was last seen in
    public string artifactType;
    public float  x, y, z;         // 3D position when found
    public int    wsPort;           // WebSocket port of its RoomObjectArtifact.java
}