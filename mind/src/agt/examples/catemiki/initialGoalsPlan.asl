// Initial goals of the CateMiki agents, chosen in Unity (Goals of the avatar): go_home, buy_coffee,
// call_parents. Also reach_destination (stop the random walk, then walk to an artifact) and
// update_balloon_message. Included by shopper.asl, grabber.asl and, for now, explorer.asl.

/* GOALS AGENTS MIGHT HAVE AT STARTUP */

// Walks to the nearest skyscraper, then walks at random again.
@go_home
+!go_home : true <-
    -+actual_intention(go_home);
    .print("Agent wants to go home");
    !retrieve_nearest_artifacts_by_type("SkyScraper", Artifacts, _);
    Artifacts = [First | Rest];
    !reach_destination(First);
    .print("Waiting for reached_destination for ", First);
    .wait( { + reached(place, Dest) });
    .print("Received reached_destination for ", Dest);
    .wait(1000);
    !start_walking;
    +actual_intention(start_walking);
    -movement_in_progress(_).

// agent doesn't know where the bar is so waits for knowledge
@buy_coffee_wait_discovering_how_to_do
+!buy_coffee : not seen_artifact(_, bar) <-
    .print("Agent doesn't know how to buy coffee yet");
    .wait("+seen_artifact(_, bar)");
    !buy_coffee.

@buy_coffee
+!buy_coffee
    : seen_artifact(ArtifactName, bar) & not talking_to(_) 
    <-  -+actual_intention(buy_coffee);
        +busy;
        !update_balloon_message("Agents knows how to buy coffee");
        .wait(2000);
        .print("Agent wants to buy a coffee");
        !reach_destination(ArtifactName);
        .print("Waiting for reached_destination for ", ArtifactName);
        .wait( { +reached( place, Dest) } );
        .print("Received reached_destination for ", Dest);
        lookupArtifact(ArtifactName, ArtifactId);
        focus(ArtifactId);
        .wait(1000);
        !joinQueue(ArtifactName, ArtifactId);
        .wait("+can_proceed"); // wait for my turn
        !check_item_and_buy(ArtifactName, espresso, 1); // buy item
        .wait(1000);
        -+actual_intention(start_walking);
        -busy;
        !start_walking;
        -movement_in_progress(_).

@buy_coffee_wait_conversation_finish
+!buy_coffee : seen_artifact(ArtifactName, bar) & talking_to(_) <-
    .wait("-talking_to(_)");
    !buy_coffee.

// Already moving: wait, then go.
+!reach_destination(ArtifactName) : movement_in_progress(OldArtifact) <-
    .print("Already moving to another artifact ", OldArtifact);
    .wait("-movement_in_progress(OldArtifact)");
    !reach_destination(ArtifactName).

// Stops the random walk and walks to the artifact.
+!reach_destination(ArtifactName) : not movement_in_progress(_) <-
    +movement_in_progress(ArtifactName);
    // Stop the agent from random walk
    // // !define_payload("stopAgent", ArtifactName, ReturnMsg);
    // // !sendMessageToUnity(ReturnMsg);
    jacaunity.vesna.stop;
    .wait(1000);
    // Reach specific destination
    // // !define_payload("reachDestination", ArtifactName, ReturnMsg1);
    // // !sendMessageToUnity(ReturnMsg1).
    jacaunity.vesna.walk( ArtifactName ).

// Pretends to phone the parents (prints only).
@call
+!call : true <-
    .wait(2000);
    .print("Calling....");
    .wait(2000);
    .print("Hi mum!");
    .wait(3000);
    .print("Hi dad!").
    //!call.

@call_parents
+!call_parents : true <-
    !!call.

// TEMPORARY: from the old libraryPlans.asl, used by buy_coffee. Shows Content in the avatar's balloon.
@update_balloon_message
+!update_balloon_message(Content) <-
    jacaunity.vesna.says( Content ).