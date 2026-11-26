using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class WaypointMovement : MovementModel
{
    private int currentWP = 0;
    
    public float stoppingDistance = 1.0f;
    
    protected GameObject[] waypoints;

    // Start is called before the first frame update
    void Start()
    {
        agent = GetComponent<NavMeshAgent>();       
    }
    
    public GameObject[] Waypoints
    {
        set { waypoints = value; }
    }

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
    
    public override void StartWalking()
    {
        StartCoroutine(WalkRoutine());
    }

    private void HandleTargetedWalk(WalkData data, bool isAgent = false)
    {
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

    private IEnumerator WalkRoutine()
    {
        if (waypoints is not { Length: > 0 }) yield break;
        while (!isStopped)
        {
            if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance 
                                   && (!agent.hasPath || agent.velocity.sqrMagnitude == 0f))
            {
                Walk();
                currentWP++;
                if (currentWP >= waypoints.Length)
                {
                    currentWP = 0;
                    Array.Reverse(waypoints);
                }
            }

            yield return null; // Check every frame
        }
    }

    public void Walk()
    {
        if (!agent.hasPath || agent.velocity.magnitude < 0.1f)
        {            
            // Check if the random position is on the NavMesh  
            agent.SetDestination(waypoints[currentWP].transform.position);            
        }
    }
    
    protected void ResetStoppingDistance()
    {
        agent.stoppingDistance = stoppingDistance;
    }
    
    private void HandleRandomWalk()
    {
        ResetStoppingDistance();
        IsStopped = false;
        agent.ResetPath();
        OnWalkStarted("Walking");
        StartWalking();
            
        OnRandomWalkStarted();
    }
}
