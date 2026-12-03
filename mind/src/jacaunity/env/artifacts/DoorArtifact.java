package jacaunity.env.artifacts;

import jacaunity.env.artifacts.base.AbstractMasElementArtifact;
import jacaunity.model.WsMessage;
import jacaunity.utils.ObjectMapperUtils;
import cartago.OPERATION;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.core.type.TypeReference;
import java.util.LinkedHashMap;
import java.util.Map;

/**
 * Door of the Unity scene, whose body is made of DoorVarcoScript and DoorVarcoArtifactBridge.
 * It is not declared in the .jcm file: the explorer creates one for every door it finds.
 * Observable properties: isOpen, isLocked, type ("door") and the position x, y, z.
 */
public class DoorArtifact extends AbstractMasElementArtifact {

    // Creates the door with the state and the position detected by the explorer.
    @OPERATION
    void init(String id, int port,
              String isOpen, String isLocked,
              float x, float y, float z) {
        try {
            super.init(id, port);
            defineObsProperty("isOpen",   Boolean.parseBoolean(isOpen));
            defineObsProperty("isLocked", Boolean.parseBoolean(isLocked));
            defineObsProperty("type",     "door");
            defineObsProperty("x", x);
            defineObsProperty("y", y);
            defineObsProperty("z", z);
        }catch(Exception e) {
            System.out.println("[envManager] error in door artifact creation: " + e.getMessage() + ", port: " + port);
        }
    }

    /**
     * Handles the "update_status" messages that Unity sends when the door opens, closes,
     * is locked or unlocked: isOpen and isLocked are updated and the focusing agents receive a tick.
     */
    @Override
    public void onMessageReceived(String message) {
        try {
            WsMessage wsMsg = ObjectMapperUtils.convertJsonStringToObject(
                    message, new TypeReference<>() {});

            if ("update_status".equals(wsMsg.getMessageType())) {
                java.util.Map<String, Object> params =
                    (java.util.Map<String, Object>) wsMsg.getParam();
                if (params != null) {
                    Object isOpen   = params.get("isOpen");
                    Object isLocked = params.get("isLocked");
                    if (isOpen   != null) getObsProperty("isOpen").updateValue(isOpen);
                    if (isLocked != null) getObsProperty("isLocked").updateValue(isLocked);
                    writeLog("[" + artifactName + "] isOpen=" + isOpen + " isLocked=" + isLocked);
                }
            }
            execInternalOp("signalAgentsByTick");
        } catch (Exception e) {
            logger.info("DoorArtifact error: " + e);
        }
    }

    // Asks Unity to open the door. The resulting state arrives with an "update_status" message.
    @OPERATION
    void tryOpen() {
        try {
            Map<String, Object> payload = new LinkedHashMap<>();
            payload.put("operation",    "open_door");
            payload.put("artifactName", artifactName);
            send(new ObjectMapper().writeValueAsString(payload));
        } catch (Exception e) {
            writeLog("Errore tryOpen: " + e.getMessage());
        }
    }
}
