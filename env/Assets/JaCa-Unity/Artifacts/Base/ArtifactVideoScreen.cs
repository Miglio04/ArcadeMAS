using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Plays and stops the VideoPlayer on a screen of an artifact (arcade cabinet, cinema screen, ...).
/// It is not a component: an Artifact subclass creates it with new ArtifactVideoScreen(this) and calls
/// Play and Stop with the transform of the screen.
/// </summary>
public class ArtifactVideoScreen
{
    private readonly Component owner;

    public ArtifactVideoScreen(Component owner)
    {
        this.owner = owner;
    }

    // Prepares the VideoPlayer if needed, then plays it.
    // Logs a warning and returns if the player or its clip/URL are missing.
    public void Play(Transform screen)
    {
        var player = ResolveVideoPlayer(screen);
        if (player == null)
        {
            Debug.LogWarning($"[{owner.gameObject.name}] VideoPlayer not found");
            return;
        }

        ConfigureMaterialOverride(player, screen);

        if (player.clip == null && string.IsNullOrEmpty(player.url))
        {
            Debug.LogWarning($"[{owner.gameObject.name}] VideoPlayer has no clip or URL assigned");
            return;
        }

        player.errorReceived -= OnVideoError;
        player.errorReceived += OnVideoError;

        if (!player.isPrepared)
        {
            player.prepareCompleted -= OnVideoPrepared;
            player.prepareCompleted += OnVideoPrepared;
            player.Prepare();
            return;
        }

        StartPlayback(player);
    }

    // Stops the VideoPlayer of the screen, if there is one.
    public void Stop(Transform screen)
    {
        if (screen == null)
        {
            return;
        }

        var player = ResolveVideoPlayer(screen);
        if (player != null)
        {
            player.Stop();
        }
    }

    // When the player renders on a material, uses the renderer of the screen and the texture slot
    // of its shader ("_BaseMap" in URP, "_MainTex" in the built-in pipeline).
    private static void ConfigureMaterialOverride(VideoPlayer player, Transform screen)
    {
        if (player.renderMode != VideoRenderMode.MaterialOverride || player.targetMaterialRenderer != null)
        {
            return;
        }

        var renderer = screen.GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        player.targetMaterialRenderer = renderer;

        if (!string.IsNullOrEmpty(player.targetMaterialProperty))
        {
            return;
        }

        player.targetMaterialProperty = renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_BaseMap")
            ? "_BaseMap"
            : "_MainTex";
    }

    private void OnVideoPrepared(VideoPlayer source)
    {
        source.prepareCompleted -= OnVideoPrepared;
        StartPlayback(source);
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogError($"[{owner.gameObject.name}] VideoPlayer error: {message}");
    }

    private static void StartPlayback(VideoPlayer player)
    {
        player.Play();
    }

    // Looks for the VideoPlayer under the screen first, then anywhere under the artifact.
    private VideoPlayer ResolveVideoPlayer(Transform screen)
    {
        if (screen == null)
        {
            return owner.GetComponentInChildren<VideoPlayer>(true);
        }

        return screen.GetComponentInChildren<VideoPlayer>(true)
            ?? owner.GetComponentInChildren<VideoPlayer>(true);
    }
}
