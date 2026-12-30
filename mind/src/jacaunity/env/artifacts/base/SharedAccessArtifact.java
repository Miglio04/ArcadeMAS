package jacaunity.env.artifacts.base;

import cartago.INTERNAL_OPERATION;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * Base class for artifacts that a limited number of agents can use at the same time: N seats (one for an
 * artifact used by one agent at a time) and a wait list of the agents that requested access when all the
 * seats were taken; every instance has its own seats and list.
 * Access is always decided by the artifact: who asks for a seat enters the wait list, and the free seats go to
 * the first in the list (assignSeats), at once or when a seat is freed. The agent that obtains a seat receives
 * the signal access_granted(<artifact name>). Seats keep their owner until it leaves, so the others don't move
 * when somebody stands up.
 * The VR user waits in the same list, as "user". Its Unity body (QueueSocket) sends joinQueue when the user
 * enters the queue zone and leaveQueue when the user leaves it; the actions of the user (userActions) run only
 * while the user has a seat, and an unused seat passes on after a while if somebody is waiting. Every change of
 * the seats or of the wait list is notified to Unity (queueChanged), which places the agents on their seats and
 * in the queue and shows the user its place.
 * Observable property: owners, the owner of every seat ("" if the seat is free), e.g. ["player1", "", "user"].
 */
public abstract class SharedAccessArtifact extends AbstractMasElementArtifact {

    // Name of the VR user, as owner and in the wait list (QueueSocket.User in Unity).
    protected static final String USER = "user";
    // Owner of a free seat.
    private static final String FREE = "";
    private static final String ACCESS_GRANTED_SIGNAL = "access_granted";
    // Messages of the queue zone of Unity (QueueSocket).
    private static final String JOIN_QUEUE_MESSAGE = "joinQueue";
    private static final String LEAVE_QUEUE_MESSAGE = "leaveQueue";
    // Action that tells Unity the seats and the wait list, with its parameters. OWNERS is also the name of the
    // observable property.
    private static final String QUEUE_CHANGED_ACTION = "queueChanged";
    private static final String OWNERS = "owners";
    private static final String QUEUE = "queue";
    // Time the user can keep a seat without using the artifact, when somebody else is waiting.
    private static final long USER_TURN_TIMEOUT_MS = 20_000;

    // Owner of every seat, FREE if nobody sits there.
    private String[] seats = new String[0];
    // Agents (and the user) waiting for a seat of this instance, in order of request.
    private final List<String> waitList = new ArrayList<>();
    // Number of the last turn of the user that can expire: a timer that finds a different number does nothing.
    private int userTurn = 0;

    // Creates count free seats and defines the property "owners" that shows them. The cast keeps the array as
    // one value.
    protected void initializeSeats(int count) {
        seats = new String[count];
        Arrays.fill(seats, FREE);
        defineObsProperty(OWNERS, (Object) seats.clone());
    }

    /* ---- Queue ---- */

    /**
     * Requests a seat for the agent, which enters the wait list and takes a seat at once if there is a free one.
     * Queuing and assigning the seats happen in the same operation, so a seat freed after the agent has perceived
     * the artifact as occupied cannot be missed. An agent that already has a seat receives access_granted again.
     * The queue zone of Unity calls it for the user (joinQueue); a user who already has a seat keeps it.
     */
    @INTERNAL_OPERATION
    public void requestAccess(String name) {
        if (isOwner(name)) {
            signalOwner(name, ACCESS_GRANTED_SIGNAL);
            return;
        }
        if (!waitList.contains(name)) {
            waitList.add(name);
        }
        assignSeats();
    }

    /**
     * Takes the agent, or the user, out of the queue: if it has a seat its turn ends (onOwnerLeft), otherwise
     * it leaves the wait list. The queue zone of Unity calls it for the user (leaveQueue) when the user walks
     * away.
     */
    @INTERNAL_OPERATION
    public void leaveQueue(String name) {
        if (isOwner(name)) {
            writeLog(name + " left the queue while owning a seat");
            onOwnerLeft(name);
        } else if (waitList.remove(name)) {
            publishState();
        }
    }

    /**
     * Frees the seat of owner, which goes to the first in the wait list. Subclasses call it when the owner has
     * finished using the artifact.
     */
    protected void releaseSeat(String owner) {
        if (isOwner(owner)) {
            seats[seatOf(owner)] = FREE;
        }
        assignSeats();
    }

    // Frees all the seats at once (e.g. at the end of a match) and gives them to the first in the wait list.
    protected void releaseAllSeats() {
        Arrays.fill(seats, FREE);
        assignSeats();
    }

    // Gives the free seats to the first in the wait list and publishes the new state. It is the only place where
    // a seat is assigned, so a seat is never free while somebody is waiting. The agents that sat down receive
    // access_granted(<normalized artifact name>); the user sees the seat in Unity and the timer of the turn starts.
    private void assignSeats() {
        List<String> seated = new ArrayList<>();
        while (!waitList.isEmpty() && !allSeatsTaken()) {
            String name = waitList.remove(0);
            seats[seatOf(FREE)] = name;
            seated.add(name);
        }
        publishState();
        seated.forEach(name -> signalOwner(name, ACCESS_GRANTED_SIGNAL));
        if (seated.contains(USER) && userTurnTimeoutMs() > 0) {
            execInternalOp("expireUserTurn", ++userTurn);
        }
        if (!seated.isEmpty()) {
            onSeatsTaken();
        }
    }

    // Updates the property "owners" and tells Unity the owner of every seat and the wait list (queueChanged): the
    // queue socket places the agents and shows the user its place.
    private void publishState() {
        String[] owners = seats.clone();
        writeLog("Seats: " + Arrays.toString(owners) + ", wait list: " + waitList);
        getObsProperty(OWNERS).updateValue(owners);
        notifyUnityAction(QUEUE_CHANGED_ACTION, Map.of(OWNERS, owners, QUEUE, waitList));
    }

    // Sends signal(<normalized artifact name>) to the owner of a seat; the user can't receive signals.
    protected void signalOwner(String owner, String signal) {
        if (!owner.equals(USER)) {
            signalAgent(owner, signal, normalizedArtifactName());
        }
    }

    /* ---- Hooks of the subclasses ---- */

    /**
     * The owner of a seat leaves before finishing: the user walked out of the queue zone, or let its turn pass.
     * By default its seat goes to the next in the wait list; subclasses first close what the owner was doing
     * (e.g. stopGame), which then frees the seat.
     */
    protected void onOwnerLeft(String owner) {
        releaseSeat(owner);
    }

    // Somebody has just taken one or more seats. Subclasses react to it (e.g. a match starts when the seats are
    // all taken).
    protected void onSeatsTaken() {}

    // Time the user can keep a seat without using the artifact while somebody waits; 0 means no limit (e.g. the
    // artifact does not need actions of the user).
    protected long userTurnTimeoutMs() {
        return USER_TURN_TIMEOUT_MS;
    }

    // Operations that the user can run from Unity, e.g. with the buttons of the artifact. Each one takes the name
    // of the owner. The Unity body needs a queue zone (QueueSocket), the only way for the user to get a seat.
    protected Set<String> userActions() {
        return Set.of();
    }

    /* ---- VR user ---- */

    // Messages of the VR user, sent by Unity as {"type": ...}: joinQueue and leaveQueue from the queue zone, and
    // the actions of the user (userActions). Any other message is ignored.
    @Override
    public void onMessageReceived(String message) {
        try {
            String type = new JSONObject(message).optString("type");
            if (type.equals(JOIN_QUEUE_MESSAGE)) {
                execInternalOp("requestAccess", USER);
            } else if (type.equals(LEAVE_QUEUE_MESSAGE)) {
                execInternalOp("leaveQueue", USER);
            } else if (userActions().contains(type)) {
                execInternalOp("userAction", type);
            }
        } catch (Exception e) {
            writeLog("Error processing message: " + e.getMessage());
        }
    }

    // Action of the VR user: the operation with that name runs with the user as owner, but only while the user has
    // a seat; otherwise the user has to wait in the queue. From now on the turn of the user does not expire.
    @INTERNAL_OPERATION
    protected void userAction(String operation) {
        if (!isOwner(USER)) {
            writeLog("Action " + operation + " of the user ignored: the user has no seat");
            return;
        }
        userTurn++;
        execInternalOp(operation, USER);
    }

    /**
     * Timer of a turn of the user. After userTurnTimeoutMs, if the user has not used the artifact yet and
     * somebody is waiting, the turn passes on (onOwnerLeft); while nobody is waiting the user keeps the seat. If
     * the user is still in the queue zone, Unity puts the user back in the queue, at the end.
     */
    @INTERNAL_OPERATION
    protected void expireUserTurn(int turn) {
        await_time(userTurnTimeoutMs());
        while (turn == userTurn && isOwner(USER)) {
            if (!waitList.isEmpty()) {
                writeLog("The user did not use the artifact in time: the turn passes on");
                onOwnerLeft(USER);
                return;
            }
            await_time(1000);
        }
    }

    /* ---- Seats ---- */

    // Owners of the taken seats, in the order of the seats.
    protected List<String> getOwners() {
        return Arrays.stream(seats).filter(owner -> !owner.equals(FREE)).toList();
    }

    // Whether all the seats are taken.
    protected boolean allSeatsTaken() {
        return seatOf(FREE) < 0;
    }

    // Whether name owns a seat now.
    private boolean isOwner(String name) {
        return seatOf(name) >= 0;
    }

    // Seat of name, -1 if name has none; seatOf(FREE) is the first free seat.
    private int seatOf(String name) {
        return Arrays.asList(seats).indexOf(name);
    }
}
