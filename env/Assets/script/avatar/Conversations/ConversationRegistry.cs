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

    public static int GetParticipantsCount(string conversation){
        if (ActiveConversationsRegistry.TryGetValue(conversation, out ConversationData conv))
            return conv.Participants.Count;
        return 0;
    }

    public static Vector3 GetObjectPosition(string conversationName)
    {
        ActiveConversationsRegistry.TryGetValue(conversationName, out ConversationData data);
        return data?.Conversation.transform.position ?? Vector3.zero;
    }

    public static void AddAgent(string agentName, string conversationName, AgentConversations agentConversations)
    {
        if (ActiveConversationsRegistry.TryGetValue(conversationName, out ConversationData conversation))
        {
            if (!conversation.Participants.Contains(agentName))
            {
                conversation.Participants.Add(agentName);
                agentConversations.Conversations.Add(conversationName);
                Debug.Log($"Add agent '{agentName}' to conversation '{conversationName}'.");
            }
        }
        else
        {
            Debug.LogWarning($"AddAgentToConversation: conversation '{conversationName}' not found .");
        }
    }

    public static void RemoveAgent(string agentName, string conversationName, AgentConversations agentConversations)
    {
        if (ActiveConversationsRegistry.TryGetValue(conversationName, out ConversationData conversation))
        {
            if (conversation.Participants.Contains(agentName))
            {
                conversation.Participants.Remove(agentName);
                agentConversations.Conversations.Remove(conversationName);
                Debug.Log($"Removed agent '{agentName}' from conversation '{conversationName}'.");
            }
            else
            {
                Debug.LogWarning("RemoveAgentFromConversation: " +
                                 $"agent '{agentName}' is not a participant of conversation '{conversationName}'.");
            }
        }
        else
        {
            Debug.LogWarning($"RemoveAgentFromConversation: conversation '{conversationName}' not found.");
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

    public static bool ConversationExists(string conversationName)
    {
        return ActiveConversationsRegistry.ContainsKey(conversationName);
    }

    public static ConversationData GetConversationData(string conversationName)
    {
        return ActiveConversationsRegistry.GetValueOrDefault(conversationName);
    }

    public static void RemoveLastParticipant(ConversationData conv, string conversationName)
    {
        if (conv.Participants.Count == 1)
        {
            string lastAgent = conv.Participants[0];
            GameObject lastObj = GameObject.Find(lastAgent);
            if (lastObj != null)
            {
                var lastConvs = lastObj.GetComponent<AgentConversations>();
                if (lastConvs != null)
                {
                    RemoveAgent(lastAgent, conversationName, lastConvs);
                }
            }
        }

        DeleteObject(conversationName);
        Debug.Log($"Conversazione '{conversationName}' terminata e rimossa.");
    }
}
