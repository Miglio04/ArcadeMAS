package examples.arcade;

import jacaunity.env.artifacts.base.ExclusiveAccessArtifact;
import cartago.INTERNAL_OPERATION;
import cartago.OPERATION;
import org.json.JSONObject;

import java.util.Map;

/**
 * Token machine of the arcade, used by one agent or by the VR user at a time. Its Unity body is
 * TokenMachineScript.
 * Observable properties: tokens (tokens bought by the current owner), token_price, type
 * ("tokenMachine") and owner. The owner adds or removes tokens and then pays: paying sends the
 * signal tokens(N), empties the machine and passes it to the next agent in the wait list. Every
 * action is notified to Unity, which updates the screens. The VR user waits in the same queue
 * (ExclusiveAccessArtifact) and uses the buttons during the user's turn.
 */
public class TokenMachineArtifact extends ExclusiveAccessArtifact {
    private static final String TOKENS = "tokens";
    private static final String INCREMENT_TOKENS_ACTION = "incrementTokens";
    private static final String DECREMENT_TOKENS_ACTION = "decrementTokens";
    private static final String PAY_ACTION = "pay";
    private static final String CLEAR_TOKEN_MACHINE_ACTION = "clearTokenMachine";

    // Connects to the Unity body and defines the properties: no tokens, price 2, no owner.
    @Override
    @OPERATION
    public void init(String artifactName, int webSocketPort) {
        super.init(artifactName, webSocketPort);
        defineObsProperty(TOKENS, 0);
        defineObsProperty("token_price", 2);
        defineObsProperty("type", "tokenMachine");
        initializeOwner();
    }

    // Sets the tokens back to 0 and passes the machine to the next agent in the wait list.
    @INTERNAL_OPERATION
    public void clearTokenMachine() {
        writeLog("Clearing token machine");
        String owner = String.valueOf(getOwner());
        writeLog("clearTokenMachine owner before clear=" + owner + ", waitList=" + getWaitList());
        getObsProperty(TOKENS).updateValue(0);
        grantAccessToNextAgent();
        notifyUnityAction(CLEAR_TOKEN_MACHINE_ACTION, Map.of(OWNER_PROPERTY, getOwner()));
    }

    // Adds one token for the owner.
    @INTERNAL_OPERATION
    public void incrementTokens(String owner) {
        setOwner(owner);
        int tokens = ((Number) getObsProperty(TOKENS).getValue()).intValue();
        tokens++;
        getObsProperty(TOKENS).updateValue(tokens);
        writeLog("Tokens: " + tokens);
        notifyUnityAction(INCREMENT_TOKENS_ACTION, Map.of(OWNER_PROPERTY, owner, TOKENS, tokens));
    }

    // Removes one token, if there is any.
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

    // The owner pays: the focusing agents receive tokens(N) with the tokens bought, then the
    // machine is cleared.
    @INTERNAL_OPERATION
    public void pay(String owner) {
        setOwner(owner);
        int tokens = ((Number) getObsProperty(TOKENS).getValue()).intValue();
        execInternalOp("signalAgentsByTick");
        signal(TOKENS, tokens);
        writeLog("Payment successful");
        clearTokenMachine();
    }

    // The owner left the queue before paying (the user walked away or let the turn pass): the tokens
    // not paid are dropped and the machine goes to the next in the queue.
    @Override
    protected void onOwnerLeft(String owner) {
        clearTokenMachine();
    }

    // Messages of the VR user, sent by Unity as {"type": ...}: joinQueue and leaveQueue from the queue
    // zone, incrementTokens, decrementTokens and pay from the buttons, which run only during the user's
    // turn.
    @Override
    public void onMessageReceived(String message) {
        try {
            JSONObject msg = new JSONObject(message);
            writeLog(message);
            if (msg.has("type")) {
                String type = msg.getString("type");
                if (handleQueueMessage(type)) {
                    return;
                }
                switch (type) {
                    case INCREMENT_TOKENS_ACTION:
                    case DECREMENT_TOKENS_ACTION:
                    case PAY_ACTION:
                        execUserAction(type);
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
