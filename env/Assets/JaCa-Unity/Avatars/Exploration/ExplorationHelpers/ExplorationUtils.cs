using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.AI;

namespace script.avatar.ExplorationHelpers
{
    /// <summary>
    /// Static helpers of the exploration: finding rooms, doors and corridors in the scene, geometry of
    /// corridors and rooms, and names of nodes.
    /// </summary>
    public class ExplorationUtils : MonoBehaviour
    {
        // QUERY UTILS
        
        // Room GameObject named roomId on the floor, or null.
        [CanBeNull]
        // DoorVarcoScript of the door with this name; the fw_/bw_ prefixes of the edges are removed first.
        public static GameObject FindRoom(string roomId, [CanBeNull] FloorNode fd) => 
            fd?.roomObjects.Find(r => r != null && r.name == roomId);
        
        // Door of the connector that leads from nodeA to nodeB, or null.
        public static string FindDoorBetweenNodesByConnector(VerticalConnector conn, string nodeA, string nodeB)
        {
            bool aIsStart = (conn.id == nodeA || conn.triggerStartObject.name == nodeA);
            bool aIsEnd = (conn.id == nodeA || conn.triggerEndObject.name == nodeA);
            
            bool bMatchesEnd = (conn.id == nodeB || conn.triggerEndObject.name == nodeB);
            bool bMatchesStart = (conn.id == nodeB || conn.triggerStartObject.name == nodeB);
        
            if (aIsStart && bMatchesEnd && conn.triggerEndObject != null)
                return conn.triggerEndObject.name;
            if (aIsEnd && bMatchesStart && conn.triggerStartObject != null)
                return conn.triggerStartObject.name;

            return null;
        }

        // Name of the door if it joins nodeA and nodeB, otherwise null.
        public static string FindDoorBetweenNodesByDoor(DoorVarcoScript d, string  nodeA, string nodeB)
        {
            string front = d.roomFront?.name;
            string back = d.roomBack?.name;

            if (front != null && back != null &&
                ((front == nodeA && back == nodeB) || (front == nodeB && back == nodeA)))
            {
                return d.gameObject.name;
            }

            return null;
        }
        
        // CorridorData with the given id, or null.
        public static CorridorData FindCorridorData(string id)
        {
            foreach (var c in FindObjectsByType<CorridorData>(FindObjectsSortMode.None))
                if (c.corridorId == id) return c;
            return null;
        }
        
        // Corridor whose axis (from pole 1 to pole 2) passes within radius of pos, or null.
        public static CorridorData FindCorridorContainingPosition(Vector3 pos, float radius)
        {
            foreach (var c in FindObjectsByType<CorridorData>(FindObjectsSortMode.None))
            {
                // Check if pos is between the two poles
                Vector3 axis = c.Pole2Position - c.Pole1Position;
                float len    = axis.magnitude;
                if (len < 0.01f) continue;
                Vector3 dir  = axis / len;
                float proj   = Vector3.Dot(pos - c.Pole1Position, dir);
                // Lateral distance from the axis
                Vector3 onAxis  = c.Pole1Position + dir * Mathf.Clamp(proj, 0f, len);
                float lateralDist = Vector3.Distance(pos, onAxis);
                if (lateralDist <= radius && proj >= -radius && proj <= len + radius)
                    return c;
            }
            return null;
        }
        
        [CanBeNull]
        public static DoorVarcoScript FindDoorScript([CanBeNull] string name)
        {
            if (name == null) return null;
            string cleanName = name;
            if (name.StartsWith("fw_"))   cleanName = name.Substring(3);
            if (name.StartsWith("bw_"))   cleanName = name.Substring(3);

            var go = GameObject.Find(cleanName);
            if (go == null) return null;
            return go.GetComponentInChildren<DoorVarcoScript>();
        }
        
        // GEOMETRIC UTILS
        
        // Side of the corridor (from A to B) the door is on: "LEFT" or "RIGHT" (also "RIGHT" on the axis).
        public static string ComputeSideRelativeToCorridorAxis(Vector3 doorPos, Vector3 posA, Vector3 posB)
        {
            Vector3 axis   = (posB - posA).normalized; axis.y = 0f;
            Vector3 toDoor = (doorPos - posA).normalized; toDoor.y = 0f;
            float cross = axis.x * toDoor.z - axis.z * toDoor.x;
            if (Mathf.Abs(cross) < 0.05f) return "RIGHT";
            return cross > 0f ? "LEFT" : "RIGHT";
        }

        // Centre of the room: its collider, otherwise its renderer, otherwise its position.
        public static Vector3 GetRoomCenter(GameObject roomObj)
        {
            if (roomObj == null) return Vector3.zero;

            var col = roomObj.GetComponentInChildren<Collider>();
            if (col != null) return col.bounds.center;

            var rend = roomObj.GetComponentInChildren<Renderer>();
            return rend != null ? rend.bounds.center : roomObj.transform.position;
        }
        
        // Length of the NavMesh path from a to b; -1 if there is none.
        public static float NavMeshDist(Vector3 a, Vector3 b)
        {
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path)) return -1f;
            if (path.status == NavMeshPathStatus.PathInvalid) return -1f;
            float d = 0f;
            for (int i = 1; i < path.corners.Length; i++)
                d += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return d;
        }

        // True if the door opens on roomId; also returns the rooms on its two sides.
        public static bool IsDoorConnectedToRoom(
            DoorVarcoScript door,
            string roomId,
            out string frontRoom, 
            out string backRoom)
        {
            frontRoom = door.roomFront?.name ?? "";
            backRoom  = door.roomBack?.name  ?? "";
            return frontRoom == roomId || backRoom == roomId;
        }

        // NAMING UTILS
        
        // Node id without the _A / _B suffix of the corridor poles.
        public static string NormalizeRoomId(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return nodeId;
            if (nodeId.EndsWith("_A") || nodeId.EndsWith("_B"))
                return nodeId.Substring(0, nodeId.Length - 2);
            return nodeId;
        }
        
        // DATA UTILS
        
        // Lets the poles of the corridor be touched again.
        public static void ResetCorridorPoles(string corridorId)
        {
            foreach (var pole in FindObjectsByType<CorridorPoleScript>(FindObjectsSortMode.None))
            {
                if (pole.corridorId == corridorId)
                    pole.ResetTrigger();
            }
        }
    }
}