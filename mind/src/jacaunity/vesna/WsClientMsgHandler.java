package jacaunity.vesna;

/**
 * Receiver of the messages and errors of WsClient; implemented by VesnaAgent.
 */
public interface WsClientMsgHandler {
    
    public void handle_msg( String msg );
    public void handle_error( Exception ex );
}