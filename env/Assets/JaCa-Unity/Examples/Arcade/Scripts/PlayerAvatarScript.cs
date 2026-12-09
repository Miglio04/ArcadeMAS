using JaCa_Unity.Core.Types;
using JaCa_Unity.Examples.Arcade.Scripts;
using UnityEngine;
using script.core.model;
using script.core.util;

[RequireComponent(typeof(PlayerBeliefs))]
/// <summary>
/// Avatar of an arcade player: an AgentAvatarSocial of type Player (unless set otherwise) with PlayerBeliefs
/// (budget, tokens, token price) as initial beliefs, and its waypoints for WaypointMovement.
/// </summary>
public class PlayerAvatarScript : AgentAvatarSocial
{
    public GameObject[] waypoints;

    // Type, Java class and WebSocket server of the agent; waypoints to the movement model.
    protected override void Awake()
    {
        base.Awake();   
        agentType = string.IsNullOrEmpty(AgentType) ? ArcadeAgentTypes.Player: AgentType;
        JaCaMoAgentClassPath = "jacaunity.env.artifacts.AgentMasElement";
        _ = startServer(); // check if we need to move this one class above
        if (movementModel is WaypointMovement waypointMovement && waypoints is { Length: > 0 }) 
            waypointMovement.Waypoints = waypoints;
        agentBeliefs = GetComponent<PlayerBeliefs>();
    }

    // Tells the mind that the user interacted with the player (userInteraction).
    public void handleUserInteraction(){
        var jacamoJsonString = UnityJacamoIntegrationUtil
            .CreateAndConvertJacamoMessageIntoJsonString("userInteraction", 
                null, 
                null, 
                "player", 
                "user");
        
        Debug.Log("Sending user interaction message to JaCaMo brain: " + jacamoJsonString);
        
        SendMessageToJaCaMoBrain(jacamoJsonString);
    }

    // Initial beliefs written in the .jcm file.
    public override AgentBeliefs AgentBeliefs => agentBeliefs;
}