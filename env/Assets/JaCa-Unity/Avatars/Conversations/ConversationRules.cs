using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// When agents start, join and leave conversations.
/// </summary>
public static class ConversationRules
{
    // If the target is not talking, creates a conversation between the two, places it at the social distance
    // (SocialDistance) and returns it: the agent walks to it. Otherwise the agent joins the conversation of
    // the target, FFormation moves everyone, and null is returned.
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


    // Adds the agent to the conversation and rearranges the formation.
    private static void JoinConversation(string agentName, GameObject conversationObj, AgentConversation agentConversation)
    {
        GameObject agentObj = GameObject.Find(agentName);
        if (agentObj == null)
        {
            Debug.LogWarning($"[JoinConversation] Agent '{agentName}' not found.");
            return;
        }

        ConversationRegistry.AddAgent(agentName, conversationObj, agentConversation);
        FFormation.ChangeFormation(conversationObj);
    }

    // Removes the agent from the conversation: with more than one participant left the formation changes,
    // otherwise the conversation ends.
    public static void LeaveConversation(string agentName, GameObject conversation, AgentConversation agentConversation)
    {
        ConversationRegistry.RemoveAgent(agentName, conversation, agentConversation);
        Debug.Log($"Agent {agentName} is leaving the conversation.");
        if (!ConversationRegistry.TryGetConversationData(conversation, out ConversationData conv))
        {
            Debug.Log($"The conversation '{conversation}' has already been removed.");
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