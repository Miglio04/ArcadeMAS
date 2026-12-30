package examples.arcade;

import jacaunity.env.artifacts.base.SharedAccessArtifact;
import cartago.INTERNAL_OPERATION;
import cartago.OPERATION;

import com.fasterxml.jackson.core.type.TypeReference;
import jacaunity.utils.ObjectMapperUtils;

import java.util.Map;
import java.util.concurrent.ThreadLocalRandom;

/**
 * Game table of the arcade (foosball, billiards) that several players use together: one seat per player
 * (SharedAccessArtifact), and a wait list when the seats are all taken. Its Unity body is MultiPlayerGameScript,
 * which sends the number of seats, the same as its use sockets: {"seats": N}.
 * A match starts only when all the seats are taken, lasts MIN_MATCH_MS to MAX_MATCH_MS and ends for all the
 * players together, who leave their seats to the next in the wait list. The seated agents receive
 * match_started(<artifact name>) and match_ended(<artifact name>). If the seats are not all taken within
 * WAIT_FOR_PLAYERS_MS from the last arrival, the seated agents give up: they receive
 * match_cancelled(<artifact name>) and leave their seats. The VR user sits like the agents (joinQueue from the
 * queue zone) and leaves by walking away: if a match is running it ends for everybody.
 * Observable properties: type ("multiPlayerGame"), owners (the player of every seat, "" if free) and playing.
 */
public class MultiPlayerGameArtifact extends SharedAccessArtifact {
    // Actions notified to Unity at the start and at the end of a match.
    private static final String START_MATCH_ACTION = "startMatch";
    private static final String END_MATCH_ACTION = "endMatch";
    // Signals to the seated agents.
    private static final String MATCH_STARTED_SIGNAL = "match_started";
    private static final String MATCH_ENDED_SIGNAL = "match_ended";
    private static final String MATCH_CANCELLED_SIGNAL = "match_cancelled";
    private static final String PLAYING_PROPERTY = "playing";
    // Seats when the properties sent by Unity have none.
    private static final int DEFAULT_SEATS = 2;
    // Time the seated players wait for the missing ones, from the last arrival.
    private static final long WAIT_FOR_PLAYERS_MS = 30_000;
    // Length of a match.
    private static final long MIN_MATCH_MS = 10_000;
    private static final long MAX_MATCH_MS = 20_000;

    // Whether a match is running.
    private boolean playing = false;
    // Number of the last match, and of the last wait for players: an older timer finds a different number and
    // does nothing.
    private int match = 0;
    private int waitForPlayers = 0;

    // Connects to the Unity body and defines the properties, with the seats sent by Unity: {"seats": N}.
    @OPERATION
    public void init(String artifactName, int webSocketPort, String properties) {
        super.init(artifactName, webSocketPort);
        Map<String, Object> props = ObjectMapperUtils.convertJsonStringToObject(properties, new TypeReference<>() {});
        int seats = props.get("seats") instanceof Number n ? n.intValue() : DEFAULT_SEATS;
        writeLog("Initializing Multi Player Game with " + seats + " seats");
        defineObsProperty("type", "multiPlayerGame");
        defineObsProperty(PLAYING_PROPERTY, false);
        initializeSeats(seats);
    }

    // The user does not act on the table, the match starts by itself: a seat of the user never expires.
    @Override
    protected long userTurnTimeoutMs() {
        return 0;
    }

    // Somebody sat down: with all the seats taken the match starts, otherwise the wait for the missing players
    // starts again.
    @Override
    protected void onSeatsTaken() {
        if (allSeatsTaken()) {
            startMatch();
        } else {
            waitForPlayers++;
            execInternalOp("expireWaitForPlayers", waitForPlayers);
        }
    }

    // The match starts: the seated agents receive match_started and Unity shows the match.
    private void startMatch() {
        playing = true;
        match++;
        waitForPlayers++;
        getObsProperty(PLAYING_PROPERTY).updateValue(true);
        writeLog("Match started by " + getOwners());
        signalPlayers(MATCH_STARTED_SIGNAL);
        notifyUnityAction(START_MATCH_ACTION, Map.of());
        execInternalOp("endMatchInTime", match);
    }

    // The match ends for all the players: the seated agents receive match_ended, Unity ends the match and the
    // seats go to the next in the wait list.
    private void endMatch() {
        playing = false;
        getObsProperty(PLAYING_PROPERTY).updateValue(false);
        writeLog("Match ended for " + getOwners());
        signalPlayers(MATCH_ENDED_SIGNAL);
        notifyUnityAction(END_MATCH_ACTION, Map.of());
        releaseAllSeats();
    }

    // Timer of a match: after a random length between MIN_MATCH_MS and MAX_MATCH_MS the match ends, unless it
    // has already ended.
    @INTERNAL_OPERATION
    protected void endMatchInTime(int number) {
        await_time(ThreadLocalRandom.current().nextLong(MIN_MATCH_MS, MAX_MATCH_MS + 1));
        if (number == match && playing) {
            endMatch();
        }
    }

    // Timer of the wait for players: after WAIT_FOR_PLAYERS_MS without new arrivals, if the match has not
    // started, the seated agents give up and leave their seats. The user keeps the seat and leaves by walking
    // away.
    @INTERNAL_OPERATION
    protected void expireWaitForPlayers(int number) {
        await_time(WAIT_FOR_PLAYERS_MS);
        if (number != waitForPlayers || playing) {
            return;
        }
        writeLog("Not enough players in time: the seated agents give up, seats were " + getOwners());
        for (String owner : getOwners()) {
            if (!owner.equals(USER)) {
                signalOwner(owner, MATCH_CANCELLED_SIGNAL);
                releaseSeat(owner);
            }
        }
    }

    // The user walked away from the table: a running match ends for everybody, otherwise only the seat is freed.
    @Override
    protected void onOwnerLeft(String owner) {
        if (playing) {
            writeLog(owner + " left during the match");
            endMatch();
        } else {
            releaseSeat(owner);
        }
    }

    // Sends the signal to the seated agents.
    private void signalPlayers(String signal) {
        getOwners().forEach(owner -> signalOwner(owner, signal));
    }
}
