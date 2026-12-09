package jacaunity.env.artifacts;

import jacaunity.env.artifacts.base.AbstractMasElementArtifact;
import jacaunity.model.WsMessage;
import jacaunity.utils.ObjectMapperUtils;
import cartago.OPERATION;
import com.fasterxml.jackson.core.type.TypeReference;

/**
 * Fallback artifact for the Unity artifacts that have no Java class of their own.
 * Unity declares it in the .jcm file when it finds no <ArtifactType>Artifact class and the
 * artifact is not grabbable. It only connects to its Unity body: no properties, no operations.
 */
public class GenericArtifact extends AbstractMasElementArtifact {

    // The third argument (the properties of the Unity artifact, as JSON) is not used.
    @OPERATION
    void init(String artifactName, int webSocketPort, String property) {
        super.init(artifactName, webSocketPort);
    }
}
