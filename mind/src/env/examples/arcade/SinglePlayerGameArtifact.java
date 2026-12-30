package examples.arcade;

import jacaunity.env.artifacts.base.SharedAccessArtifact;
import cartago.INTERNAL_OPERATION;
import cartago.OPERATION;

import java.util.Map;
import java.util.Set;

/**
 * Arcade cabinet (Pacman, Tetris, Breakout) that one agent or the VR user plays at a time. Its
 * Unity body is SinglePlayerGameScript.
 * The cabinet has one seat (SharedAccessArtifact): observable properties type ("singlePlayerGame") and
 * owners (["player1"], [""] while free). An agent first gets the cabinet with requestAccess, then plays
 * with playGame and stopGame; every action is notified to Unity, which turns the screen on or off. The
 * VR user waits in the same queue and plays with the On and Off buttons during the user's turn.
 */
public class SinglePlayerGameArtifact extends SharedAccessArtifact {
    private static final String PLAY_GAME_ACTION = "playGame";
    private static final String STOP_GAME_ACTION = "stopGame";

    // Whether the owner is playing (between playGame and stopGame).
    private boolean playing = false;

    // Connects to the Unity body and defines the properties; nobody owns the cabinet at the start.
    @Override
    @OPERATION
    public void init(String artifactName, int webSocketPort) {
        super.init(artifactName, webSocketPort);
        writeLog("Inizializing Single Player Game");
        defineObsProperty("type", "singlePlayerGame");
        initializeSeats(1);
    }

    // The owner starts playing: the focusing agents receive available(false) and Unity turns the
    // screen on.
    @INTERNAL_OPERATION
    public void playGame(String owner) {
        playing = true;
        signal("available", false);
        writeLog("Started playing " + artifactName);

        notifyUnityAction(PLAY_GAME_ACTION, Map.of());
    }

    // The owner stops playing: the agents receive available(true), the cabinet goes to the next
    // agent in the wait list and Unity turns the screen off.
    @INTERNAL_OPERATION
    public void stopGame(String owner) {
        playing = false;

        writeLog("Stopped playing " + artifactName);
        execInternalOp("signalAgentsByTick");
        signal("available", true);

        releaseSeat(owner);
        notifyUnityAction(STOP_GAME_ACTION, Map.of());
    }

    // The owner left the queue before finishing (the user walked away or let the turn pass): the game stops
    // if it was running, then the cabinet goes to the next in the queue.
    @Override
    protected void onOwnerLeft(String owner) {
        if (playing) {
            stopGame(owner);
        } else {
            super.onOwnerLeft(owner);
        }
    }

    // The On and Off buttons of the VR user.
    @Override
    protected Set<String> userActions() {
        return Set.of(PLAY_GAME_ACTION, STOP_GAME_ACTION);
    }
}
