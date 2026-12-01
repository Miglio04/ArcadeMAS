using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Topological graph declared in the scene instead of being explored, for scenes whose rooms are known in
/// advance (e.g. GamingRoom, a single room). It goes on envManager, next to NodesPositionFinder: the Java
/// envManager receives its nodes at start-up and sets graphReady(true), and NodesPositionFinder takes the
/// node positions from it. Only nodes are declared, so its rooms are reached without crossing other rooms.
/// </summary>
public class SceneRoomGraph : MonoBehaviour, ISceneGraphSource
{
    [Tooltip("Room nodes of the graph (objects on the RoomNode layer); their names are the node ids.")]
    public List<GameObject> rooms = new List<GameObject>();

    [Tooltip("Floor index of the rooms.")]
    public int floor = 0;

    public IEnumerable<GameObject> Rooms => rooms.Where(room => room != null);

    // {"type": "scene_graph", "receiver": ..., "sender": "body", "data": {"nodes": [{id, type, floor, x, y, z}]}}
    public string ToJacamoMessage(string receiver)
    {
        var nodes = Rooms.Select(room => new
        {
            id = room.name,
            type = "Room",
            floor,
            x = room.transform.position.x,
            y = room.transform.position.y,
            z = room.transform.position.z
        }).ToList();

        if (nodes.Count == 0) return null;
        return JsonConvert.SerializeObject(new { type = "scene_graph", receiver, sender = "body", data = new { nodes } });
    }
}
