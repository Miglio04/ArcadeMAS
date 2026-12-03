using UnityEngine;
using UnityEngine.AI;

public static class ConversationRules
{
    public static GameObject StartConversationWithTarget(
        string targetName,
        AgentConversation agentConversation,
        AgentConversation targetConversation,
        string agentName,
        AgentBeliefs beliefs
    )
    {
        if (!targetConversation.Conversation)
        {
            GameObject conversationObj = ConversationRegistry.CreateConversation(agentName, targetName);
            
            agentConversation.Conversation = conversationObj;
            targetConversation.Conversation = conversationObj;
            Debug.Log("Join Conversation: 2 members - " + targetConversation.Conversation.name );

            SocialDistance.SetupConversationDistance(
                conversationObj,
                targetName,
                agentName,
                beliefs
            );
            
            // creates the anchorPoint for agents to move towards to
            if (NavMesh.SamplePosition(conversationObj.transform.position, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
            {
                GameObject anchorPoint = new GameObject("AnchorPoint");
                anchorPoint.transform.position = hit.position;
                anchorPoint.transform.parent = conversationObj.transform;
            }

            return conversationObj;
        }
        var conversation = targetConversation.Conversation;
        
        Debug.Log("Join Conversation: FFormation - " + targetConversation.Conversation.name );
        JoinConversation(agentName, conversation, agentConversation);

        return null;
    }


    private static void JoinConversation(string agentName, GameObject conversationObj, AgentConversation agentConversation)
    {
        GameObject agentObj = GameObject.Find(agentName);
        if (agentObj == null)
        {
            Debug.LogWarning($"[JoinConversation] Agente '{agentName}' non trovato.");
            return;
        }

        ConversationRegistry.AddAgent(agentName, conversationObj, agentConversation);
        FFormation.ChangeFormation(conversationObj);
    }

    public static void LeaveConversation(string agentName, GameObject conversation, AgentConversation agentConversation)
    {
        ConversationRegistry.RemoveAgent(agentName, conversation, agentConversation);
        Debug.Log($"Agent {agentName} is leaving the conversation.");
        if (!ConversationRegistry.TryGetConversationData(conversation, out ConversationData conv))
        {
            Debug.Log($"La conversazione '{conversation}' è già stata rimossa.");
            return;
        }

        if (conv.Participants.Count > 1)
        {
            FFormation.ChangeFormation(conversation);
        }
        else
        {
            ConversationRegistry.RemoveLastParticipant(conv, conversation);
        }
    }
}