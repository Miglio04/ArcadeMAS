using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Floors and vertical connectors (stairs, lifts) of the building, for the exploration. Put it on a
/// GameObject of the scene (e.g. "BuildingConfig") and drag everything in from the Inspector: no names are
/// typed by hand.
/// </summary>
public class BuildingGraph : MonoBehaviour
{
    [Header("Floors of the building")]
    public List<FloorNode> floors = new List<FloorNode>();

    [Header("Vertical connectors (stairs, lifts)")]
    public List<VerticalConnector> connectors = new List<VerticalConnector>();

    // Floor with this index, or null.
    public FloorNode GetFloor(int floorIndex)
        => floors.Find(f => f.floorIndex == floorIndex);

    // Connectors from one floor to the other (both ways if bidirectional).
    public List<VerticalConnector> GetConnectors(int fromFloor, int toFloor)
        => connectors.FindAll(c =>
            (c.floorFrom == fromFloor && c.floorTo == toFloor) ||
            (c.bidirectional && c.floorFrom == toFloor && c.floorTo == fromFloor));

    // Floor after the current one in the list, or null.
    public FloorNode GetNextFloor(int currentFloorIndex)
    {
        int pos = floors.FindIndex(f => f.floorIndex == currentFloorIndex);
        if (pos < 0 || pos >= floors.Count - 1) return null;
        return floors[pos + 1];
    }

    // Floors not explored yet.
    public List<FloorNode> GetUnexploredFloors()
        => floors.FindAll(f => !f.explored);
}

/// <summary>
/// One floor: its index, its spawn point and its rooms and corridors (room ids are the GameObject names).
/// </summary>
[System.Serializable]
public class FloorNode
{
    [Tooltip("Number of the floor (0, 1, 2, ...)")]
    public int floorIndex;

    [Tooltip("Readable name (e.g. 'Ground Floor')")]
    public string floorName;

    [Tooltip("GameObject the agent starts from on this floor.\nDrag the GO in from the Inspector.")]
    public GameObject spawnObject;

    public Vector3 spawnPosition => spawnObject != null
        ? spawnObject.transform.position
        : Vector3.zero;

    [Tooltip("Rooms/corridors of this floor.\nDrag the GOs in from the Inspector.")]
    public List<GameObject> roomObjects = new List<GameObject>();

    public List<string> roomIds
    {
        get
        {
            var ids = new List<string>();
            foreach (var r in roomObjects)
                if (r != null) ids.Add(r.name);
            return ids;
        }
    }

    [HideInInspector] public bool explored = false;
}

/// <summary>
/// Stairs or lift between two floors: its GameObject (the id is its name), its two ends, its costs and
/// whether it can be used both ways.
/// </summary>
[System.Serializable]
public class VerticalConnector
{
    // Stairs or lift.
    public enum ConnectorType { Stairs, Elevator }

    public ConnectorType type;

    [Tooltip("Drag the GameObject of the stairs/lift in from the Inspector.")]
    public GameObject idObject;
    public string id => idObject != null ? idObject.name : string.Empty;// a property, so the code that reads id did not have to change

    public int   floorFrom;
    public int   floorTo;
    public bool  bidirectional = true;
    public float costUp   = 2.0f;
    public float costDown = 1.0f;

    [Tooltip("START GameObject of the stairs/lift.\nDrag the GO in from the Inspector.")]
    public GameObject triggerStartObject;

    [Tooltip("END GameObject of the stairs/lift.\nDrag the GO in from the Inspector.")]
    public GameObject triggerEndObject;

    public Vector3 triggerStartPosition => triggerStartObject != null
        ? triggerStartObject.transform.position
        : Vector3.zero;

    public Vector3 triggerEndPosition => triggerEndObject != null
        ? triggerEndObject.transform.position
        : Vector3.zero;

    [HideInInspector] public bool agentNearby = false;
}