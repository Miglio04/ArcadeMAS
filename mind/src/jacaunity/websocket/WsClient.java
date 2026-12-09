package jacaunity.websocket;

import java.net.URI;
import java.nio.ByteBuffer;

import org.java_websocket.client.WebSocketClient;
import org.java_websocket.drafts.Draft;
import org.java_websocket.handshake.ServerHandshake;

/**
 * WebSocket client used by the artifacts (AbstractMasElement) to connect to the server of their
 * Unity body. Every message received goes to the WsClientMsgHandler set by the artifact.
 */
public class WsClient extends WebSocketClient {

	private WsClientMsgHandler msgHandler;

	public WsClient(URI serverUri, Draft draft) {
		super(serverUri, draft);
	}

	public WsClient(URI serverURI) {
		super(serverURI);
	}

	// Receiver of the messages.
	public void setMsgHandler(WsClientMsgHandler handler){
		this.msgHandler = handler;
	}

	@Override
	public void onOpen(ServerHandshake handshakedata) {
		System.out.println("[WsClient] new connection opened");
	}

	@Override
	public void onClose(int code, String reason, boolean remote) {
		System.out.println("[WsClient] closed with exit code " + code + " additional info: " + reason);
	}

	@Override
	public void onMessage(String message) {
		if (msgHandler != null){
			msgHandler.handleMsg(message);
		}
	}

	@Override
	public void onMessage(ByteBuffer message) {
		System.out.println("received " + message);
	}

	@Override
	public void onError(Exception ex) {
		System.err.println("an error occurred:" + ex);
	}
}