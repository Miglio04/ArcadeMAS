package jacaunity.model;

import lombok.AllArgsConstructor;
import lombok.Data;
import lombok.NoArgsConstructor;

/**
 * Message exchanged with the Unity bodies, as JSON. Unity has the same class (WsMessage.cs).
 * messageType and messagePayload say what the message is (e.g. artifactAction / triggered),
 * agentName is the sender or the receiver.
 */
@Data
@NoArgsConstructor
@AllArgsConstructor
public class WsMessage {

    private String messageType;
    private String messagePayload;
    // Event to signal to the agent
    private String agentEvent;
    private String agentName;
    // Parameters of the message: a value, a list or a map, depending on the message.
    private Object param;

}
