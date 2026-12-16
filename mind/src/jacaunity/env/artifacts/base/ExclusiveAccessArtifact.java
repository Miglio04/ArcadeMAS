package jacaunity.env.artifacts.base;

import cartago.INTERNAL_OPERATION;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * Base class for artifacts that can be used by one agent at a time (arcade cabinet, token machine, ...).
 * It keeps the observable property "owner" and a wait list of the agents that requested access; every
 * instance has its own list. Access is always decided by the artifact: the agent that obtains it, at once
 * or when the previous owner has finished, receives the signal access_granted(<artifact name>).
 * The VR user waits in the same list, as "user". Its Unity body (QueueSocket) sends joinQueue when the user
 * enters the queue zone and leaveQueue when the user leaves it; the actions of the user run only during the
 * user's turn, and an unused turn passes on after a while if somebody is waiting. Every change of the owner
 * or of the wait list is notified to Unity (queueChanged), which places the agents in the queue and shows the
 * user its place.
 */
public abstract class ExclusiveAccessArtifact extends AbstractMasElementArtifact {

    protected static final String OWNER_PROPERTY = "owner";
    protected static final String ACCESS_GRANTED_ACTION = "access_granted";
    // Name of the VR user, as owner and in the wait list (QueueSocket.User in Unity).
    protected static final String USER = "user";
    // Messages of the queue zone of Unity (QueueSocket).
    private static final String JOIN_QUEUE_MESSAGE = "joinQueue";
    private static final String LEAVE_QUEUE_MESSAGE = "leaveQueue";
    // Action that tells Unity the owner and the wait list.
    private static final String QUEUE_CHANGED_ACTION = "queueChanged";
    private static final String QUEUE_PARAM = "queue";
    // Time the user can keep a turn without using the artifact, when somebody else is waiting.
    private static final long USER_TURN_TIMEOUT_MS = 20_000;

    // Agents (and the user) waiting for this instance, in order of request.
    private final List<String> waitList = new ArrayList<>();
    // Number of the last turn given to the user, and whether the user has used it.
    private int userTurn = 0;
    private boolean userActed = false;

    // Defines the "owner" property, empty while nobody uses the artifact.
    protected void initializeOwner() {
        defineObsProperty(OWNER_PROPERTY, "");
    }

    /**
     * Requests the artifact for the agent. If it is free (or already owned by the agent), the agent becomes
     * the owner and receives access_granted immediately; otherwise it is appended to the wait list, unless
     * already present. Checking the owner and queuing happen in the same operation, so a release that occurs
     * after the agent has perceived the artifact as occupied cannot be missed.
     * The queue zone of Unity calls it for the user (joinQueue); a user who already has the turn keeps it.
     */
    @INTERNAL_OPERATION
    public void requestAccess(String agentName) {
        String currentOwner = String.valueOf(getOwner());
        writeLog("requestAccess called by " + agentName + ", current owner=" + currentOwner + ", waitList=" + waitList);
        if (agentName.equals(USER) && currentOwner.equals(USER)) {
            writeLog("The user already has the turn");
        } else if (currentOwner.isEmpty() || currentOwner.equals(agentName)) {
            grantAccessTo(agentName);
        } else if (!waitList.contains(agentName)) {
            waitList.add(agentName);
            writeLog("Wait list after add: " + waitList);
            notifyQueueChanged();
        } else {
            writeLog("Agent already present in wait list: " + waitList);
        }
    }

    /**
     * Takes the agent, or the user, out of the queue: if it owns the artifact its turn ends (onOwnerLeft),
     * otherwise it leaves the wait list. The queue zone of Unity calls it for the user (leaveQueue) when the
     * user walks away.
     */
    @INTERNAL_OPERATION
    public void leaveQueue(String name) {
        if (isOwner(name)) {
            writeLog(name + " left the queue while owning the artifact");
            onOwnerLeft(name);
        } else if (waitList.remove(name)) {
            writeLog(name + " left the queue, wait list: " + waitList);
            notifyQueueChanged();
        }
    }

    /**
     * The owner leaves before finishing: the user walked out of the queue zone, or let its turn pass. By
     * default the artifact goes to the next in the wait list; subclasses first close what the owner was doing
     * (e.g. stopGame), which then hands the artifact over.
     */
    protected void onOwnerLeft(String owner) {
        grantAccessToNextAgent();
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
            notifyQueueChanged();
        } else {
            grantAccessTo(waitList.remove(0));
        }
    }

    // Makes the agent the owner. An agent receives access_granted(<normalized artifact name>); the user, who
    // can't receive signals, sees the turn in Unity (queueChanged), and the timer of the turn starts.
    private void grantAccessTo(String agentName) {
        setOwner(agentName);
        if (agentName.equals(USER)) {
            userTurn++;
            userActed = false;
            execInternalOp("expireUserTurn", userTurn);
        } else {
            signalAgent(agentName, ACCESS_GRANTED_ACTION, normalizedArtifactName());
        }
        writeLog("Granted access to " + agentName + ", remaining queue=" + waitList);
        notifyQueueChanged();
    }

    /**
     * Timer of a turn of the user. After USER_TURN_TIMEOUT_MS, if the user has not used the artifact yet and
     * somebody is waiting, the turn passes on (onOwnerLeft); while nobody is waiting the user keeps it. If the
     * user is still in the queue zone, Unity puts the user back in the queue, at the end.
     */
    @INTERNAL_OPERATION
    protected void expireUserTurn(int turn) {
        await_time(USER_TURN_TIMEOUT_MS);
        while (turn == userTurn && isOwner(USER) && !userActed) {
            if (!waitList.isEmpty()) {
                writeLog("The user did not use the artifact in time: the turn passes on");
                onOwnerLeft(USER);
                return;
            }
            await_time(1000);
        }
    }

    /**
     * Messages of the queue zone of Unity, to be called first by onMessageReceived of the subclasses:
     * joinQueue puts the user in the queue, leaveQueue takes the user out of it. Returns false for any other
     * message.
     */
    protected boolean handleQueueMessage(String type) {
        switch (type) {
            case JOIN_QUEUE_MESSAGE:
                execInternalOp("requestAccess", USER);
                return true;
            case LEAVE_QUEUE_MESSAGE:
                execInternalOp("leaveQueue", USER);
                return true;
            default:
                return false;
        }
    }

    // Runs an action of the VR user sent by Unity (see userAction), from onMessageReceived of the subclasses.
    protected void execUserAction(String operation) {
        execInternalOp("userAction", operation);
    }

    /**
     * Action of the VR user: the operation with that name runs with the user as owner, but only during the
     * user's turn. If the artifact is free and nobody is waiting, the user takes it first (scenes without a
     * queue zone). Otherwise the action is ignored: the user has to wait in the queue.
     */
    @INTERNAL_OPERATION
    protected void userAction(String operation) {
        if (!isOwner(USER)) {
            if (!String.valueOf(getOwner()).isEmpty() || !waitList.isEmpty()) {
                writeLog("Action " + operation + " of the user ignored, it is not the user's turn: owner="
                        + getOwner() + ", waitList=" + waitList);
                return;
            }
            grantAccessTo(USER);
        }
        userActed = true;
        execInternalOp(operation, USER);
    }

    // Tells Unity the owner and the wait list (queueChanged): the queue socket places the agents and shows the
    // user its place.
    private void notifyQueueChanged() {
        Map<String, Object> params = new HashMap<>();
        params.put(OWNER_PROPERTY, String.valueOf(getOwner()));
        params.put(QUEUE_PARAM, List.copyOf(waitList));
        notifyUnityAction(QUEUE_CHANGED_ACTION, params);
    }

    // Read-only view of the wait list, for logging in the subclasses.
    protected List<String> getWaitList() {
        return List.copyOf(waitList);
    }

    // Current owner, "" if the artifact is free.
    protected Object getOwner() {
        return getObsProperty(OWNER_PROPERTY).getValue();
    }

    // Whether name owns the artifact now.
    protected boolean isOwner(String name) {
        return String.valueOf(getOwner()).equals(name);
    }

    // Sets the owner directly, without using the wait list.
    protected void setOwner(String owner) {
        getObsProperty(OWNER_PROPERTY).updateValue(owner);
    }
}
