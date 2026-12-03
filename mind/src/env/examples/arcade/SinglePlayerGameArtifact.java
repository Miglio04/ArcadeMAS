package examples.arcade;

import jacaunity.env.artifacts.base.ExclusiveAccessArtifact;
import cartago.INTERNAL_OPERATION;
import cartago.OPERATION;

import org.json.JSONObject;

import java.util.Map;


/**
 * Arcade cabinet (Pacman, Tetris, Breakout) that one agent or the VR user plays at a time. Its
 * Unity body is SinglePlayerGameScript.
 * Observable properties: type ("singlePlayerGame") and owner. An agent first gets the cabinet with
 * requestAccess, then plays with playGame and stopGame; every action is notified to Unity, which
 * turns the screen on or off.
 */
public class SinglePlayerGameArtifact extends ExclusiveAccessArtifact {
    private static final String PLAY_GAME_ACTION = "playGame";
    private static final String STOP_GAME_ACTION = "stopGame";

    // Connects to the Unity body and defines the properties; nobody owns the cabinet at the start.
    @Override
    @OPERATION
    public void init(String artifactName, int webSocketPort) {
        super.init(artifactName, webSocketPort);
        writeLog("Inizializing Single Player Game");
        defineObsProperty("type", "singlePlayerGame");
        initializeOwner();
    }

    // The owner starts playing: the focusing agents receive available(false) and Unity turns the
    // screen on.
    @INTERNAL_OPERATION
    public void playGame(String owner) {
        setOwner(owner);
        signal("available", false);
        writeLog("Started playing " + artifactName);

        notifyUnityAction(PLAY_GAME_ACTION, Map.of(OWNER_PROPERTY, owner));
    }

    // The owner stops playing: the agents receive available(true), the cabinet goes to the next
    // agent in the wait list and Unity turns the screen off.
    @INTERNAL_OPERATION
    public void stopGame(String owner) {
        setOwner(owner);

        writeLog("Stopped playing " + artifactName);
        execInternalOp("signalAgentsByTick");
        signal("available", true);

        grantAccessToNextAgent();
        notifyUnityAction(STOP_GAME_ACTION, Map.of(OWNER_PROPERTY, getOwner()));
    }

    // Actions of the VR user, sent by Unity as {"type": "playGame" | "stopGame"}: they run with
    // owner "user".
    @Override
    public void onMessageReceived(String message) {
        try{
            lock.lock();
            JSONObject msg = new JSONObject(message);
            if (msg.has("type")) {
                String type = msg.getString("type");
                if (type.equals(PLAY_GAME_ACTION)) {
                    execInternalOp(PLAY_GAME_ACTION, "user");
                }
                else if (type.equals(STOP_GAME_ACTION)) {
                    execInternalOp(STOP_GAME_ACTION, "user");
                }
            }
        }
        catch (Exception e) {
            writeLog("Error processing message: " + e.getMessage());
        }finally {
            lock.unlock();
        }
    }
}
