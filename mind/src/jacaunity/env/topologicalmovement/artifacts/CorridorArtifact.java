package jacaunity.env.topologicalmovement.artifacts;

import jacaunity.env.artifacts.base.AbstractMasElementArtifact;
import jacaunity.model.WsMessage;
import jacaunity.utils.ObjectMapperUtils;
import cartago.OPERATION;
import com.fasterxml.jackson.core.type.TypeReference;

/**
 * Corridor of the building, with its two poles (the ends that connect it to the rooms). The explorer
 * creates one for every corridor it finds. Observable properties: corridorId, the positions of the
 * poles (pole1x..z, pole2x..z) and polesInitialized. It has no operations.
 */
public class CorridorArtifact extends AbstractMasElementArtifact {

    // Creates the corridor with the positions of its two poles.
    @OPERATION
    void init(String id, int port,
            double p1x, double p1y, double p1z,
            double p2x, double p2y, double p2z) {
        super.init(id, port);
        defineObsProperty("corridorId",       id);
        defineObsProperty("pole1x",           p1x);
        defineObsProperty("pole1y",           p1y);
        defineObsProperty("pole1z",           p1z);
        defineObsProperty("pole2x",           p2x);
        defineObsProperty("pole2y",           p2y);
        defineObsProperty("pole2z",           p2z);
        defineObsProperty("polesInitialized", true);
    }

    // Messages from Unity are not handled yet; the focusing agents receive a tick.
    @Override
    public void onMessageReceived(String message) {
        try {
            WsMessage wsMsg = ObjectMapperUtils.convertJsonStringToObject(
                    message, new TypeReference<>() {});

            // To handle in the future, e.g. "set_occupied", "set_closed".
            // switch (wsMsg.getOperation()) {
            //     case "set_occupied" -> ...
            // }

            execInternalOp("signalAgentsByTick");
        } catch (Exception e) {
            logger.info("CorridorArtifact error: " + e);
        }
    }
}