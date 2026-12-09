// Agent of the Grabbable example: takes the nearest Cylinder (GrabbableArtifact) and puts it down on the
// nearest SnapPoint (SnapPointArtifact). Initial goal: grab_artifact.

/* INCLUDE */
{ include("libraryAgents/genericAgent.asl") }
{ include("examples/catemiki/buyItemPlans.asl") }
{ include("examples/catemiki/initialGoalsPlan.asl") }

/* ----------------- INITIAL BELIEFS ----------------- */

/* ----------------- LOGIC PLANS ---------------------*/

// Walks to the nearest cylinder and grabs it, then releases it.
@grab_artifact
+!grab_artifact : true <-
    .print("retrieving artifacts...");
    lookupArtifact("envManager", ArtId);
    focus(ArtId);
    !retrieve_nearest_artifacts_by_type("Cylinder", Artifacts, _);
    Artifacts = [First | _];
    stopFocus(ArtId);
    !reach_destination(First);
    .wait({ +reached(place, Dest) });
    .nth(0, First, Upper); // Get the first character of the string
    .lower_case(Upper, Lower); // Make it lowercase
    .replace(First, Upper, Lower, NormalizedName); // replace the first character.
    lookupArtifact(NormalizedName, GrabArtId);
    focus(GrabArtId);
    attemptGrab[artifact_id(GrabArtId)];
    stopFocus(GrabArtId);
    -movement_in_progress(_);
    !release_artifact.

// Nothing in the hand yet: wait for holding(_).
@release_artifact_discovering
+!release_artifact : not holding(_) <-
    .wait("+holding(_)");
    !release_artifact.

// Walks to the nearest snap point and puts the object down.
@release_artifact
+!release_artifact[source(Sender)] : holding(ArtifactName) <-
    .print("Agent wants to release the artifact");
    lookupArtifact("envManager", EnvArtId);
    focus(EnvArtId);
    !retrieve_nearest_artifacts_by_type("SnapPoint", Artifacts, _);
    Artifacts = [First | _];
    stopFocus(EnvArtId);
    !reach_destination(First);
    .wait({ +reached(place, Dest) });
    .nth(0, ArtifactName, Upper); // Get the first character of the string
    .lower_case(Upper, Lower); // Make it lowercase
    .replace(ArtifactName, Upper, Lower, NormalizedName); // replace the first character.
    lookupArtifact(NormalizedName, ArtId);
    focus(ArtId);
    attemptRelease(First).



// The cylinder was taken by someone else.
-!grab_artifact <-
    .print("Artifact was not available, agent will keep walking.").

// JaCaMo templates
{ include("$jacamo/templates/common-cartago.asl") }
{ include("$jacamo/templates/common-moise.asl") }
{ include("$moise/asl/org-obedient.asl") }
