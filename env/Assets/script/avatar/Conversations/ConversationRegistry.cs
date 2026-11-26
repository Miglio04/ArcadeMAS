using System.Collections.Generic;
using UnityEngine;

public static class ConversationRegistry
{
    private static int _conversationCount = 1;
    public static Dictionary<string, ConversationData> ActiveConversationsRegistry = new Dictionary<string, ConversationData>();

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

    public static bool TryGetConversationData(GameObject conversationObj, out ConversationData conversation)
    {
        return ActiveConversationsRegistry.TryGetValue(conversationObj.name, out conversation);
    }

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
