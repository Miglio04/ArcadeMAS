package jacaunity.artifacts.base;

import cartago.INTERNAL_OPERATION;

import java.util.List;

/**
 * Base class for artifacts that can be used by one agent at a time (arcade cabinet, token machine, ...).
 * It keeps the observable property "owner" and a wait list of the agents that requested access:
 * when the owner has finished, the artifact passes to the next agent in the list, which receives
 * the signal access_granted(<artifact name>).
 */
public abstract class ExclusiveAccessArtifact extends AbstractMasElementArtifact {

    protected static final String OWNER_PROPERTY = "owner";
    protected static final String ACCESS_GRANTED_ACTION = "access_granted";

    // Wait list of the artifact. The current subclasses return a static list,
    // which is therefore shared by all the instances of the same class.
    protected abstract List<String> getWaitList();

    // Defines the "owner" property, empty while nobody uses the artifact.
    protected void initializeOwner() {
        defineObsProperty(OWNER_PROPERTY, "");
    }

    // Appends the agent to the wait list, unless it is already waiting.
    @INTERNAL_OPERATION
    public void requestAccess(String agentName) {
        List<String> waitList = getWaitList();
        String currentOwner = String.valueOf(getObsProperty(OWNER_PROPERTY).getValue());
        writeLog("requestAccess called by " + agentName + ", current owner=" + currentOwner + ", waitList=" + waitList);
        if (!waitList.contains(agentName)) {
            waitList.add(agentName);
            writeLog("Wait list after add: " + waitList);
        } else {
            writeLog("Agent already present in wait list: " + waitList);
        }
    }

    /**
     * Hands the artifact over to the first agent in the wait list and sends it the signal
     * access_granted(<normalized artifact name>). If the list is empty, the owner is cleared.
     * Subclasses call it when the current owner has finished using the artifact.
     */
    protected void grantAccessToNextAgent() {
        List<String> waitList = getWaitList();
        if (waitList.isEmpty()) {
            getObsProperty(OWNER_PROPERTY).updateValue("");
            writeLog("No agents waiting, owner cleared");
        } else {
            String nextAgent = waitList.remove(0);
            getObsProperty(OWNER_PROPERTY).updateValue(nextAgent);
            signalAgent(nextAgent, ACCESS_GRANTED_ACTION, normalizedArtifactName());
            writeLog("Granted access to " + nextAgent + ", remaining queue=" + waitList);
        }
    }

    protected Object getOwner() {
        return getObsProperty(OWNER_PROPERTY).getValue();
    }

    // Sets the owner directly, without using the wait list.
    protected void setOwner(String owner) {
        getObsProperty(OWNER_PROPERTY).updateValue(owner);
    }
}
