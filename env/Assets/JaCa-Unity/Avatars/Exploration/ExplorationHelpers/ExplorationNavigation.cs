using System;
using System.Collections;
using System.Data;
using UnityEngine;
using UnityEngine.AI;

namespace script.avatar.ExplorationHelpers
{
    /// <summary>
    /// NavMeshAgent of the explorer: where it walks (poles, doors, room centres, connectors), when it has
    /// arrived, and the crossing of stairs and lifts. The other helpers decide where to go; this one only
    /// moves the body.
    /// </summary>
    public class ExplorationNavigation : MonoBehaviour
    {
        private ExplorationData _expData;
        private NavMeshAgent _navAgent;
        
        public Vector3 AgentPosition => _navAgent.transform.position;
        public bool PathPending => _navAgent.pathPending;
        public bool ArrivedAtPole => _navAgent.remainingDistance<_expData.poleArrivalThreshold;
        public bool Arrived => IsWithin(_expData.arrivalThreshold) && HasPath;
        public bool ArrivedAtConnector => IsWithin(_expData.arrivalThreshold * 2f);
        public bool InsideInspectionDistance => IsWithin(_expData.inspectionDistance);
        public bool HasPath => _navAgent.hasPath;
        
        // Floor reached through a connector, and pole the explorer is walking to (corridor, "1" or "2",
        // position).
        public static event Action<int> OnStairsTraversed;
        public static event Action<string, string, Vector3> OnMovingToPole;
        
        // Data of the exploration and NavMeshAgent of this GameObject.
        private void Awake()
        {
            _expData = GetComponent<ExplorationData>();
            _navAgent = GetComponent<NavMeshAgent>();
        }

        // Stops the NavMeshAgent where it is.
        public void Stop() => _navAgent.isStopped = true;

        private bool IsWithin(float remainingDistance) => _navAgent.remainingDistance <= remainingDistance;

        // Marks every floor as not explored and moves the explorer to the spawn point of the floor nearest to
        // it. Null if that floor has no spawn object.
        public FloorNode PrepareExploration()
        {
            foreach (var floor in _expData.buildingGraph.floors)
                floor.explored = false;
    
            Vector3   agentPos  = _navAgent.transform.position;
            FloorNode floorData = null;
            float     minDist   = float.MaxValue;
    
            foreach (var floor in _expData.buildingGraph.floors)
            {
                foreach (var room in floor.roomObjects)
                {
                    if (room == null) continue;
                    float d = Vector3.Distance(agentPos, room.transform.position);
                    if (d < minDist) { minDist = d; floorData = floor; }
                }
            }
    
            if (floorData == null || floorData.spawnObject == null)
            {
                Debug.LogWarning("[ExplNav] Floor not found or missing spawnObject!");
                return null;
            }
    
            Vector3 startPos = floorData.spawnPosition;
            if (Vector3.Distance(agentPos, startPos) > 0.05f)
            {
                _navAgent.enabled = false;
                _navAgent.transform.position = startPos;
                _navAgent.enabled = true;
                _navAgent.Warp(startPos);
            }
            return floorData;
        }
        
        // New destination of the NavMeshAgent.
        public void SetDestination(Vector3 destination) => _navAgent.SetDestination(destination);


        // Walks back to a node already in the graph.
        public void BacktrackToNode(Vector3 targetPos)
        {
            _navAgent.isStopped = false;
            SetDestination(targetPos);
        }

        // Opens the door, if it is closed.
        public static void OpenDoor(DoorVarcoScript door)
        {
            if(!door.IsTraversable)
            {
                door.TryOpen();
            }
        }

        // Stops the explorer and starts looking around (in a room or in a corridor).
        public void StartRotation(bool isRoom)
        {
            _expData.inRoomMode    = isRoom;
            _expData.rotationAccum = 0f;
            _navAgent.isStopped = true;
        }

        // Point to walk to beyond a door: a little past the door for a corridor, the centre of the room
        // otherwise (past the door if the room GameObject is missing).
        private Vector3 ComputeNavigationTarget(
            bool isTargetCorridor, 
            DoorVarcoScript doorScript, 
            GraphEdge edge, 
            string newNodeId)
        {
            Vector3 enterTarget;
            if (isTargetCorridor)
            {
                // Corridor: move through door
                Vector3 doorNormal = doorScript != null ? doorScript.transform.forward : transform.forward;
                Vector3 toDoor     = (edge.position - transform.position).normalized;
                if (Vector3.Dot(doorNormal, toDoor) < 0) doorNormal = -doorNormal;
                enterTarget = edge.position + doorNormal * _expData.enterOffset;
            }
            else
            {
                // Room: move towards the center of the room GameObject
                var floorData = _expData.buildingGraph?.GetFloor(_expData.currentFloor);
                var roomObj   = ExplorationUtils.FindRoom(newNodeId, floorData);
                if (roomObj != null)
                    enterTarget = ExplorationUtils.GetRoomCenter(roomObj);
                else
                {
                    // Fallback: offset behind the door
                    Vector3 doorNormal = doorScript != null ? doorScript.transform.forward : transform.forward;
                    Vector3 toDoor     = (edge.position - transform.position).normalized;
                    if (Vector3.Dot(doorNormal, toDoor) < 0) doorNormal = -doorNormal;
                    enterTarget = edge.position + doorNormal * _expData.enterOffset;
                }
            }
            return enterTarget;
        }
        
        
        // If adjRoom is a corridor, starts walking to its first pole and returns true.
        public bool IsAdjacentRoomACorridorWithNavigation(string adjRoom)
        {
            var adjCorridor = ExplorationUtils.FindCorridorData(adjRoom);
            if (adjCorridor != null)
            {
                BeginMovingToFirstPole(adjRoom, adjCorridor, false);
                Debug.Log($"[ExplNav] The destination is corridor '{adjRoom}'." +
                          $"Moving to pole.");
                return true;
            }

            return false;
        }
            
        
        
        // Walks to the pole of the corridor nearest to the explorer.
        public void BeginMovingToPole(string roomId, CorridorData corridorData)
        {
            float d1 = Vector3.Distance(transform.position, corridorData.Pole1Position);
            float d2 = Vector3.Distance(transform.position, corridorData.Pole2Position);
            OnMovingToPole?.Invoke(roomId,
                d1 <= d2 ? "1" : "2",
                d1 <= d2 ? corridorData.Pole1Position : corridorData.Pole2Position);
            _expData.movingToPoleCorridorId = roomId;
            _expData.movingToPoleTimer      = 0f;
            _navAgent.isStopped     = false;
            SetDestination(d1 <= d2 ? corridorData.Pole1Position : corridorData.Pole2Position);
        }
        
        // Walks to the pole of the corridor nearest to startPos.
        public void BeginMovingToPole(Vector3 startPos, string startNodeId, CorridorData corridorData)
        {
            float d1 = Vector3.Distance(startPos, corridorData.Pole1Position);
            float d2 = Vector3.Distance(startPos, corridorData.Pole2Position);
            OnMovingToPole?.Invoke(startNodeId,
                d1 <= d2 ? "1" : "2",
                d1 <= d2 ? corridorData.Pole1Position : corridorData.Pole2Position);
            _expData.movingToPoleCorridorId = startNodeId;
            _expData.movingToPoleTimer      = 0f;
            _navAgent.isStopped     = false;
            SetDestination(d1 <= d2 ? corridorData.Pole1Position : corridorData.Pole2Position);
        }
        
        // Walks to pole 1 of the corridor; nullDoor forgets the door the explorer is arriving from.
        public void BeginMovingToFirstPole(CorridorData corridor, bool nullDoor)
        {
            if(nullDoor) _expData.pendingArrivalDoor = null;
            OnMovingToPole?.Invoke(corridor.corridorId, "1",  corridor.Pole1Position);
            _expData.movingToPoleCorridorId = corridor.corridorId;
            _expData.movingToPoleTimer      = 0f;
            _navAgent.isStopped     = false;
            SetDestination(corridor.Pole1Position);
        }

        // Same, for the corridor with id roomId.
        private void BeginMovingToFirstPole(string roomId, CorridorData corridor, bool nullDoor)
        {
            if(nullDoor) _expData.pendingArrivalDoor = null;
            OnMovingToPole?.Invoke(roomId, "1",  corridor.Pole1Position);
            _expData.movingToPoleCorridorId = roomId;
            _expData.movingToPoleTimer      = 0f;
            _navAgent.isStopped     = false;
            SetDestination(corridor.Pole1Position);
        }
        // Walks along the corridor to pole B.
        public void BeginTransitingToSecondPole(Vector3 targetB)
        {
            _navAgent.isStopped = false;
            SetDestination(targetB);
        }
        
        // Walks to the door of the next edge to explore.
        public void MoveToNextEdge(GraphEdge nextEdge)
        {
            _expData.currentEdge = nextEdge;
            _navAgent.isStopped = false;
            SetDestination(nextEdge.position);
        }

        // Walks into the room beyond a connector, with 6 seconds to get there.
        public void MoveToAdjacentRoomWithTimeout(Vector3 adjPos)
        {
            _expData.inRoomMode             = false;
            _expData.movingToPoleCorridorId = null;
            _expData.idleTargetCorridorId   = null;

            _navAgent.isStopped = false;
            SetDestination(adjPos);
            _expData.enteringRoomTimer   = 0f;
            _expData.enteringRoomTimeout = 6f;
        }

        // Walks to the centre of roomId, which becomes the current node.
        public void MoveToRoomCenter(string roomId, Vector3 center)
        {
            _expData.currentNodeId = roomId;
            _navAgent.isStopped = false;
            SetDestination(center);
        }
        
        /// <summary>
        /// Coroutine: opens the door of the connector, walks to its other end, opens the door there and
        /// raises OnStairsTraversed. The direction depends on the floor the connector starts from.
        /// </summary>
        public IEnumerator TraverseStairsThen(int targetFloor) {
            var activeConnector = _expData.pendingConnector;

            // Open the first door
            bool isNormalDir = (activeConnector == null || activeConnector.floorFrom != targetFloor);
            var departureDoorObj = isNormalDir
                ? activeConnector?.triggerStartObject
                : activeConnector.triggerEndObject;

            if (departureDoorObj != null)
            {
                var departureDoor = departureDoorObj.GetComponentInChildren<DoorVarcoScript>();
                if (departureDoor != null && !departureDoor.IsTraversable)
                {
                    departureDoor.TryOpen();
                    yield return new WaitForSeconds(0.6f);
                }
            }
            
            if (activeConnector == null) throw new NoNullAllowedException(nameof(activeConnector) + " cannot be null");

            // Wait for the NavMesh to physically move the agent to the other floor
            Vector3 destination = isNormalDir
                ? activeConnector.triggerEndPosition
                : activeConnector.triggerStartPosition;

            _navAgent.isStopped = false;
            SetDestination(destination);

            // Wait for the arrival of the agent
            yield return new WaitForSeconds(0.5f);
            while (PathPending || ArrivedAtConnector)
            {
                yield return null;
            }

            // Open arrival door
            var arrivalDoorObj = isNormalDir
                ? activeConnector.triggerEndObject
                : activeConnector.triggerStartObject;

            if (arrivalDoorObj != null)
            {
                var arrivalDoor = arrivalDoorObj.GetComponentInChildren<DoorVarcoScript>();
                if (arrivalDoor != null && !arrivalDoor.IsTraversable)
                {
                    arrivalDoor.TryOpen();
                    yield return new WaitForSeconds(0.6f);
                }
            }
            
            OnStairsTraversed?.Invoke(targetFloor);
        }


        // Walks to the end of the pending connector on the current floor.
        public void MoveToNextFloor()
        {
            bool isReverse = (_expData.pendingConnector.floorFrom != _expData.currentFloor);
            Vector3 navTarget = isReverse
                ? _expData.pendingConnector.triggerEndPosition
                : _expData.pendingConnector.triggerStartPosition;
            
            _navAgent.isStopped = false;
            SetDestination(navTarget);
        }


        // Walks into the node beyond a door, on the nearest point of the NavMesh (the door itself if none is
        // found).
        public void MoveToNextTarget(bool isTargetCorridor, DoorVarcoScript doorScript, GraphEdge edge, string newNodeId)
        {
            Vector3 enterTarget = ComputeNavigationTarget(isTargetCorridor, doorScript, edge, newNodeId);

            if (!NavMesh.SamplePosition(enterTarget, out var hit, 2f, NavMesh.AllAreas))
            {
                enterTarget = edge.position;
                if (!NavMesh.SamplePosition(enterTarget, out hit, 2f, NavMesh.AllAreas))
                {
                    hit.position = edge.position;
                    Debug.LogWarning($"[ExplNav] NavMesh not found near '{newNodeId}'.");
                }
            }
            enterTarget = hit.position;

            _navAgent.isStopped = false;
            SetDestination(enterTarget);
        }
    }
}