package jacaunity.env.artifacts.base;

import jacaunity.websocket.WsClient;
import cartago.AgentId;
import cartago.Artifact;
import cartago.INTERNAL_OPERATION;

import java.io.FileWriter;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.Paths;
import java.time.LocalDateTime;
import java.time.format.DateTimeFormatter;
import java.util.concurrent.locks.Lock;
import java.util.concurrent.locks.ReentrantLock;
import java.util.logging.Logger;
import java.net.URI;

/**
 * Root of every JaCaMo element that has a body in Unity: artifacts (AbstractMasElementArtifact) and
 * agent artifacts (AbstractMasElementAgent).
 * Unity runs a WebSocket server for each element; this class connects to it as a client, sends the
 * messages, signals single agents and writes the log file logs/<name>-monitoring.log.
 */
public abstract class AbstractMasElement extends Artifact{

    // Java logger, named after the element.
    protected Logger logger = null;
    // WebSocket client connected to the Unity body.
    private WsClient client;
    // Name of the element, also used for the log file.
    protected String jacamoElementName;
    // Shared by the operations that must not run at the same time.
    protected final Lock lock = new ReentrantLock();

    // Called for every message sent by the Unity body.
    public abstract void onMessageReceived(String message);

    // Called once the connection with the Unity body is open.
    public abstract void onConnectionEstablished();

    // Creates the Java logger.
    protected void initializeLogger(String loggerClassName) {
        this.logger = Logger.getLogger(loggerClassName);
    }

    // Connects to the WebSocket server of the Unity body on localhost:<port> and waits until the
    // connection is open, then calls onConnectionEstablished. Unity must already be running.
    protected void initializeWebSocketConnection(int port, String name) {
        String host = "localhost";
        try {
            System.out.println("Trying to connect " + name);
            client = new WsClient( new URI( "ws://" + host + ":" + port ) );
            client.setMsgHandler( this::onMessageReceived );

            client.connect();
            int i = 0;
            while (!client.isOpen()) {
                Thread.sleep(100);
                if (i%10 == 0){
                    System.out.println("Connection not established yet for: " + name + ", port: " + port);
                }
                i+=1;
            }

            onConnectionEstablished();
        } catch ( Exception e ) {
            writeLog("Failed to establish WebSocket connection: " + e.getMessage());
            e.printStackTrace();
        }
    }

    // Sends a JSON message to the Unity body.
    public void send( String msg ) {
        client.send( msg );
    }

    // Sends the signal plan(param) only to agentName. An array param becomes several arguments.
    @INTERNAL_OPERATION
    protected void signalAgent(String agentName, String plan, Object param) {
        AgentId agentId = new AgentId(agentName, agentName, 0, "", null);
        if(param == null){
            signal(agentId, plan);
        } else if (param instanceof Object[]) {
            signal(agentId, plan, (Object[]) param);
        }  else {
            signal(agentId, plan, param);
        }
    }

    // Empties logs/<name>-monitoring.log, at every start.
    protected void cleanLogFile() {
        String filePath = jacamoElementName + "-monitoring.log";

        Path logFilePath = Paths.get("./logs", filePath);
        // Use FileWriter in append mode
        try (FileWriter fw = new FileWriter(logFilePath.toFile(), false)) {
            fw.write("");
        } catch (IOException e) {
            e.printStackTrace();
        }
    }

    // Appends a line with a timestamp to logs/<name>-monitoring.log and to the Java logger.
    protected void writeLog(String message) {
        String filePath = jacamoElementName + "-monitoring.log";

        Path logFilePath = Paths.get("./logs", filePath);
        // Create the directory if it doesn't exist
        try {
            Files.createDirectories(logFilePath.getParent());
        } catch (IOException e) {
            e.printStackTrace();
        }

        // Get current timestamp
        LocalDateTime now = LocalDateTime.now();
        DateTimeFormatter formatter = DateTimeFormatter.ofPattern("yyyy-MM-dd HH:mm:ss");
        String timestamp = now.format(formatter);

        // Use FileWriter in append mode
        try (FileWriter fw = new FileWriter(logFilePath.toFile(), true)) { // 'true' for append mode
            fw.write("[" + timestamp + "]" + " - " + jacamoElementName + " - " + message);
            fw.write("\n");
        } catch (IOException e) {
            e.printStackTrace();
        }

        logger.info(message);
    }

}
