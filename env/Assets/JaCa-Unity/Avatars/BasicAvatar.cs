using UnityEngine;

public class BasicAvatar : AgentAvatarSocial
{ 
    public GameObject[] waypoints;

    protected override void Awake()
    {
        base.Awake();
        JaCaMoAgentClassPath = "jacaunity.env.artifacts.AgentMasElement";
        
        if (movementModel is WaypointMovement waypointMovement && waypoints is { Length: > 0 }) 
            waypointMovement.Waypoints = waypoints;
    }
}
