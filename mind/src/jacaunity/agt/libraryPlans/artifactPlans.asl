/* STRATEGIES TO RETRIEVE ARTIFACTS BY CALLING ENVIRONMENT MANAGER */
@retrieve_artifacts_by_type[atomic]
+!retrieve_artifacts_by_type(ArtifactType, Artifacts) <-
    lookupArtifact("envManager", LeadArtifactId);
    .my_name(Name);
    retrieveArtifactsByType(ArtifactType, Name)[artifact_id(LeadArtifactId)];
    .wait({+artifact_names(Artifacts)}).

@retrieve_nearest_artifacts_by_type[atomic]
+!retrieve_nearest_artifacts_by_type(ArtifactType, Artifacts, Rooms) <-
    .print("Retrieving artifacts: ", ArtifactType);
    lookupArtifact("envManager", LeadArtifactId);
    .my_name(Name);
    retrieveNearestArtifactByType(ArtifactType, Name)[artifact_id(LeadArtifactId)];
    .wait({+artifact_names(Artifacts, Rooms)}).

@retrieve_all_artifacts[atomic]
+!retrieve_all_artifacts(ArtifactType, Artifacts) <-
    lookupArtifact("envManager", LeadArtifactId);
    .my_name(Name);
    retrieveAllArtifacts(Name)[artifact_id(LeadArtifactId)];
    .wait({+artifact_names(Artifacts)}).

/* MUTUAL EXCLUSION PLANS */
+!acquire_access(ArtifactId, NormalizedName)
    : .my_name(Me) & (owner("")[artifact_id(ArtifactId)] | owner(Me)[artifact_id(ArtifactId)])
    <- requestAccess(Me)[artifact_id(ArtifactId)];
        .wait(access_granted_ready(NormalizedName));
        -access_granted_ready(NormalizedName).

+!acquire_access(ArtifactId, NormalizedName)
    <- .my_name(Me);
        .print("The artifact ", NormalizedName, " is occupied. Waiting for it to become available...");
        requestAccess(Me)[artifact_id(ArtifactId)];
        .wait(access_granted_ready(NormalizedName));
        -access_granted_ready(NormalizedName);
        .print("The artifact is now available! Proceeding.");
        .wait(1000).

+access_granted(ArtifactName)
    <- +access_granted_ready(ArtifactName).

/* GRABBABLE ARTIFACTS PLANS */
+released(ArtifactName, SnapPointName) : true <-
    jacaunity.vesna.release(ArtifactName, SnapPointName);
    -holding(ArtifactName);
    .print("Agent released the artifact").

+grabbed(ArtifactName) : true <-
    jacaunity.vesna.grab(ArtifactName);
    +holding(ArtifactName).