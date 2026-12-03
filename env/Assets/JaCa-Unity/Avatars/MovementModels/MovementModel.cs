using System;
using System.Collections;
using System.Collections.Generic;
using script.environment;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Base class of the movement models (WaypointMovement, TopologicalMovement). It owns the NavMeshAgent,
/// reaches a destination by name (its AnchorPoint child, or the PlacesPositionFinder of envManager), turns
/// towards a target, and raises the walk events that AgentAvatar sends to the mind. Subclasses handle the
/// walk messages of the mind.
/// </summary>
public abstract class MovementModel : MonoBehaviour
{
    [Tooltip("How closely the agent must face the target, from 0 to 1. " +
             "Higher values require the agent to turn further toward the target.")]
    public float lookAngle = 0.95f;

    // Known places by name.
    protected Dictionary<string, Vector3> pointsOfInterestPositions = new Dictionary<string, Vector3>();

    protected NavMeshAgent agent;

    // Position finder of envManager, used when no GameObject has the name of the destination.
    protected PlacesPositionFinder _placesPositionFinder;

    // Kind of walk in progress.
    protected AgentState state = AgentState.Neutral;

    // Random walk on the waypoints, walk to a target, or no walk.
    protected enum AgentState {
           RandomWalk,
           TargetedWalk,
           Neutral
    }
    
    // Walk events, listened to by AgentAvatar.
    public event Action<string> WalkStarted;
    public event Action<string> WalkingTowardsFriendStarted;
    public event Action<string> WalkingTowardsNonFriendStarted;
    public event Action DestinationReached;
    public event Action TargetedWalkStarted;
    public event Action RandomWalkStarted;
    
    public event Action TurningTowardsTarget;
    public event Action TurnedTowardsTarget;

    // Raisers of the events above, for the subclasses.
    protected void OnWalkStarted(string value)
    {
        WalkStarted?.Invoke(value);
    }

    protected void OnWalkingTowardsFriendStarted(string value)
    {
        WalkingTowardsFriendStarted?.Invoke(value);
    }

    protected void OnWalkingTowardsNonFriendStarted(string value)
    {
        WalkingTowardsNonFriendStarted?.Invoke(value);
    }

    protected void OnDestinationReached()
    {
        DestinationReached?.Invoke();
    }

    protected void OnTargetedWalkStarted()
    {
        TargetedWalkStarted?.Invoke();
    }

    protected void OnRandomWalkStarted()
    {
        RandomWalkStarted?.Invoke();
    }
    
    protected void OnTurningTowardsTarget()
    {
        TurningTowardsTarget?.Invoke();
    }

    protected void OnTurnedTowardsTarget()
    {
        TurnedTowardsTarget?.Invoke();
    }

    
    // NavMeshAgent of this GameObject and position finder of envManager (null if there is no envManager).
    public void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        GameObject envManager = GameObject.Find("envManager");
        _placesPositionFinder = envManager != null
            ? envManager.GetComponent<EnvironmentManagerArtifact>().placesPositionFinder
            : null;
    }

    // Stops or restarts the NavMeshAgent.
    protected bool isStopped = false;
    public bool IsStopped
    {
        set
        {
            isStopped = value;
            if (agent != null) agent.isStopped = isStopped;
        }
    }

    // Starts the walk of the model (e.g. the first waypoint).
    public abstract void StartWalking();
    
    // Handles a movement message from the mind (isAgent: the target is another agent).
    public abstract void HandleWalkMessage(WsMessage message, bool isAgent = false);
    
    
    // Walks to the AnchorPoint of the GameObject named dest; otherwise asks the position finder.
    protected void ReachDestination(string dest)
    {
        IsStopped = false;
        
        var destObject = GameObject.Find(dest);
        if (destObject == null)
        {
            Debug.LogWarning($"No object found with name {dest}.");
            LookForPlaceWithPositionFinder(dest);
            return;
        }
        var child = destObject.transform.Find("AnchorPoint");
        if (child == null)
        {
            Debug.LogWarning($"AnchorPoint not found in {destObject.name}");
            LookForPlaceWithPositionFinder(dest);
            return;
        }

        Debug.Log($"Found position for {dest}, navigating to anchor point {child.position}.");
        agent.SetDestination(child.transform.position);
    }

    // Walks to the place dest of the position finder, on the nearest point of the NavMesh.
    private void LookForPlaceWithPositionFinder(string dest)
    {
        if (_placesPositionFinder == null)
        {
            Debug.LogWarning($"Cannot reach {dest}: no object with that name and no Places Position Finder on envManager.");
            return;
        }
        if (_placesPositionFinder.TryGetPlacePosition(dest, out Vector3 position))
        {
            Debug.Log($"Found position for {dest}.");
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
                position = hit.position;
            agent.SetDestination(position);
                
        }
    }
    
    // Coroutine: once the agent has stopped, turns it towards the target until it faces it (lookAngle) or
    // stands on it.
    protected IEnumerator RotateTowardsTarget(string target)
    {
        yield return new WaitUntil(() =>
            !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance &&
            (!agent.hasPath || agent.velocity.sqrMagnitude == 0f)
        );
        Debug.Log($"Agent {name} is starting to turn towards " + target);
        agent.ResetPath();
        GameObject targetObj = GameObject.Find(target);
        if (!targetObj)
        {
            Debug.Log($"Target named '{target}' not found.");
            yield break;
        }
        Vector3 dir = (targetObj.transform.position - transform.position).normalized;
        float dotProd = Vector3.Dot(transform.forward, dir);
        OnTurningTowardsTarget();
        while (dotProd < lookAngle && !IsAgentOnGameObject(agent, targetObj))
        {
            Quaternion lookRotation = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 3.0f);

            dir = (targetObj.transform.position - transform.position).normalized;
            dotProd = Vector3.Dot(transform.forward, dir);
            yield return null;
        }
        OnTurnedTowardsTarget();
        IsStopped = true;
    }

    // True if the agent is within threshold of the target, on the ground plane.
    private static bool IsAgentOnGameObject(NavMeshAgent agent, GameObject target, float threshold = 0.5f)
    {
        var agentXZ = new Vector3(agent.transform.position.x, 0, agent.transform.position.z);
        var targetXZ = new Vector3(target.transform.position.x, 0, target.transform.position.z);
        float distance = Vector3.Distance(agentXZ, targetXZ);
        return distance <= threshold;
    }

    // Walks to targetMove, then turns towards targetRotation.
    public void MoveAndRotateTowardsTarget(string targetMove, string targetRotation)
    {
        state = AgentState.TargetedWalk;
        OnWalkStarted("Moving to " + targetMove);
        ReachDestination(targetMove); 
        
        StartCoroutine(RotateTowardsTarget(targetRotation));
        
    }

    // Stops the agent and ends the walk.
    public void StopAgent()
    {
        agent.isStopped = true;
        state = AgentState.Neutral;
    }
}
