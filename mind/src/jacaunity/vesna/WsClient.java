package jacaunity.vesna;

import java.net.URI;
import java.net.URISyntaxException;
import java.nio.ByteBuffer;

import org.java_websocket.client.WebSocketClient;
import org.java_websocket.drafts.Draft;
import org.java_websocket.drafts.Draft_6455;
import org.java_websocket.handshake.ServerHandshake;

/**
 * WebSocket client of VesnaAgent, connected to the server of the body. Messages and errors go to
 * the WsClientMsgHandler set by the agent.
 * vesna keeps its own copy of the client (jacaunity.websocket has the one of the artifacts), so
 * that it depends on no other package of the library.
 */
public class WsClient extends WebSocketClient {

	private WsClientMsgHandler msgHandler;

	public WsClient(URI serverUri, Draft draft) {
		super(serverUri, draft);
	}

	public WsClient(URI serverURI) {
		super(serverURI);
	}

	// Receiver of the messages and errors.
	public void setMsgHandler(WsClientMsgHandler handler){
		this.msgHandler = handler;
	}

	@Override
	public void onOpen(ServerHandshake handshakedata) {
		System.out.println("[WsClient] new connection opened");
	}

	@Override
	public void onClose(int code, String reason, boolean remote) {
		System.out.println("[WsClient] Closed with exit code " + code + " additional info: " + reason);
	}

	@Override
	public void onMessage(String message) {
		if (msgHandler != null){
			msgHandler.handle_msg(message);
		}
	}

	@Override
	public void onMessage(ByteBuffer message) {
		System.out.println("received " + message);
	}

	@Override
	public void onError(Exception ex) {
		if ( msgHandler != null )
			msgHandler.handle_error( ex );
	}
}