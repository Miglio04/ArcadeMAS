using UnityEngine;
using script.core.model;

[RequireComponent(typeof(ShopperBeliefs))]
public class ShopperAvatarScript : AgentAvatarSocial
{
    public ShopperBeliefs shopperBeliefs;
    private WaypointMovement _waypointMovement;
    public GameObject[] waypoints;

    protected override void Awake()
    {
        base.Awake();   
        agentType = AgentType == AgentTypeEnum.None ? AgentTypeEnum.Shopper : AgentType;
        JaCaMoAgentClassPath = "artifact.lib.maselements.AgentMasElement";
        if (movementModel is WaypointMovement waypointMovement && waypoints is { Length: > 0 }) 
            waypointMovement.Waypoints = waypoints;
        shopperBeliefs = GetComponent<ShopperBeliefs>();
    }

    public override AgentBeliefs AgentBeliefs => shopperBeliefs;
}
