using UnityEngine;

public static class ConversationRules
{
    public static GameObject StartConversationWithTarget(
        string targetName,
        AgentConversations agentConversations,
        AgentConversations targetConversations,
        string agentName,
        AgentBeliefs beliefs
    )
    {
        if (targetConversations == null || targetConversations.Conversations == null)
        {
            return null;
        }

        if (targetConversations.Conversations.Count == 0)
        {
            GameObject conversationObj = ConversationRegistry.CreateConversation(agentName, targetName);

            agentConversations.Conversations.Add(conversationObj.name);
            targetConversations.Conversations.Add(conversationObj.name);

            SocialDistance.SetupConversationDistance(
                conversationObj,
                targetName,
                agentName,
                beliefs
            );

            return conversationObj;
        }
        var conversation = targetConversations.Conversations[0];

        Debug.Log("FFormation!!!");
        JoinConversation(agentName, conversation, agentConversations);

        return null;
    }


    private static void JoinConversation(string agentName, string conversationName, AgentConversations agentConversations)
    {
        GameObject agentObj = GameObject.Find(agentName);
        if (agentObj == null)
        {
            Debug.LogWarning($"[JoinConversation] Agente '{agentName}' non trovato.");
            return;
        }

        ConversationRegistry.AddAgent(agentName, conversationName, agentConversations);
        FFormation.ChangeFormation(conversationName);
    }

    public static void LeaveConversation(string agentName, string conversationName, AgentConversations agentConversations)
    {
        ConversationRegistry.RemoveAgent(agentName, conversationName, agentConversations);
        var conv = ConversationRegistry.GetConversationData(conversationName);
        if (conv == null)
        {
            Debug.Log($"La conversazione '{conversationName}' è già stata rimossa.");
            return;
        }

        if (conv.Participants.Count > 1)
        {
            FFormation.ChangeFormation(conversationName);
        }
        else
        {
            ConversationRegistry.RemoveLastParticipant(conv, conversationName);
        }
    }
}