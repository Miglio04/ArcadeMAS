using JaCa_Unity.Examples.Arcade.Scripts;
using UnityEngine;

/// <summary>
/// Unity body of an arcade cabinet (Java SinglePlayerGameArtifact). On "playGame" it shows ScreenOn
/// and plays its video; on "stopGame" it stops the video and shows ScreenOff.
/// </summary>
public class SinglePlayerGameScript : Artifact
{
    private ArtifactVideoScreen videoScreen;

    protected override void Awake()
    {
        artifactType = string.IsNullOrEmpty(ArtifactType) ? ArcadeArtifactTypes.SinglePlayerGame : ArtifactType;
        base.Awake();
    }

    // Actions of the Java artifact: playGame and stopGame. queueChanged is handled by Artifact (QueueSocket).
    protected override void HandleTriggeredEvent(ArtifactMessage message)
    {
        base.HandleTriggeredEvent(message);
        switch (message.AgentEvent)
        {
            case "playGame":
                HandlePlayGame();
                break;
            case "stopGame":
                HandleStopGame();
                break;
            case "queueChanged":
                break;
            default:
                Debug.LogWarning($"Unknown agent event: {message.AgentEvent}");
                break;
        }
    }

    // Hides ScreenOff, shows ScreenOn and plays its video.
    private void HandlePlayGame()
    {
        SetDeepChildActive("ScreenOff", false);
        var screenPlayChild = FindDeepChild(transform, "ScreenOn");

        if (screenPlayChild == null)
        {
            Debug.LogWarning($"[{gameObject.name}] ScreenOn not found");
            return;
        }

        screenPlayChild.gameObject.SetActive(true);

        videoScreen ??= new ArtifactVideoScreen(this);
        videoScreen.Play(screenPlayChild);
    }

    // Stops the video and shows ScreenOff.
    private void HandleStopGame()
    {
        videoScreen ??= new ArtifactVideoScreen(this);
        videoScreen.Stop(FindDeepChild(transform, "ScreenOn"));

        SetDeepChildActive("ScreenOff", true);
    }
}
