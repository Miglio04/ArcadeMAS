using System;
using UnityEngine;
using WebSocketSharp;
using WebSocketSharp.Server;

/// <summary>
/// WebSocket server of one avatar or artifact (websocket-sharp), on the port of its connection info. The Java
/// side connects as a client; onMessageHandler receives its messages and sendMessage broadcasts to every
/// connected client.
/// </summary>
public class WebSocketChannel
{
    private WebSocketServer wss;
    private WSConnectionInfoModel connectionInfo;
    public WSConnectionInfoModel ConnectionInfoModel => connectionInfo;

    private EventHandler<MessageEventArgs> onMessageHandler;

    // Server without a message handler: the messages received are only logged.
    public WebSocketChannel(WSConnectionInfoModel connectionInfo)
    {
        this.connectionInfo = connectionInfo;
        string url = connectionInfo.getUrl(); // e.g. "ws://localhost:8080"
        Uri uri = new Uri(url);
        wss = new WebSocketServer(uri.Port);
    }

    // Server whose messages go to onMessage.
    public WebSocketChannel( WSConnectionInfoModel connectionInfo, System.EventHandler<WebSocketSharp.MessageEventArgs> onMessage ) {
        this.connectionInfo = connectionInfo;
        this.onMessageHandler = onMessage;
        string url = connectionInfo.getUrl(); // e.g. "ws://localhost:8080"
        Uri uri = new Uri(url);
        wss = new WebSocketServer(uri.Port);
    }

    // True after StartServer, false after StopServer.
    public bool IsServerRunning { get; private set; } = false;

    // True when the Java side is connected.
    public bool HasConnectedClients =>
        IsServerRunning &&
        wss.WebSocketServices["/"].Sessions.Count > 0;

    // Adds the service on "/" and starts listening.
    public void StartServer()
    {
        wss.KeepClean = false; // inactive sessions are not closed
        wss.AddWebSocketService<CustomWebSocketBehavior>("/", () => new CustomWebSocketBehavior( onMessageHandler ) );
        wss.Start();
        IsServerRunning = true;
        Debug.Log($"WebSocket server started on port {wss.Port}");
    }

    // Stops the server, if it is running.
    public void StopServer()
    {
        if (IsServerRunning)
        {
            wss.Stop();
            IsServerRunning = false;
            Debug.Log("WebSocket server stopped.");
        }
    }

    // Sends the message to every connected client.
    public void sendMessage(string message)
    {
        Debug.Log("Sending message to all clients: " + message);

        wss.WebSocketServices["/"].Sessions.Broadcast(message);
    }

    // Session of one client: passes its messages to the handler of the channel and logs connections and
    // errors.
    public class CustomWebSocketBehavior : WebSocketBehavior
    {

    	private EventHandler<MessageEventArgs> onMessageHandler;

     	public CustomWebSocketBehavior( EventHandler<MessageEventArgs> onMessageHandler)
     	{
     		this.onMessageHandler = onMessageHandler;
     	}

      // Passes the message to the handler; an exception of the handler is logged and does not close the
      // session.
      protected override void OnMessage(MessageEventArgs e)
{
    Debug.Log("Server received message: " + e.Data);
    Debug.Log($"[WS] handler null: {onMessageHandler == null}");
    try
    {
        onMessageHandler?.Invoke(this, e);
    }
    catch (Exception ex)
    {
        Debug.LogError($"[WS] EXCEPTION in handler: {ex.Message}\n{ex.StackTrace}");
    }
}

        // Logs the connections, disconnections and errors of the client.
        protected override void OnOpen()
        {
            Debug.Log("Client connected.");
        }

        protected override void OnClose(CloseEventArgs e)
        {
            Debug.Log($"Client disconnected with reason: {e.Reason}");  
        }

        protected override void OnError(ErrorEventArgs e)
        {
            Debug.LogError("WebSocket Server Error: " + e.Message);
        }
    }
}
