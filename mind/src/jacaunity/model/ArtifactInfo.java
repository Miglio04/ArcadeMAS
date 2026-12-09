package jacaunity.model;

import lombok.Data;

/**
 * Name and type of an artifact seen by an avatar, sent by Unity with artifactSeen (see
 * AbstractMasElementAgent).
 */
@Data
public class ArtifactInfo {

    private String artifactName;
    private String artifactType;
}
