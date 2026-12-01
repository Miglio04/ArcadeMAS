package jacaunity.artifacts.base;

import artifact.lib.maselements.AbstractMasElement;
import artifact.lib.model.WsMessage;
import artifact.lib.utils.ObjectMapperUtils;
import cartago.INTERNAL_OPERATION;
import cartago.ObsProperty;
import com.fasterxml.jackson.core.type.TypeReference;

import java.util.Map;

/**
 * Base class of every JaCaMo artifact that has a body in Unity.
 * It opens the WebSocket connection with the Unity body and provides the helpers shared by
 * all artifacts: observable properties, signals to the agents and action notifications to Unity.
 * Subclasses override onMessageReceived to handle the messages sent by Unity.
 */
public abstract class AbstractMasElementArtifact extends AbstractMasElement {

    // Message type and payload that Unity routes to Artifact.HandleTriggeredEvent().
    protected static final String ARTIFACT_ACTION_MESSAGE_TYPE = "artifactAction";
    protected static final String ARTIFACT_ACTION_PAYLOAD = "triggered";

    // Name of the artifact, identical to the name of its GameObject in Unity.
    protected String artifactName;

    /**
     * Common initialisation, to be called first by the init operation of every subclass.
     * It creates the logger, connects to the WebSocket server opened by the Unity body on the
     * given port, waiting until it is open, and empties the log file of the previous run.
     */
    protected void init(String artifactName, int port) {
        jacamoElementName = artifactName;
        this.artifactName = artifactName;
        initializeLogger(artifactName);
        initializeWebSocketConnection(port, artifactName);
        cleanLogFile();
    }

    // Defines an observable property with its initial value.
    protected <T> void initializeProperty(String propertyName, T property) {
        defineObsProperty(propertyName, property);
    }

    // Updates an observable property, converting the value to the type of the property.
    @INTERNAL_OPERATION
    protected <T> void setProperty(String propertyName, T property) {
        getObsProperty(propertyName).updateValue(ObjectMapperUtils.convertObject(property, new TypeReference<T>() {}));
    }

    // Returns the value of an observable property converted to the requested type.
    @INTERNAL_OPERATION
    protected <R> R getProperty(String propertyName, TypeReference<R> target) {
        ObsProperty prop = getObsProperty(propertyName);
        Object value = prop.getValue();
        return ObjectMapperUtils.convertObject(value, target);
    }

    // Sends the signal plan(object) to every agent focusing on the artifact.
    @INTERNAL_OPERATION
    protected void signalAllAgents(String plan, Object object) {
        lock.lock();
        try {
            signal(plan, object);
        } finally {
            lock.unlock();
        }
    }

    // Sends the signal "tick", so that the focusing agents perceive the latest changes.
    @INTERNAL_OPERATION
    protected void signalAgentsByTick() {
        lock.lock();
        try {
            signal("tick");
        } finally {
            lock.unlock();
        }
    }

    /**
     * Notifies the Unity body that an action took place, so that it can update its representation.
     * Unity receives the message in Artifact.HandleTriggeredEvent(), with actionName as AgentEvent
     * and params as Param. This is the standard channel from JaCaMo to Unity for library artifacts.
     */
    protected void notifyUnityAction(String actionName, Map<String, Object> params) {
        WsMessage wsMessage = new WsMessage();
        wsMessage.setMessageType(ARTIFACT_ACTION_MESSAGE_TYPE);
        wsMessage.setMessagePayload(ARTIFACT_ACTION_PAYLOAD);
        wsMessage.setAgentEvent(actionName);
        wsMessage.setAgentName(this.artifactName);
        wsMessage.setParam(params);

        send(ObjectMapperUtils.convertIntoJsonString(wsMessage));
    }

    // Artifact name with a lowercase first letter, as it appears in the agents' beliefs
    // (e.g. "TokenMachine" becomes "tokenMachine").
    protected String normalizedArtifactName() {
        if (artifactName == null || artifactName.isEmpty()) {
            return artifactName;
        }

        return Character.toLowerCase(artifactName.charAt(0)) + artifactName.substring(1);
    }

    // Messages from Unity are ignored by default.
    @Override
    public void onMessageReceived(String message) {}

    // Called once the connection with the Unity body is open.
    @Override
    public void onConnectionEstablished(){
        writeLog("Connection Established");
    }

}
