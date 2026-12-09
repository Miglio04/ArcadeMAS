package jacaunity.env.artifacts.base;

import jacaunity.model.ArtifactInfo;
import jacaunity.model.WsMessage;
import jacaunity.utils.AgentUtils;
import jacaunity.utils.ObjectMapperUtils;
import cartago.INTERNAL_OPERATION;
import cartago.OPERATION;
import cartago.OpFeedbackParam;
import com.fasterxml.jackson.core.type.TypeReference;
import jason.asSyntax.ASSyntax;
import jason.asSyntax.Atom;
import jason.asSyntax.Literal;
import jason.asSyntax.parser.ParseException;

import java.io.FileWriter;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.Paths;
import java.time.LocalDateTime;
import java.time.format.DateTimeFormatter;
import java.util.*;
import java.util.stream.Collectors;

import static jacaunity.utils.AgentUtils.*;

/**
 * Base class of the agent artifacts: a CArtAgO artifact named <agent>Agent (e.g. bobAgent), linked
 * to the avatar of the agent in Unity.
 * It forwards to the agent what the avatar perceives (destinationReached, agentSeen, artifactSeen)
 * and offers operations for the agent's memory and conversations. Note: the .jcm generator does not
 * create agent artifacts at the moment, so this class and AgentMasElement are not used.
 */
public abstract class AbstractMasElementAgent extends AbstractMasElement {

    // e.g. bobAgent
    protected String agentNameForJava;
    // e.g. bob
    protected String agentNameForJason;

    // Connects to the Unity avatar. agentName is the artifact name (bobAgent), the agent is bob.
    protected void init(String agentName, int port) {
        jacamoElementName = agentName;
        this.agentNameForJava = agentName;
        this.agentNameForJason = agentName.split("Agent")[0];
        initializeLogger(agentName);
        initializeWebSocketConnection(port, agentNameForJava);
        // Clean file by removing old logs
        cleanLogFile();
        // writeLog("WebSocket server for - " + agentName +
        //         " started on port: " + server.getPort());
    }

    // Sends a message to the avatar. request is msg(<agent>, <messageType>, <messagePayload>).
    @OPERATION
    public void notifyUnity(String request) {
        // Parse the literal string
        Literal literal = Literal.parseLiteral(request);
        Map<String, String> msg = new HashMap<>();
        msg.put("agentName", literal.getTerm(0).toString());
        msg.put("messageType", AgentUtils.cleanString(literal.getTerm(1).toString()));
        msg.put("messagePayload", AgentUtils.cleanString(literal.getTerm(2).toString()));
        // Prepare the message
        WsMessage wsMessage = new WsMessage();
        wsMessage.setMessageType(msg.get("messageType"));
        wsMessage.setMessagePayload(msg.get("messagePayload"));
        wsMessage.setAgentName(msg.get("agentName"));
        // Stringify into JSON object
        String msgToSendJson = ObjectMapperUtils.convertIntoJsonString(wsMessage);

        writeLog(msgToSendJson);

        send(msgToSendJson);
    }

    // Messages from the avatar, converted into signals for the agent.
    @Override
    public void onMessageReceived(String message) {
        writeLog("Message received from Unity: " + message);
        try {
            WsMessage wsMessage = ObjectMapperUtils.convertJsonStringToObject(message, new TypeReference<>() {
            });
            evaluateReceivedMessage(wsMessage);
        } catch (Exception e) {
            logger.info("Exception encountered.");
            e.printStackTrace();
        }
    }

    // destinationReached → signal <agentEvent>(<destination>); eyes/agentSeen → agentSeen(<agent>);
    // eyes/artifactSeen → artifactSeen(<artifact info as literal>).
    private void evaluateReceivedMessage(WsMessage wsMessage) throws Exception {
        writeLog("Message: " + wsMessage.toString());
        String messageType = wsMessage.getMessageType();
        switch (messageType) {
            case "destinationReached" -> { // Need to signal the agent
                // Evaluate the messageType to signal
                String destReached = (String) wsMessage.getParam();
                execInternalOp("signalAgent", agentNameForJason, wsMessage.getAgentEvent(), destReached);
            }
            case "eyes" -> { // Avatar has seen something (another avatar or an artifact)
                if ("agentSeen".equals(wsMessage.getAgentEvent())) {
                    writeLog("Agent has seen an agent!!");
                    String seenElement = (String) wsMessage.getParam();
                    execInternalOp("signalAgent", agentNameForJason, wsMessage.getAgentEvent(), seenElement);
                } else if ("artifactSeen".equals(wsMessage.getAgentEvent())) { // Agent has seen an artifact
                    ArtifactInfo artifactInfo = ObjectMapperUtils
                            .convertObject(wsMessage.getParam(), ArtifactInfo.class);
                    writeLog("Agent seen an artifact!!");
                    writeLog(artifactInfo.toString());
                    execInternalOp("signalAgent", agentNameForJason, wsMessage.getAgentEvent(),
                            convertObjectToLiteral(artifactInfo));
                }
            }
            default -> throw new Exception();
        }
    }

    // The agent receives connection_established(true).
    @Override
    @INTERNAL_OPERATION
    public void onConnectionEstablished() {
        writeLog("Connection established. Signal agent.");
        execInternalOp("signalAgent", agentNameForJason, "connection_established", true);
    }

    // Logging for the agent. Disabled: it does nothing.
    @OPERATION
    public void writeLogForAgent(Object[] params) {
        return;
        // StringBuilder message = new StringBuilder();
        // for (Object param : params) {
        //     message.append(param.toString()).append(" ");
        // }
        // writeLog(message.toString());
    }

    // Adds elementToAdd to the list of the elements seen by the agent and returns the new list.
    @OPERATION
    public void updateSeenElements(Object[] seenElements, String elementToAdd, OpFeedbackParam<Literal> updatedSeenElements) throws ParseException {
        Literal literal = updateAgentMemory(seenElements, elementToAdd);
        // Set the output parameter
        updatedSeenElements.set(literal);
    }

    // Returns true if agentName is in the friend list.
    @OPERATION
    public void checkIfAgentIsAFriend(String agentName, Object[] friendList, OpFeedbackParam<Literal> isAFriend) {
        List<String> friends = mapJacamoListIntoStringList(friendList);

        if (friends.contains(agentName)) {
            isAFriend.set(Literal.parseLiteral("true"));
        } else {
            isAFriend.set(Literal.parseLiteral("false"));
        }
    }

    // Reply to a line of a conversation between two agents, implemented by the subclass.
    @OPERATION
    public abstract void processConversation(String content, OpFeedbackParam<String> replyContent);

}
