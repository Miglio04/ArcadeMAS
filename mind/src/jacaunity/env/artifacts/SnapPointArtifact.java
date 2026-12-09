package jacaunity.env.artifacts;

import jacaunity.env.artifacts.base.AbstractMasElementArtifact;
import jacaunity.model.Point3D;
import jacaunity.model.WsMessage;
import jacaunity.utils.ObjectMapperUtils;
import cartago.OPERATION;
import cartago.ObsProperty;
import com.fasterxml.jackson.core.type.TypeReference;
import org.json.JSONArray;
import org.json.JSONObject;

/**
 * Place where agents can put down a grabbed object (a counter, a table, ...).
 * Its Unity body is SnapPointArtifact; objects are released on it with
 * GrabbableArtifact.attemptRelease(<snap point name>).
 */
public class SnapPointArtifact extends AbstractMasElementArtifact {

    // The third argument (the transform sent by Unity, as JSON) is not used.
    @OPERATION
    public void init(String artifactName, int webSocketPort, String transformJson) {
        super.init(artifactName, webSocketPort);
        defineObsProperty("isAvailable", true);
    }

    // Whether the snap point is free.
    @OPERATION
    boolean isAvailable() {
        ObsProperty prop = getObsProperty("isAvailable");
        return prop.booleanValue();
    }

    // Messages from Unity are only logged; the focusing agents receive a tick.
    @Override
    public void onMessageReceived(String message) {
        try {
            lock.lock();
            writeLog("[GrabbableArtifact] Message received from Unity: " + message);
            WsMessage wsMessage = ObjectMapperUtils.convertJsonStringToObject(message, new TypeReference<>() {});
            execInternalOp("signalAgentsByTick");
        } catch (Exception e){
            logger.info("Exception " + e);
        }
        finally {
            lock.unlock();
        }
    }
}
