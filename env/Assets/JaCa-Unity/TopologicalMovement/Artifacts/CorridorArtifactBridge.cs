using UnityEngine;

/// <summary>
/// Links a corridor (CorridorData) to the Java CorridorArtifact. At start-up it sends the positions of
/// its two poles ("init_poles"); the name of the artifact is the id of the corridor.
/// </summary>
public class CorridorArtifactBridge : AbstractMasElement
{
    public string artifactName => corridorData != null ? corridorData.corridorId : gameObject.name;
    private CorridorData corridorData;

    // At Play, takes the port from PortAssigner and starts the server.
    void Awake()
    {
        if (!Application.IsPlaying(gameObject)) return;
        
         objInUse = gameObject;

        corridorData = GetComponent<CorridorData>();

        port = PortAssigner.GetPort(artifactName);
        initializeWebSocketConnection(OnMessageFromJacamo);
        _ = startServer();
    }

    void Start()
    {
        SendPolesToJacamo();
    }

    // Sends "init_poles" with the x and z coordinates of the two poles.
    private void SendPolesToJacamo()
    {
        if (corridorData == null) return;

        var payload = new {
            p1_x = corridorData.Pole1Position.x,
            p1_z = corridorData.Pole1Position.z,
            p2_x = corridorData.Pole2Position.x,
            p2_z = corridorData.Pole2Position.z
        };

        wsChannel?.sendMessage(
            UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString(
                "init_poles", null, null, artifactName, payload
            )
        );
        
        Debug.Log($"[CorridorBridge] Inviate posizioni poli per {artifactName}");
    }

    // The corridor is static: messages from JaCaMo are ignored.
    private void OnMessageFromJacamo(object sender, WebSocketSharp.MessageEventArgs e)
    {
    }
}
