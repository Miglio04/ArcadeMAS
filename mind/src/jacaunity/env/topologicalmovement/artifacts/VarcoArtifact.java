package jacaunity.env.topologicalmovement.artifacts;

import jacaunity.env.artifacts.base.AbstractMasElementArtifact;
import cartago.OPERATION;

/**
 * Open passage between two rooms (a "varco": an opening without a door). The explorer creates one for
 * every passage it finds. It has the same properties as DoorArtifact, so that the movement plans treat
 * doors and passages alike: isOpen (always true), isLocked (always false), type ("varco") and the
 * position x, y, z. It has no operations.
 */
public class VarcoArtifact extends AbstractMasElementArtifact {

    // Creates the passage at the position found by the explorer.
    @OPERATION
    void init(String id, int port, float x, float y, float z) {
        try {
        super.init(id, port);
        defineObsProperty("isOpen",   true);
        defineObsProperty("isLocked", false);
        defineObsProperty("type",     "varco");
        defineObsProperty("x", x);
        defineObsProperty("y", y);
        defineObsProperty("z", z);
        }catch(Exception e){
            System.out.println("[envManager] Error in varco artifact creation: " + e.getMessage() + ", port: " + port);
        }
    }

}