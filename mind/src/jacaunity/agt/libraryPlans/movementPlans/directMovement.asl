// Direct movement: the body walks straight to the target on the NavMesh. Unity includes this file in
// generatedFiles/direct<Type>.asl for the avatars whose movement model is not TopologicalMovement.
// go_to(Room, Artifact) is the movement entry point of the agents (e.g. player.asl): the agent walks
// to Artifact, or to Room when Artifact is "".

+!go_to(Target, "") <- 
    !!reach_dest(Target);
    .wait({ +reached(place, Target) });
    -movement_in_progress(Target).

+!go_to(_, Artifact) <- 
    !!reach_dest(Artifact);
    .wait({ +reached(place, Artifact) });
    -movement_in_progress(Artifact).

/* START WALKING PLANS: with direct movement the agent walks at random */
@start_walking
+!start_walking : not busy <-
    jacaunity.vesna.walk( random ).

+!start_walking : busy <-
    .print("Agent is doing something else").
