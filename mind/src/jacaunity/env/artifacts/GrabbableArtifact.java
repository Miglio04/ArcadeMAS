package jacaunity.env.artifacts;

import jacaunity.env.artifacts.base.AbstractMasElementArtifact;
import jacaunity.model.Point3D;
import jacaunity.model.WsMessage;
import jacaunity.utils.ObjectMapperUtils;
import cartago.*;
import com.fasterxml.jackson.core.type.TypeReference;
import org.json.JSONObject;
import org.json.JSONArray;
import java.util.List;

/**
 * Object that agents and the VR user can grab and release (products, tools, ...).
 * Unity uses it for the artifacts with "Is Grabbable" checked that have no Java class of their own.
 * Observable properties: isAvailable, currentOwner ("null" when nobody holds it) and
 * canBeGrabbedByHumanUser. The grabs performed by the VR user are reported by Unity.
 */
public class GrabbableArtifact extends AbstractMasElementArtifact {

    // Defines the properties (free, no owner) and asks Unity whether the object can be grabbed.
    @OPERATION
    public void init(String artifactName, int webSocketPort) {
        super.init(artifactName, webSocketPort);
        initializeProperty("isAvailable", true);
        initializeProperty("currentOwner", "null");
        initializeProperty("canBeGrabbedByHumanUser", true);

        requestGrabbableStatus();
    }

    /**
     * Grabs the object for the calling agent. If the object is available, the agent becomes its owner
     * and receives the signal grabbed(<name>); otherwise the operation fails with "artifact_not_available".
     */
    @OPERATION
    void attemptGrab() {
        String agentName = getCurrentOpAgentId().getAgentName();
        writeLog("Agent is grabbing " + this.artifactName);
        if (isAvailable()) {
            updateObsProperty("isAvailable", false);
            updateObsProperty("currentOwner", agentName);
            signal(getCurrentOpAgentId(), "grabbed", this.artifactName);

            writeLog(String.format("Agent %s grabbed the artifact", agentName));
        } else {
            System.out.println("Grab failed - artifact not available");
            failed("grabbed", "artifact_not_available");
        }
    }

    /**
     * Releases the object on the snap point snapName. Only the owner can release it: the agent
     * receives released(<name>, snapName), while any other agent makes the operation fail with "not_owner".
     */
    @OPERATION
    void attemptRelease(String snapName) {
        String agentName = getCurrentOpAgentId().getAgentName();
        if (agentName.equals(getOwner())) {
            updateObsProperty("isAvailable", true);
            updateObsProperty("currentOwner", "null");
            signal(getCurrentOpAgentId(), "released", this.artifactName, snapName);

            writeLog(String.format("Agent %s released the artifact", agentName));
        } else {
            writeLog(String.format("Agent %s attempted to release the artifact but is not the owner", agentName));
            failed("release", "not_owner");
        }
    }

    // The object was grabbed in Unity by the VR user or by another source outside JaCaMo.
    @INTERNAL_OPERATION
    void handleExternalGrab(String sender) {
        updateObsProperty("isAvailable", false);
        updateObsProperty("currentOwner", sender);
        signal("grabbed", this.artifactName);
        writeLog("Artifact grabbed by VR User/External source");
    }

    // The object was released in Unity by the VR user: it is considered to be on the "ground".
    @INTERNAL_OPERATION
    void handleExternalRelease() {
        updateObsProperty("isAvailable", true);
        updateObsProperty("currentOwner", "null");
        signal("released", this.artifactName, "ground");
        writeLog("Artifact released by VR User/External source");
    }

    // Sets isAvailable from the status reported by Unity.
    @INTERNAL_OPERATION
    void updateAvailability(boolean status) {
        updateObsProperty("isAvailable", status);
    }

    // Name of the agent holding the object, "null" if nobody holds it.
    @OPERATION
    String getOwner() {
        ObsProperty prop = getObsProperty("currentOwner");
        return prop.getValue().toString();
    }

    // Whether nobody holds the object.
    @OPERATION
    boolean isAvailable() {
        ObsProperty prop = getObsProperty("isAvailable");
        return prop.booleanValue();
    }

    // Whether the VR user is allowed to grab the object.
    @OPERATION
    boolean isGrabbableByHumanUser() {
        ObsProperty prop = getObsProperty("canBeGrabbedByHumanUser");
        return prop.booleanValue();
    }

    /**
     * Handles the messages from Unity according to their "type": "grabbable_status" (answer to
     * requestGrabbableStatus), "grabbed" and "released" (actions of the VR user).
     * After every message the focusing agents receive a tick.
     */
    @Override
    public void onMessageReceived(String message) {
        try {
            lock.lock();
            writeLog("[GrabbableArtifact] Message received from Unity: " + message);

            JSONObject messageJson = new JSONObject(message);

            if (messageJson.has("type")) {
                String type = messageJson.getString("type");

                switch (type) {
                    case "grabbable_status" -> {
                        boolean status = messageJson.getBoolean("data");
                        execInternalOp("updateAvailability", status);
                    }
                    case "grabbed" -> {
                        String sender = messageJson.has("sender") ? messageJson.getString("sender") : "user";
                        execInternalOp("handleExternalGrab", sender);
                    }
                    case "released" -> {
                        execInternalOp("handleExternalRelease");
                    }
                }
            }

            execInternalOp("signalAgentsByTick");
        } catch (Exception e) {
            logger.info("Exception " + e);
        } finally {
            lock.unlock();
        }
    }

    // Asks Unity whether the object can be grabbed; the answer arrives as "grabbable_status".
    private void requestGrabbableStatus() {
        WsMessage wsMessage = new WsMessage();
        wsMessage.setMessageType("grabbableStatus");
        wsMessage.setMessagePayload("is_grabbable");
        wsMessage.setAgentName(this.artifactName);

        send(ObjectMapperUtils.convertIntoJsonString(wsMessage));
    }
}
