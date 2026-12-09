package jacaunity.vesna;

import jason.asSemantics.*;
import jason.asSyntax.*;

import org.json.JSONObject;
import java.util.Set;

/**
 * Internal action that turns the body: rotate(left | right | forward | backward), rotate(Target)
 * looks at a target, rotate(Target, Id) at the target with that id.
 * Note: it builds the command but does not send it to the body (perform is not called).
 */
public class rotate extends DefaultInternalAction {
   
    // Directions accepted by rotate(Direction); any other argument is a target.
    Set directions = Set.of( "left", "right", "forward", "backward" );

    @Override
    public Object execute( TransitionSystem ts, Unifier un, Term[] args ) throws Exception {

        JSONObject data = new JSONObject();
        if ( args.length == 0 )
            return false;
        
        if ( directions.contains( args[0].toString() ) ){
            data.put( "type", "direction" );
            data.put( "direction", args[0].toString() );
        } else {
            data.put( "type", "lookat" );
            data.put( "target", args[0].toString() );
            if ( args.length == 2 )
                data.put( "id", ( ( NumberTerm ) args[1] ).solve() );
        }
        

        JSONObject action = new JSONObject();
        action.put( "sender", ts.getAgArch().getAgName() );
        action.put( "receiver", "body" );
        action.put( "type", "rotate" );
        action.put( "data", data );

        return true;
    }
}
