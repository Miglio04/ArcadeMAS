using System;
using System.Threading.Tasks;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// Base of every Unity element linked to JaCaMo (avatars and artifacts). It owns the WebSocket server of the
/// element: the Java side (VesnaAgent or the CArtAgO artifact) connects to ws://localhost:<port> as a client.
/// objInUse is the GameObject whose name identifies the connection.
/// </summary>
public abstract class AbstractMasElement : MonoBehaviour
{
    public GameObject objInUse;
    public string port;
    protected WebSocketChannel wsChannel;
    public WebSocketChannel WsChannel => wsChannel;
    public string Port => port;

    // Creates the WebSocket channel on the port of the element; OnMessage handles the messages of the Java
    // side. The server starts later, in startServer.
    protected void initializeWebSocketConnection(System.EventHandler<WebSocketSharp.MessageEventArgs> OnMessage)
    {
        Debug.Log($"[AbstractMasElement] initializeWebSocketConnection chiamato, handler null: {OnMessage == null}, tipo: {this.GetType().Name}");
        // Initialize new web socket connection
        string url = "ws://localhost:" + port;
        WSConnectionInfoModel wSConnectionInfoModel = new WSConnectionInfoModel(url, "AGENT", objInUse.name);
        wsChannel = new WebSocketChannel(wSConnectionInfoModel, OnMessage);
    }

    // Starts the WebSocket server on a background thread, once. Called by
    // UnityJacamoIntegrationUtil.StartWebSocketConnections at Play.
    public async Task startServer() {
    if (wsChannel == null) return;  // not initialised: skip
    if (wsChannel.IsServerRunning) return;  // already running: skip
    await Task.Run(() =>
    {
        wsChannel.StartServer();
        return Task.CompletedTask;
    });
}
    
    // Serialises any object to JSON with Newtonsoft.
    public string convertObjectIntoJson<T>(T objToConvert)
    {
        // Convert any object to JSON
        return JsonConvert.SerializeObject(objToConvert);
    }

    // Escapes backslashes and double quotes, to put a JSON string inside another JSON string.
    public string EscapeJson(string json)
    {
        // Escape double quotes and backslashes
        return json.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}