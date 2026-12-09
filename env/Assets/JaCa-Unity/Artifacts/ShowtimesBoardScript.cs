using JaCa_Unity.Examples.ShoppingMall.Scripts;

/// <summary>
/// Unity body of the showtimes board (type ShowtimesBoard, Java ShowtimesBoardArtifact).
/// Empty for now: programme, clock display and the 2 m reading area are described in the
/// Shopping Mall scenario spec, section 5.7.
/// </summary>
public class ShowtimesBoardScript : Artifact
{
    protected override void Awake()
    {
        artifactType = string.IsNullOrEmpty(ArtifactType) ? ShoppingMallArtifactTypes.ShowtimesBoard : ArtifactType;
        base.Awake();
    }
}
