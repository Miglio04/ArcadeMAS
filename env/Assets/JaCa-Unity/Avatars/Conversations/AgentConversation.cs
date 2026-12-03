using UnityEngine;

/// <summary>
/// Conversation the agent is taking part in: the conversation GameObject created by ConversationRegistry, or
/// null.
/// </summary>
public class AgentConversation : MonoBehaviour
{
    private GameObject _conversation;
    public GameObject Conversation
    {
        set;
        get;
    }

}