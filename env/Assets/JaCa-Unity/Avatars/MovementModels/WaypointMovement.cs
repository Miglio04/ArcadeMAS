using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Movement along a list of waypoints, back and forth, when the mind asks for a "random" walk; any other
/// target is reached by name, then the agent turns towards it. After a targeted walk the agent resumes from
/// the next waypoint.
/// </summary>
public class WaypointMovement : MovementModel
{
    // Index of the current waypoint.
    private int currentWP = -1;
    
    // Stopping distance restored before a random walk.
    public float stoppingDistance = 1.0f;
    
    // Waypoints, set by the avatar.
    protected GameObject[] waypoints;

    // NavMeshAgent of this GameObject.
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();       
    }
    
    public GameObject[] Waypoints
    {
        set { waypoints = value; }
    }

    // Walk message of the mind: target "random" walks the waypoints, any other target is reached by name.
    public override void HandleWalkMessage(WsMessage message, bool isAgent = false)
    {
        print("[WaypointMovement] Message received: " + message.Data);
        // Avatar receives the type of artifact to reach
        WalkData walkData = message.Data.ToObject<WalkData>();

        if (walkData.Target == null) return;
            
        if (walkData.Target == "random")
        {
            OnRandomWalkStarted();
            UnityMainThreadDispatcher.Instance().Enqueue(HandleRandomWalk);
            return;
        }

        OnTargetedWalkStarted();
        UnityMainThreadDispatcher.Instance().Enqueue(() => { HandleTargetedWalk(walkData, isAgent); });
    }
    
    // Starts walking the waypoints.
    public override void StartWalking()
    {
        state = AgentState.RandomWalk;
        StartCoroutine(WalkRoutine());
    }

    // Walks to the target and turns towards it; isAgent tells whether the target is another agent.
    private void HandleTargetedWalk(WalkData data, bool isAgent = false)
    {
        // skip current Waypoint and start to move to the next one after the targeted walk
        if(state == AgentState.RandomWalk) currentWP++; 
        state = AgentState.TargetedWalk;
        print("Agent needs to reach destination.");

        // Avatar receives the type of artifact to reach
        OnWalkStarted("New destination: " + data.Target);
        if (isAgent)
            OnWalkingTowardsFriendStarted(data.Target);
        else
            OnWalkingTowardsNonFriendStarted(data.Target);
        ReachDestination( data.Target ); // if isAgent is true then stop when you reach the correct distance
        StartCoroutine(RotateTowardsTarget(data.Target));
    }

    // Coroutine: at each waypoint goes to the next one; at the end the list is reversed.
    private IEnumerator WalkRoutine()
    {
        if (waypoints is not { Length: > 0 }) yield break;
        while (!isStopped)
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance 
                                   && (!agent.hasPath || agent.velocity.sqrMagnitude == 0f)
                                   && state == AgentState.RandomWalk)
            {
                currentWP++;
                if (currentWP >= waypoints.Length)
                {
                    currentWP = 0;
                    Array.Reverse(waypoints);
                }
                Walk();
            }

            yield return null; // Check every frame
        }
        state = AgentState.Neutral;
    }

    // Walks to the current waypoint, if the agent is not already moving.
    public void Walk()
    {
        if (!agent.hasPath || agent.velocity.magnitude < 0.1f)
        {            
            // Destination: the current waypoint
            agent.SetDestination(waypoints[currentWP].transform.position);            
        }
    }
    
    // Restores the stopping distance of the waypoints.
    protected void ResetStoppingDistance()
    {
        agent.stoppingDistance = stoppingDistance;
    }
    
    // Back to the waypoints after a targeted walk.
    private void HandleRandomWalk()
    {
        ResetStoppingDistance();
        agent.ResetPath();
        IsStopped = false; 
        OnWalkStarted("Walking");
        StartWalking();
            
        OnRandomWalkStarted();
    }
}
