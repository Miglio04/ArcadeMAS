using JaCa_Unity.Core.Types;
using UnityEngine;
using script.core.model;
using script.core.util;

[RequireComponent(typeof(ShopperBeliefs))]
/// <summary>
/// Avatar of a shopper of the CateMiki example: an AgentAvatarSocial of type Shopper (unless set otherwise)
/// with ShopperBeliefs (shopping list and budget) as initial beliefs, and its waypoints for WaypointMovement.
/// </summary>
public class ShopperAvatarScript : AgentAvatarSocial
{
    // Initial beliefs, movement model and waypoints.
    private WaypointMovement _waypointMovement;
    public GameObject[] waypoints;

    // Type and Java class of the agent; waypoints to the movement model.
    protected override void Awake()
    {
        base.Awake();   
        agentType = string.IsNullOrEmpty(AgentType) ? AgentTypes.Shopper : AgentType;
        JaCaMoAgentClassPath = "jacaunity.env.artifacts.AgentMasElement";
        if (movementModel is WaypointMovement waypointMovement && waypoints is { Length: > 0 }) 
            waypointMovement.Waypoints = waypoints;
        agentBeliefs = GetComponent<ShopperBeliefs>();
    }

    // Initial beliefs written in the .jcm file.
    public override AgentBeliefs AgentBeliefs => agentBeliefs;
}
