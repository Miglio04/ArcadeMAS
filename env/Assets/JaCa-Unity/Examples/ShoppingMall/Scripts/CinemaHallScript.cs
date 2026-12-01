// ============================================================
// CinemaHallScript.cs  (Shopping Mall example)
// ============================================================
// Unity body of the cinema hall (artifact type CinemaHall, Java class
// jacaunity.examples.shoppingmall.CinemaHallArtifact).
//
// Empty for now: the scene is already set up with it (tag Artifact,
// type CinemaHall, roomNode). Its children are the CinemaScreen, the
// seat rows (seats A1..C8, approach points A1Approach..C8Approach)
// and the AnchorPoint in the side aisle.
// Still to do (spec § 5.8):
//   - field cinemaHallProperties (seat assignment order, B4 first);
//   - on showStarted / showEnded: play or stop the video on the screen
//     (ArtifactVideoScreen) and dim or restore the hall lights.
// ============================================================
public class CinemaHallScript : Artifact
{
}
