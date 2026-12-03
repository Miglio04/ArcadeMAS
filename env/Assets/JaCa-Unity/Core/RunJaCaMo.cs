using UnityEngine;

/// <summary>
/// Starts the multi-agent system at Play (it goes on the RunGame object). It writes the .jcm file with the
/// agents (tag JacamoAgent) and the artifacts (tag Artifact) of the scene and starts their WebSocket servers.
/// RunJaCaMoApp returns at once for now, so JaCaMo is started by hand (gradlew run). chatBDI adds the ChatBDI
/// user agent to the .jcm file (see ChatBDIConfigurator).
/// </summary>
public class RunJacamo : MonoBehaviour
{
    private GameObject[] avatars;
    private GameObject[] environmentArtifacts;
    public bool chatBDI;

    // Writes the .jcm file, opens the WebSocket servers and then calls RunJaCaMoApp, in this order.
    async void Start()
    {
        avatars = GameObject.FindGameObjectsWithTag("JacamoAgent");
        environmentArtifacts = GameObject.FindGameObjectsWithTag("Artifact");
        // Define agents into the multi agent system
        UnityJacamoIntegrationUtil.ConfigureJcmFile(avatars, environmentArtifacts, chatBDI);

        print(".jcm file configuration done successfully.");

        // Start to connect each avatar
        await UnityJacamoIntegrationUtil.StartWebSocketConnections(avatars, environmentArtifacts);

        print("ALL AVATARS AND ENVIRONMENT OBJECTS HAVE BEEN CONNECTED TO JACAMO!!!");
        
        // Run jacamo application in async
        await UnityJacamoIntegrationUtil.RunJaCaMoApp();

        print("JaCaMo application started successfully.");
    }
}