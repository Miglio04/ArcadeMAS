using UnityEngine;

/// <summary>
/// Generic social agent with no beliefs of its own: an AgentAvatarSocial that, with WaypointMovement, walks
/// through the waypoints chosen in the Inspector.
/// </summary>
public class BasicAvatar : AgentAvatarSocial
{ 
    public GameObject[] waypoints;

    // Passes the waypoints to WaypointMovement, if any.
    protected override void Awake()
    {
        base.Awake();
        JaCaMoAgentClassPath = "jacaunity.env.artifacts.AgentMasElement";
        
        if (movementModel is WaypointMovement waypointMovement && waypoints is { Length: > 0 }) 
            waypointMovement.Waypoints = waypoints;
    }
}
