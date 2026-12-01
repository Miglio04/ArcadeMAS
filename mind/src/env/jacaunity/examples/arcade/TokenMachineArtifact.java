package jacaunity.examples.arcade;

import jacaunity.artifacts.base.ExclusiveAccessArtifact;
import cartago.INTERNAL_OPERATION;
import cartago.OPERATION;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;

public class TokenMachineArtifact extends ExclusiveAccessArtifact {
    private static final String TOKENS = "tokens";
    private static final String INCREMENT_TOKENS_ACTION = "incrementTokens";
    private static final String DECREMENT_TOKENS_ACTION = "decrementTokens";
    private static final String PAY_ACTION = "pay";
    private static final String CLEAR_TOKEN_MACHINE_ACTION = "clearTokenMachine";
    private static final ArrayList<String> waitList = new ArrayList<>();

    @Override
    @OPERATION
    public void init(String artifactName, int webSocketPort) {
        super.init(artifactName, webSocketPort);
        defineObsProperty(TOKENS, 0);
        defineObsProperty("token_price", 2);
        defineObsProperty("type", "tokenMachine");
        initializeOwner();
    }

    @Override
    protected List<String> getWaitList() {
        return waitList;
    }

    @INTERNAL_OPERATION
    public void clearTokenMachine() {
        writeLog("Clearing token machine");
        String owner = String.valueOf(getOwner());
        writeLog("clearTokenMachine owner before clear=" + owner + ", waitList=" + waitList);
        getObsProperty(TOKENS).updateValue(0);
        grantAccessToNextAgent();
        notifyUnityAction(CLEAR_TOKEN_MACHINE_ACTION, Map.of(OWNER_PROPERTY, getOwner()));
    }

    @INTERNAL_OPERATION
    public void incrementTokens(String owner) {
        setOwner(owner);
        int tokens = ((Number) getObsProperty(TOKENS).getValue()).intValue();
        tokens++;
        getObsProperty(TOKENS).updateValue(tokens);
        writeLog("Tokens: " + tokens);
        notifyUnityAction(INCREMENT_TOKENS_ACTION, Map.of(OWNER_PROPERTY, owner, TOKENS, tokens));
    }

    @INTERNAL_OPERATION
    public void decrementTokens(String owner) {
        setOwner(owner);
        int tokens = ((Number) getObsProperty(TOKENS).getValue()).intValue();
        if (tokens > 0) {
            tokens--;
            getObsProperty(TOKENS).updateValue(tokens);
            writeLog("Tokens: " + tokens);
            notifyUnityAction(DECREMENT_TOKENS_ACTION, Map.of(OWNER_PROPERTY, owner, TOKENS, tokens));
        }
    }

    @INTERNAL_OPERATION
    public void pay(String owner) {
        setOwner(owner);
        int tokens = ((Number) getObsProperty(TOKENS).getValue()).intValue();
        execInternalOp("signalAgentsByTick");
        signal(TOKENS, tokens);
        writeLog("Payment successful");
        clearTokenMachine();
    }

    @Override
    public void onMessageReceived(String message) {
        try {
            JSONObject msg = new JSONObject(message);
            writeLog(message);
            if (msg.has("type")) {
                String type = msg.getString("type");
                switch (type) {
                    case INCREMENT_TOKENS_ACTION:
                        execInternalOp(INCREMENT_TOKENS_ACTION, "user");
                        break;
                    case DECREMENT_TOKENS_ACTION:
                        execInternalOp(DECREMENT_TOKENS_ACTION, "user");
                        break;
                    case PAY_ACTION:
                        execInternalOp(PAY_ACTION, "user");
                        break;
                    case CLEAR_TOKEN_MACHINE_ACTION:
                        execInternalOp(CLEAR_TOKEN_MACHINE_ACTION);
                        break;
                    default:
                        break;
                }
            }
        }
        catch (Exception e) {
            writeLog("Error processing message: " + e.getMessage());
        }
    }
}
