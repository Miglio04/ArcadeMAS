package jacaunity.vesna;

import jason.asSemantics.*;
import jason.asSyntax.*;
import jason.asSyntax.StringTerm;

import java.util.Set;

import org.json.JSONObject;

/**
 * Internal action that moves the body: walk() takes a step, walk(N) a step of length N,
 * walk(Target) goes to a target (an artifact, a room node, or random for a random walk),
 * walk(Target, Id) goes to the target with that id.
 * The body answers with reached(place, Target) when it arrives.
 */
public class walk extends DefaultInternalAction {

    // Types
    private static final String TYPE_STEP = "step";
    private static final String TYPE_GOTO = "goto";
    private static final String TYPE_NONE = "none";

    // Builds {sender, receiver: body, type: walk, data: {type: step | goto, length | target, id}}
    // and sends it to the body.
    @Override
    public Object execute( TransitionSystem ts, Unifier un, Term[] args ) throws Exception {
        String type = "none";

        if ( args.length == 0 )
            type = TYPE_STEP;
        else if ( args.length == 1 ){

            if ( args[0].isNumeric() )
                type = TYPE_STEP;
            else if (args[0].isLiteral() || args[0].isString())
                type = TYPE_GOTO;
        } else if ( args.length == 2 && (args[0].isLiteral() || args[0].isString()) && args[1].isNumeric() )
            type = TYPE_GOTO;
        else if ( args.length == 2 && (args[0].isLiteral() || args[0].isString()) && !args[1].isGround() )
            type = TYPE_GOTO;
        else
            return false;

        JSONObject data = new JSONObject();
        data.put( "type", type );
        if ( type.equals( "step" ) ){
            if ( args.length == 2 ){
                data.put( "length", ( ( NumberTerm ) args[1] ).solve() );
            }
        } else if ( type.equals( TYPE_GOTO ) ) {
            // Without the quotes of a string target (e.g. "Pacman" becomes Pacman)
            data.put( "target", args[0].toString().replace( "\"", "" ) );
            if ( args.length == 2 && args[1].isGround() )
                data.put( "id", ( ( NumberTerm ) args[1] ).solve() );
        }

        JSONObject action = new JSONObject();
        action.put( "sender", ts.getAgArch().getAgName() );
        action.put( "receiver", "body" );
        action.put( "type", "walk" );
        action.put( "data", data );

        System.out.println( action.toString() );

        VesnaAgent ag = ( VesnaAgent ) ts.getAg();
        ag.perform( action.toString() );

        return true;
    }

}
