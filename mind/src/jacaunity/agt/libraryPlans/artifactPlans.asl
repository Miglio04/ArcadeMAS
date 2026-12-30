// Plans to use artifacts: search them through the environment manager, wait for a seat (exclusive or
// shared access), grab and release objects. Included by genericAgent.asl.

/* STRATEGIES TO RETRIEVE ARTIFACTS BY CALLING ENVIRONMENT MANAGER */
// Names of the artifacts of a type. The environment manager answers with the signal
// artifact_names(Names).
@retrieve_artifacts_by_type[atomic]
+!retrieve_artifacts_by_type(ArtifactType, Artifacts) <-
    lookupArtifact("envManager", LeadArtifactId);
    .my_name(Name);
    retrieveArtifactsByType(ArtifactType, Name)[artifact_id(LeadArtifactId)];
    .wait({+artifact_names(Artifacts)}).

// Artifacts of a type sorted by distance from the agent, with their rooms: artifact_names(Names,
// Rooms).
@retrieve_nearest_artifacts_by_type[atomic]
+!retrieve_nearest_artifacts_by_type(ArtifactType, Artifacts, Rooms) <-
    .print("Retrieving artifacts: ", ArtifactType);
    lookupArtifact("envManager", LeadArtifactId);
    .my_name(Name);
    retrieveNearestArtifactByType(ArtifactType, Name)[artifact_id(LeadArtifactId)];
    .wait({+artifact_names(Artifacts, Rooms)}).

// All the artifacts of the scene (ArtifactType is not used).
@retrieve_all_artifacts[atomic]
+!retrieve_all_artifacts(ArtifactType, Artifacts) <-
    lookupArtifact("envManager", LeadArtifactId);
    .my_name(Name);
    retrieveAllArtifacts(Name)[artifact_id(LeadArtifactId)];
    .wait({+artifact_names(Artifacts)}).

/* MUTUAL EXCLUSION PLANS */
// Access to an artifact with a limited number of seats (SharedAccessArtifact, e.g. one for an arcade cabinet):
// requestAccess, then wait for access_granted.
// The artifact looks free (a free seat, "") or already owned by the agent.
+!acquire_access(ArtifactId, NormalizedName)
    : .my_name(Me) & owners(Seats)[artifact_id(ArtifactId)] & (.member("", Seats) | .member(Me, Seats))
    <- requestAccess(Me)[artifact_id(ArtifactId)];
        .wait(access_granted_ready(NormalizedName));
        -access_granted_ready(NormalizedName).

// The artifact is busy: the agent waits in its queue.
+!acquire_access(ArtifactId, NormalizedName)
    <- .my_name(Me);
        .print("The artifact ", NormalizedName, " is occupied. Waiting for it to become available...");
        requestAccess(Me)[artifact_id(ArtifactId)];
        .wait(access_granted_ready(NormalizedName));
        -access_granted_ready(NormalizedName);
        .print("The artifact is now available! Proceeding.");
        .wait(1000).

// Signal of SharedAccessArtifact: the agent has a seat and can use the artifact.
+access_granted(ArtifactName)
    <- +access_granted_ready(ArtifactName).

/* GRABBABLE ARTIFACTS PLANS */
// Signals of GrabbableArtifact: the body puts the object down on the snap point, or takes it in its
// hand.
+released(ArtifactName, SnapPointName) : true <-
    jacaunity.vesna.release(ArtifactName, SnapPointName);
    -holding(ArtifactName);
    .print("Agent released the artifact").

+grabbed(ArtifactName) : true <-
    jacaunity.vesna.grab(ArtifactName);
    +holding(ArtifactName).