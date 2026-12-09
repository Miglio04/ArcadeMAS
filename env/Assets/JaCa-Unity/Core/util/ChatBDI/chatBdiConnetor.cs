using UnityEngine;
using System.Collections.Concurrent;
using Newtonsoft.Json;
using WebSocketSharp;

/// <summary>
/// WebSocket server for ChatBDI, on port 8080 by default: the Interpreter of the user agent connects to it.
/// SendMessageToServer sends what the user says to an agent (chatMessage); the answers (chatResponse) are
/// shown in the ChatBdiConversationScript of the agent that answered. Messages are handled in Update, on the
/// main thread.
/// </summary>
public class chatBdiConnetor : MonoBehaviour
{
    #region Settings & References
    [Header("Network Settings")]
    [Tooltip("The address used by the shared WebSocket channel")]
    [SerializeField] private string serverIP = "127.0.0.1";
    
    [Tooltip("The port used by the shared WebSocket channel")]
    [SerializeField] private int serverPort = 8080;
    #endregion

    #region Internal State Variables
    private WebSocketChannel webSocketChannel;
    private ConcurrentQueue<string> messageQueue;
    #endregion

    #region Unity Lifecycle (Start, Update, OnApplicationQuit)
    // Opens the WebSocket server.
    void Start()
    {
        messageQueue = new ConcurrentQueue<string>();
        var connectionInfo = new WSConnectionInfoModel(
            $"ws://{serverIP}:{serverPort}", "CHATBDI", gameObject.name);
        webSocketChannel = new WebSocketChannel(connectionInfo, OnWebSocketMessage);
        try
        {
            webSocketChannel.StartServer();
        }
        catch (System.Exception ex)
        {
            Debug.LogError("Unable to start ChatBDI WebSocket channel: " + ex.Message);
        }
    }

    // Handles one received message per frame: a chatResponse goes to the ChatBdiConversationScript of the
    // GameObject named like the agent.
    void Update()
    {
        if (messageQueue.TryDequeue(out string currentMessage))
        {
            Debug.Log("Received from server: " + currentMessage);
            ArtifactMessage message;
            try
            {
                message = JsonConvert.DeserializeObject<ArtifactMessage>(currentMessage);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("Malformed message from ChatBDI: " + ex.Message);
                return;
            }

            if (message == null || message.MessageType != "chatResponse")
                return;

            string agent = message.AgentName;
            GameObject agentObj = GameObject.Find(agent);
            
            if (agentObj != null)
            {
                ChatBdiConversationScript agentScript = agentObj.GetComponent<ChatBdiConversationScript>();
                if (agentScript != null)
                {
                    agentScript.updateTextFromBDI(message.MessagePayload);
                }
            }
        }
    }

    // Stops the server.
    void OnApplicationQuit()
    {
        if (webSocketChannel != null)
            webSocketChannel.StopServer();
    }
    #endregion

    #region Core Network Logic
    // Called on the WebSocket thread: only queues the message.
    private void OnWebSocketMessage(object sender, MessageEventArgs args)
    {
        if (args != null && !string.IsNullOrWhiteSpace(args.Data))
            messageQueue.Enqueue(args.Data);
    }

    // Sends a chatMessage with the text of the user and the agent it is addressed to.
    public void SendMessageToServer(string agent, string message)
    {
        if (webSocketChannel == null || string.IsNullOrWhiteSpace(message))
            return;

        var chatMessage = new ArtifactMessage("chatMessage", message, null, agent, null);
        webSocketChannel.sendMessage(JsonConvert.SerializeObject(chatMessage));
        Debug.Log("Message sent to ChatBDI over WebSocket: " + agent);
    }
    #endregion
}
