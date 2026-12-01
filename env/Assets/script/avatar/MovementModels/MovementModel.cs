using System;
using System.Collections;
using System.Collections.Generic;
using script.environment;
using UnityEngine;
using UnityEngine.AI;

public abstract class MovementModel : MonoBehaviour
{
    [Tooltip("How closely the agent must face the target, from 0 to 1. " +
             "Higher values require the agent to turn further toward the target.")]
    public float lookAngle = 0.95f;

    protected Dictionary<string, Vector3> pointsOfInterestPositions = new Dictionary<string, Vector3>();

    protected NavMeshAgent agent;

    protected PlacesPositionFinder _placesPositionFinder;

    protected AgentState state = AgentState.Neutral;

    protected enum AgentState {
           RandomWalk,
           TargetedWalk,
           Neutral
    }
    
    public event Action<string> WalkStarted;
    public event Action<string> WalkingTowardsFriendStarted;
    public event Action<string> WalkingTowardsNonFriendStarted;
    public event Action DestinationReached;
    public event Action TargetedWalkStarted;
    public event Action RandomWalkStarted;
    
    public event Action TurningTowardsTarget;
    public event Action TurnedTowardsTarget;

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

    
    public void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        GameObject envManager = GameObject.Find("envManager");
        _placesPositionFinder = envManager != null
            ? envManager.GetComponent<EnvironmentManagerArtifact>().placesPositionFinder
            : null;
    }

    protected bool isStopped = false;
    public bool IsStopped
    {
        set
        {
            isStopped = value;
            if (agent != null) agent.isStopped = isStopped;
        }
    }

    public abstract void StartWalking();
    
    public abstract void HandleWalkMessage(WsMessage message, bool isAgent = false);
    
    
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

    private static bool IsAgentOnGameObject(NavMeshAgent agent, GameObject target, float threshold = 0.5f)
    {
        var agentXZ = new Vector3(agent.transform.position.x, 0, agent.transform.position.z);
        var targetXZ = new Vector3(target.transform.position.x, 0, target.transform.position.z);
        float distance = Vector3.Distance(agentXZ, targetXZ);
        return distance <= threshold;
    }

    public void MoveAndRotateTowardsTarget(string targetMove, string targetRotation)
    {
        state = AgentState.TargetedWalk;
        OnWalkStarted("Moving to " + targetMove);
        ReachDestination(targetMove); 
        
        StartCoroutine(RotateTowardsTarget(targetRotation));
        
    }

    public void StopAgent()
    {
        agent.isStopped = true;
        state = AgentState.Neutral;
    }
}
