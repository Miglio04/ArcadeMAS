package jacaunity.examples.arcade;

import jacaunity.artifacts.base.ExclusiveAccessArtifact;
import cartago.INTERNAL_OPERATION;
import cartago.OPERATION;

import org.json.JSONObject;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;


public class SinglePlayerGameArtifact extends ExclusiveAccessArtifact {
    private static final String PLAY_GAME_ACTION = "playGame";
    private static final String STOP_GAME_ACTION = "stopGame";
    private static final ArrayList<String> waitList = new ArrayList<>();

    @Override
    @OPERATION
    public void init(String artifactName, int webSocketPort) {
        super.init(artifactName, webSocketPort);
        writeLog("Inizializing Single Player Game");
        defineObsProperty("type", "singlePlayerGame");
        initializeOwner();
    }

    @Override
    protected List<String> getWaitList() {
        return waitList;
    }

    @INTERNAL_OPERATION
    public void playGame(String owner) {
        setOwner(owner);
        signal("available", false);
        writeLog("Started playing " + artifactName);

        notifyUnityAction(PLAY_GAME_ACTION, Map.of(OWNER_PROPERTY, owner));
    }

    @INTERNAL_OPERATION
    public void stopGame(String owner) {
        setOwner(owner);

        writeLog("Stopped playing " + artifactName);
        execInternalOp("signalAgentsByTick");
        signal("available", true);

        grantAccessToNextAgent();
        notifyUnityAction(STOP_GAME_ACTION, Map.of(OWNER_PROPERTY, getOwner()));
    }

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
