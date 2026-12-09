package jacaunity.websocket;

/**
 * Receiver of the messages of WsClient; the artifacts pass their onMessageReceived.
 */
public interface WsClientMsgHandler {
    
    void handleMsg(String msg);

}