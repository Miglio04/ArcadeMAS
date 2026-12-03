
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
