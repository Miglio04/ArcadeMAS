package jacaunity.vesna;

import jason.asSemantics.*;
import jason.asSyntax.*;

import org.json.JSONObject;

/**
 * Internal action that shows a message in the speech balloon of the body:
 * says(Msg), says(To, Msg), says(To, Msg, Emotion). An unbound Emotion becomes "neutrality".
 */
public class says extends DefaultInternalAction {

    @Override
    public Object execute( TransitionSystem ts, Unifier un, Term[] args ) throws Exception {

        if ( args.length == 0 || args.length > 3 )
            return false;

        // // String performative = args[0].toString();
        // // String recipient = args[1].toString();
        // // String msg = args[2].toString();

        JSONObject action = new JSONObject();
        action.put( "sender", "mind" );
        action.put( "receiver", "body" );
        action.put( "type", "say" );
        JSONObject data = new JSONObject();

        if ( args.length == 1 ) 
            data.put( "msg", args[0].toString() );
        else if ( args.length == 2 ) {
            data.put( "recipient", args[0].toString() );
            data.put( "msg", args[1].toString() );
        }
        else if ( args.length == 3 ) {
            data.put( "recipient", args[0].toString() );
            data.put( "msg", args[1].toString() );
            data.put( "emotion", args[2].isVar() ? "neutrality" : args[2].toString() );
        }
        else if ( args.length == 4 ) {
            data.put( "performative", args[0].toString() );
            data.put( "recipient", args[1].toString() );
            data.put( "msg", args[2].toString() );
            data.put( "emotion", args[3].isVar() ? "neutrality" : args[3].toString() );
        }
        action.put( "data", data );

        VesnaAgent ag = ( VesnaAgent ) ts.getAg();
        ag.perform( action.toString() );

        return true;
    }
}
