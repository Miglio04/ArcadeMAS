using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// Links a door or an open passage (DoorVarcoScript) to its JaCaMo artifact (DoorArtifact or VarcoArtifact).
/// It reports every change of isOpen and isLocked with "update_status" and runs the "open_door" and
/// "close_door" commands. The name of the artifact is the name of the GameObject.
/// </summary>
public class DoorVarcoArtifactBridge : AbstractMasElement
{
    [Header("Configurazione JaCaMo")]
    public string artifactName => gameObject.name;

    [Header("Riferimento fisico")]
    public DoorVarcoScript doorScript;

    private bool lastIsOpen   = false;
    private bool lastIsLocked = false;

    // At Play, takes the port from PortAssigner, finds DoorVarcoScript if not set and starts the server.
    void Awake()
    {
        if (!Application.IsPlaying(gameObject)) return;
         objInUse = gameObject;
         port = PortAssigner.GetPort(gameObject.name);

        if (doorScript == null)
            doorScript = GetComponent<DoorVarcoScript>();

         port = PortAssigner.GetPort(gameObject.name);
        initializeWebSocketConnection(OnMessageFromJacamo);
        _ = startServer();

        lastIsOpen   = doorScript != null && doorScript.isOpen;
        lastIsLocked = doorScript != null && doorScript.isLocked;
    }

    // Compares the state of the door every frame and notifies JaCaMo when it changes.
    void Update()
    {
        if (doorScript == null) return;

        bool currentOpen   = doorScript.isOpen;
        bool currentLocked = doorScript.isLocked;

        if (currentOpen != lastIsOpen || currentLocked != lastIsLocked)
        {
            lastIsOpen   = currentOpen;
            lastIsLocked = currentLocked;
            NotifyJacamo();
        }
    }

    // Sends "update_status" with isOpen and isLocked.
    private void NotifyJacamo()
    {
        var payload = new {
            operation = "update_status",
            param = new {
                isOpen   = lastIsOpen,
                isLocked = lastIsLocked
            }
        };

        wsChannel?.sendMessage(
            UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString(
                "update_status", null, null,
                artifactName,
                payload
            )
        );

        Debug.Log($"[DoorBridge] {artifactName}: isOpen={lastIsOpen} isLocked={lastIsLocked}");
    }

    // Runs the commands of JaCaMo on the main thread: "open_door" and "close_door".
    private void OnMessageFromJacamo(object sender,
                                      WebSocketSharp.MessageEventArgs e)
    {
        try
        {
            var msg = JsonConvert.DeserializeObject<ArtifactMessage>(e.Data);
            if (msg == null) return;

            switch (msg.MessagePayload)
            {
                case "open_door":
                    UnityMainThreadDispatcher.Instance().Enqueue(() =>
                    {
                        doorScript?.TryOpen();
                        Debug.Log($"[DoorBridge] {artifactName}: open_door ricevuto");
                    });
                    break;

                case "close_door":
                    UnityMainThreadDispatcher.Instance().Enqueue(() =>
                    {
                        doorScript?.Close();
                        Debug.Log($"[DoorBridge] {artifactName}: close_door ricevuto");
                    });
                    break;
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[DoorBridge] {artifactName} OnMessage error: " + ex);
        }
    }
}
