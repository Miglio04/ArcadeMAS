using System;
using UnityEngine;

namespace script.avatar.ExplorationHelpers
{
    // States of the explorer: walking to a corridor and along it, looking around, inspecting and crossing
    // doors, entering rooms, backtracking, and crossing connectors.
    public enum State
    {
        Idle, MovingToPole, Transiting, WaitingAtPoleB,
        Rotating360, MovingToDoor, InspectingDoor,
        EnteringRoom, InsideRoom, Backtracking,
        MovingToConnector, Completed, TraversingStairs
    }
    
    
    /// <summary>
    /// State of the explorer and what it does in each state, frame by frame. It only checks arrivals and
    /// timeouts and raises events; ExplorationManager reacts to them and calls the other helpers.
    /// </summary>
    public class StateMachine : MonoBehaviour
    {
        // Time spent backtracking, waiting idle and transiting a corridor.
        private float _backtrackTimer = 0f;

        private float _idleTimer = 0f;
        
        private float _transitTimer = 0f;
        
        private State _state = State.Idle;
        
        private ExplorationData _expData;
        private GraphConstruction _graphConstruction;
        private ExplorationNavigation _expNav;

        // Events handled by ExplorationManager.
        public static event Action OnCurrentNodeNullAfterBacktracking;
        public static event Action OnNavigationToCorridorEnded;
        public static event Action<string, string, Vector3> OnPoleTouchedWhileTransiting;
        public static event Action<string, string, Vector3> OnPoleTouchedWhileIdle;
        public static event Action OnNextActionNeeded;
        public static event Action OnRotationCompleted;
        public static event Action<bool> OnRotationRequested;
        public static event Action<GraphEdge> OnDoorTraversable;


        // The other helpers on this GameObject.
        void Awake()
        {
            _expData = GetComponent<ExplorationData>();
            _expNav = GetComponent<ExplorationNavigation>();
            _graphConstruction = GetComponent<GraphConstruction>();
        }
        
        // One step of the current state, called every frame by ExplorationManager.
        public void Tick()
        {
            switch (_state)
            {
                case State.MovingToPole:      UpdateMovingToPole();      break;
                case State.Transiting:        UpdateTransiting();        break;
                case State.Rotating360:       UpdateRotating360();       break;
                case State.MovingToDoor:      UpdateMovingToDoor();      break;
                case State.InspectingDoor:    UpdateInspectingDoor();    break;
                case State.EnteringRoom:      UpdateEnteringRoom();      break;
                case State.InsideRoom:        UpdateInsideRoom();        break;
                case State.Idle:          UpdateIdle();          break;
                case State.Backtracking:  UpdateBacktracking();  break;
                case State.MovingToConnector: UpdateMovingToConnector(); break;
            }
        }
        
        // Pole reached, or timeout: the walk to the corridor is over.
        private void UpdateMovingToPole()
        {
            _expData.movingToPoleTimer += Time.deltaTime;

            if (_expData.movingToPoleTimer >= _expData.poleTimeoutSeconds)
            {
                _expData.movingToPoleCorridorId = null;
                _expData.movingToPoleTimer = 0f;
                OnNavigationToCorridorEnded?.Invoke();
                return;
            }

            if (_expNav.PathPending) return;
            if (_expNav.ArrivedAtPole)
            {
                _expData.movingToPoleCorridorId = null;
                _expData.movingToPoleTimer = 0f;
                OnNavigationToCorridorEnded?.Invoke();
            }
        }
        
        // Pole B reached, or timeout: treated as pole B ("B_fallback").
        private void UpdateTransiting()
        {
            _transitTimer += Time.deltaTime;

            if (_expNav.PathPending && _transitTimer < _expData.poleTimeoutSeconds) return;

            if (_expNav.ArrivedAtPole || _transitTimer >= _expData.poleTimeoutSeconds)
            {
                _transitTimer = 0f;
                _expData.pendingCorridorId = _expData.transitCorridorId;
                _expData.pendingPoleId     = "B_fallback";
                _expData.pendingPolePos    = _expData.poleBPos;
                OnNavigationToCorridorEnded?.Invoke();
            }
        }
        
        // Turns on the spot; after a full turn the next action is requested.
        private void UpdateRotating360()
        {
            _expNav.Stop();
            float step = _expData.rotationSpeed * Time.deltaTime;
            transform.Rotate(0, step, 0);
            _expData.rotationAccum += step;

            if (_expData.rotationAccum >= 360f)
            {
                OnRotationCompleted?.Invoke();
                OnNextActionNeeded?.Invoke();
            }
        }

        // Near enough to the door: stops and inspects it.
        private void UpdateMovingToDoor()
    {
        if (_expNav.PathPending) return;
        if (_expNav.InsideInspectionDistance)
        {
            _expNav.Stop();
            _state = State.InspectingDoor;
        }
    }

    // A locked door, or one that does not open, is marked explored and skipped; otherwise OnDoorTraversable.
    private void UpdateInspectingDoor()
    {
        if (_expData.currentEdge == null) { OnNextActionNeeded?.Invoke(); return; }

        if (_expData.currentEdge.doorState == DoorState.Locked)
        {
            _graphConstruction.MarkGraphEdgeExplored(_expData.currentEdge, null);
            _expData.currentEdge = null;
            OnNextActionNeeded?.Invoke();
            return;
        }

        var door = ExplorationUtils.FindDoorScript(_expData.currentEdge.id);
        if (door != null && !door.IsTraversable && !door.TryOpen())
        {
            _expData.currentEdge.doorState = DoorState.Locked;
            _graphConstruction.MarkGraphEdgeExplored(_expData.currentEdge, null);
            _expData.currentEdge = null;
            OnNextActionNeeded?.Invoke();
            return;
        }
        OnDoorTraversable?.Invoke(_expData.currentEdge);
    }

    // Inside the room, or timeout: asks to look around the room.
    private void UpdateEnteringRoom()
    {
        if (_expNav.PathPending) return;
        _expData.enteringRoomTimer += Time.deltaTime;

      if (_expNav.Arrived || _expData.enteringRoomTimer >= _expData.enteringRoomTimeout)
        {
            _expData.enteringRoomTimer = 0f;
            // Parameter is true if we are inside a room.
            OnRotationRequested?.Invoke(true);
        }
    }

    // Asks to look around the room.
    private void UpdateInsideRoom() => OnRotationRequested?.Invoke(true);

    // Arrived, no path, or timeout: the current node of the graph becomes the current node, then Idle.
    private void UpdateBacktracking()
    {
        if (_expNav.PathPending) return;

        _backtrackTimer += Time.deltaTime;
        bool arrived = _expNav.Arrived;
        bool pathFailed = !_expNav.HasPath;
        bool timedOut   = _backtrackTimer >= _expData.backtrackTimeout;

        if (arrived || pathFailed || timedOut)
        {
            _backtrackTimer = 0f;
            
            _expData.currentNodeId = _graphConstruction.GraphReader.CurrentNodeId;
            if (string.IsNullOrEmpty(_expData.currentNodeId)) { OnCurrentNodeNullAfterBacktracking?.Invoke(); return; }

            Debug.Log(
                $"[StateMachine] Backtrack completed in {_expData.currentNodeId}." +
                $" Waiting for next action.");
            _state = State.Idle;
            OnNextActionNeeded?.Invoke();
        }
    }

    // At the connector: starts crossing it towards its other floor.
    private void UpdateMovingToConnector()
    {
        if (_expNav.PathPending) return;
        if (_expData.pendingConnector != null && _expNav.ArrivedAtConnector)
        {
            int targetFloor = (_expData.pendingConnector.floorFrom == _expData.currentFloor)
                ? _expData.pendingConnector.floorTo
                : _expData.pendingConnector.floorFrom;
            _state = State.TraversingStairs;
            
            StartCoroutine(_expNav.TraverseStairsThen(targetFloor));
        }
    }
    
    // If a corridor is waiting, after arriving (or 2 seconds) walks to its nearest pole.
    private void UpdateIdle()
    {
        if (string.IsNullOrEmpty(_expData.idleTargetCorridorId)) return;
        if (_expNav.PathPending) return;

        _idleTimer += Time.deltaTime;

        bool arrived  = _expNav.Arrived;
        bool timedOut = _idleTimer >= 2.0f;

        if (!arrived && !timedOut) return;

        _idleTimer = 0f;
        var corridorData = ExplorationUtils.FindCorridorData(_expData.idleTargetCorridorId);
        if (corridorData == null) { _expData.idleTargetCorridorId = null; return; }

        _expNav.BeginMovingToPole(transform.position, _expData.idleTargetCorridorId, corridorData);
        SetState(State.MovingToPole);
    }

    // Sets and checks the current state.
    public void SetState(State otherState) => _state = otherState;

    
    public bool IsState(State otherState) => _state == otherState;
        
    // A pole was touched: passes it on according to the state; in any other state the poles of the corridor
    // are reset.
    public void HandlePoleTouched(string corridorId, string poleId, Vector3 polePos)
    {
        Debug.Log($"[StateMachine] Physical signal sent by {corridorId}_{poleId}." +
                  $" State: {_state}.");

        if (_state == State.Transiting && corridorId == _expData.transitCorridorId)
        {
            OnPoleTouchedWhileTransiting?.Invoke(corridorId, poleId, polePos);
            return;
        }

        if (_state == State.MovingToPole && corridorId == _expData.pendingCorridorId)
        {
            _expData.pendingPolePos = polePos;
            OnNavigationToCorridorEnded?.Invoke();
            return;
        }

        if (_state == State.Idle)
        {
            OnPoleTouchedWhileIdle?.Invoke(corridorId, poleId, polePos);
            return;
        }

        ExplorationUtils.ResetCorridorPoles(corridorId);
    }

    // Walks back to targetNode; a corridor pole needs no walk and the explorer goes Idle at once.
    public void DoBacktrack(string targetNode, GraphNode targetData)
    {
        if (targetNode == null) { return; }
        _backtrackTimer = 0f;
        
        // If the target is a corridor pole, skip the physical movement.
        if (targetNode.EndsWith("_A") || targetNode.EndsWith("_B"))
        {
            _expData.currentNodeId  = targetNode;
            Debug.Log($"[StateMachine] Backtrack pointing to corridor node '{targetNode}' — " +
                      $"Skip physical movement.");
            _state = State.Idle;
            OnNextActionNeeded?.Invoke();
            return;
        }

        _expNav.BacktrackToNode(targetData.position);
        _state = State.Backtracking;
    }

    // If the state is initialState, runs action and moves to endingState.
    public bool TryTransition(State initialState, State endingState, Action action)
    {
        if (!IsState(initialState))
            return false;
        
        action?.Invoke();
        SetState(endingState);
        return true;
    }

    // If condition is true, moves to endingState.
    public bool TransitionWithCondition(State endingState, Func<bool> condition)
    {
        if (condition?.Invoke() != true) return false;
        SetState(endingState);
        return true;
    }

    }
}