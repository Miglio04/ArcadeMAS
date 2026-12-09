package jacaunity.chatbdi;

/**
 * Receiver of the answers of the agents to the user: the Unity chat connector
 * (ChatBdiWebSocketClient).
 */
public interface ChatBdiResponseListener {
    void onAgentResponse(String agent, String message);
}