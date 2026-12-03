package jacaunity.env.topologicalmovement.artifacts;

import jacaunity.env.artifacts.base.AbstractMasElementArtifact;
import jacaunity.model.WsMessage;
import jacaunity.utils.ObjectMapperUtils;
import cartago.OPERATION;
import com.fasterxml.jackson.core.type.TypeReference;

/**
 * Object found in a room while exploring (a chair, a desk, ...), seen by the vision cone of a Unity agent.
 * The explorer creates it with makeArtifact when it uploads the graph; the agents that focus on it
 * get its observable properties as beliefs: artifactId (e.g. "chair_lobby"), roomId, type
 * ("room_object") and the position x, y, z. When the object is seen in another room, Unity sends
 * "update_room" and roomId is updated.
 */
public class RoomObjectArtifact extends AbstractMasElementArtifact {

    // Creates the object in the room roomId, at the position found by the explorer.
    @OPERATION
    void init(String id, int port, String roomId,
              double x, double y, double z) {

        super.init(id, port);

        defineObsProperty("artifactId", id);
        defineObsProperty("roomId",     roomId);
        defineObsProperty("type",       "room_object");
        defineObsProperty("x",          x);
        defineObsProperty("y",          y);
        defineObsProperty("z",          z);

        log("RoomObjectArtifact '" + id + "' creato in stanza '" + roomId + "'");
    }

    // Handles "update_room" from Unity (the object is now in another room); the focusing agents receive a tick.
    @Override
    public void onMessageReceived(String message) {
        try {
            WsMessage wsMsg = ObjectMapperUtils.convertJsonStringToObject(
                    message, new TypeReference<>() {});

            // The object was seen in a different room
            if ("update_room".equals(wsMsg.getMessageType())) {
                java.util.Map<String, Object> params =
                    (java.util.Map<String, Object>) wsMsg.getParam();
                if (params != null) {
                    Object newRoomId = params.get("roomId");
                    if (newRoomId != null) {
                        getObsProperty("roomId").updateValue(newRoomId.toString());
                        log("'" + artifactName + "' aggiornato: ora in stanza '" + newRoomId + "'");
                    }
                }
            }

            execInternalOp("signalAgentsByTick");
        } catch (Exception e) {
            logger.info("RoomObjectArtifact error: " + e);
        }
    }
}
