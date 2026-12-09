using JaCa_Unity.Core.Types;
using script.core.util;
using UnityEngine;
using WebSocketSharp;

/// <summary>
/// Body of the explorer agent: it walks through the rooms of the building and discovers the topological graph
/// (ExplorationManager, BeliefTransmitter). Its type is Explorer unless another one is chosen, and its
/// WebSocket server starts at once, without waiting for RunJacamo.
/// </summary>
public class ExplorerAvatar : AgentAvatarSocial
{
    protected override void Awake()
    {
        agentType = AgentType.IsNullOrEmpty() ? AgentTypes.Explorer : AgentType;
        JaCaMoAgentClassPath = "jacaunity.env.artifacts.AgentMasElement";

        base.Awake();
        if (movementModel == null)
            Debug.LogWarning($"[{name}] MovementModel not found.");
        _ = startServer();
    }
    
    // The explorer does not use the movement events of AgentAvatarSocial.
    protected override void EventSetup() { }

    protected override void EventDestroy() { }
}
