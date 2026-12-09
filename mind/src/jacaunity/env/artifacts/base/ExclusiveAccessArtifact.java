package jacaunity.env.artifacts.base;

import cartago.INTERNAL_OPERATION;

import java.util.ArrayList;
import java.util.List;

/**
 * Base class for artifacts that can be used by one agent at a time (arcade cabinet, token machine, ...).
 * It keeps the observable property "owner" and a wait list of the agents that requested access; every
 * instance has its own list. Access is always decided by the artifact: the agent that obtains it, at once
 * or when the previous owner has finished, receives the signal access_granted(<artifact name>).
 */
public abstract class ExclusiveAccessArtifact extends AbstractMasElementArtifact {

    protected static final String OWNER_PROPERTY = "owner";
    protected static final String ACCESS_GRANTED_ACTION = "access_granted";

    // Agents waiting for this instance, in order of request.
    private final List<String> waitList = new ArrayList<>();

    // Defines the "owner" property, empty while nobody uses the artifact.
    protected void initializeOwner() {
        defineObsProperty(OWNER_PROPERTY, "");
    }

    /**
     * Requests the artifact for the agent. If it is free (or already owned by the agent), the agent becomes
     * the owner and receives access_granted immediately; otherwise it is appended to the wait list, unless
     * already present. Checking the owner and queuing happen in the same operation, so a release that occurs
     * after the agent has perceived the artifact as occupied cannot be missed.
     */
    @INTERNAL_OPERATION
    public void requestAccess(String agentName) {
        String currentOwner = String.valueOf(getOwner());
        writeLog("requestAccess called by " + agentName + ", current owner=" + currentOwner + ", waitList=" + waitList);
        if (currentOwner.isEmpty() || currentOwner.equals(agentName)) {
            grantAccessTo(agentName);
        } else if (!waitList.contains(agentName)) {
            waitList.add(agentName);
            writeLog("Wait list after add: " + waitList);
        } else {
            writeLog("Agent already present in wait list: " + waitList);
        }
    }

    /**
     * Hands the artifact over to the first agent in the wait list, which receives the signal
     * access_granted(<normalized artifact name>). If the list is empty, the owner is cleared.
     * Subclasses call it when the current owner has finished using the artifact.
     */
    protected void grantAccessToNextAgent() {
        if (waitList.isEmpty()) {
            setOwner("");
            writeLog("No agents waiting, owner cleared");
        } else {
            grantAccessTo(waitList.remove(0));
        }
    }

    // Makes the agent the owner and sends it access_granted(<normalized artifact name>).
    private void grantAccessTo(String agentName) {
        setOwner(agentName);
        signalAgent(agentName, ACCESS_GRANTED_ACTION, normalizedArtifactName());
        writeLog("Granted access to " + agentName + ", remaining queue=" + waitList);
    }

    // Read-only view of the wait list, for logging in the subclasses.
    protected List<String> getWaitList() {
        return List.copyOf(waitList);
    }

    // Current owner, "" if the artifact is free.
    protected Object getOwner() {
        return getObsProperty(OWNER_PROPERTY).getValue();
    }

    // Sets the owner directly, without using the wait list.
    protected void setOwner(String owner) {
        getObsProperty(OWNER_PROPERTY).updateValue(owner);
    }
}
