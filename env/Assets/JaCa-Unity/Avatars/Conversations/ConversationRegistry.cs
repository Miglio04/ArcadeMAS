using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Active conversations, by name of their GameObject (conversation_<n>), with their participants.
/// </summary>
public static class ConversationRegistry
{
    private static int _conversationCount = 1;
    public static Dictionary<string, ConversationData> ActiveConversationsRegistry = new Dictionary<string, ConversationData>();

    // Creates a conversation between two agents.
    public static GameObject CreateConversation(string agentName, string targetName){
        
        GameObject conversationObj = new GameObject($"conversation_{_conversationCount}");
        ActiveConversationsRegistry.Add(conversationObj.name, new ConversationData
        {
        Conversation = conversationObj,
        Participants = new List<string> { agentName, targetName }
        });

        _conversationCount++;

        return conversationObj;
    }

    // Adds an agent to a conversation and links it to its AgentConversation.
    public static void AddAgent(string agentName, GameObject conversationObj, AgentConversation agentConversation)
    {
        if (ActiveConversationsRegistry.TryGetValue(conversationObj.name, out ConversationData conversation))
        {
            if (!conversation.Participants.Contains(agentName))
            {
                conversation.Participants.Add(agentName);
                agentConversation.Conversation = conversationObj;
                Debug.Log($"Add agent '{agentName}' to conversation '{conversationObj.name}'.");
            }
        }
        else
        {
            Debug.LogWarning($"AddAgentToConversation: conversation '{conversationObj.name}' not found .");
        }
    }

    // Removes an agent from a conversation.
    public static void RemoveAgent(string agentName, GameObject conversationObj, AgentConversation agentConversation)
    {
        if (ActiveConversationsRegistry.TryGetValue(conversationObj.name, out ConversationData conversation))
        {
            if (conversation.Participants.Contains(agentName))
            {
                conversation.Participants.Remove(agentName);
                agentConversation.Conversation = null;
                Debug.Log($"Removed agent '{agentName}' from conversation '{conversationObj.name}'.");
            }
            else
            {
                Debug.LogWarning("RemoveAgentFromConversation: " +
                                 $"agent '{agentName}' is not a participant of conversation '{conversationObj.name}'.");
            }
        }
        else
        {
            Debug.LogWarning($"RemoveAgentFromConversation: conversation '{conversationObj.name}' not found.");
        }
    }

    // Removes the conversation from the registry and destroys its GameObject.
    private static void DeleteObject(string conversationName)
    {
        if (ActiveConversationsRegistry.Remove(conversationName, out ConversationData conversationData))
        {
            Object.Destroy(conversationData.Conversation);
            Debug.Log($"Deleted conversation object '{conversationName}'.");
        }
        else
        {
            Debug.LogWarning($"DeleteObject: conversation '{conversationName}' not found.");
        }
    }

    // Data of a conversation, if it is still active.
    public static bool TryGetConversationData(GameObject conversationObj, out ConversationData conversation)
    {
        return ActiveConversationsRegistry.TryGetValue(conversationObj.name, out conversation);
    }

    // Ends a conversation: removes the last participant, if one is left, and deletes the conversation.
    public static void RemoveLastParticipant(ConversationData conv, GameObject conversationObj)
    {
        if (conv.Participants.Count == 1)
        {
            string lastAgent = conv.Participants[0];
            GameObject lastObj = GameObject.Find(lastAgent);
            if (lastObj != null)
            {
                var lastConvs = lastObj.GetComponent<AgentConversation>();
                if (lastConvs != null)
                {
                    RemoveAgent(lastAgent, conversationObj, lastConvs);
                }
            }
        }

        DeleteObject(conversationObj.name);
        Debug.Log($"Conversazione '{conversationObj.name}' terminata e rimossa.");
    }
}
