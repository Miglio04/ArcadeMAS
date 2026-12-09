// Player of the Arcade example: buys tokens at the token machine and plays the arcade cabinets until
// the budget runs out, then goes to the door. Beliefs written by Unity (PlayerBeliefs): budget, tokens,
// token_price. Initial goal: play. Unity wraps this file in generatedFiles/<movement>Player.asl, which
// adds the movement plans (go_to).

{ include("libraryAgents/genericAgent.asl") }

name("player").


/* --- Play Logic --- */

// Has tokens and already knows the cabinets: picks one, walks there, waits for its turn and plays.
+!play
    : tokens(T) & T > 0 & games(Games) & not games([])
    <- !get_random_game;
        ?chosenGame(Game);
        ?chosenGameRoom(GameRoom);
        .print("Attempting to play ", Game, "...");
        !go_to(GameRoom, Game);
        .nth(0, Game, Upper); // Get the first character of the string
        .lower_case(Upper, Lower); // Make it lowercase
        .replace(Game, Upper, Lower, NormalizedName); // replace the first character.
        lookupArtifact(NormalizedName, ArtifactId);
        focus(ArtifactId);

        .my_name(Me);
        !acquire_access(ArtifactId, NormalizedName);

        playGame(Me)[artifact_id(ArtifactId)];
        -+tokens(T-1);
        Val = math.floor(2 + math.random((5 - 2) + 1)) * 1000;
        .wait(Val);
        stopGame(Me)[artifact_id(ArtifactId)];
        stopFocus(ArtifactId);
        -chosenGame(Game);
        -chosenGameRoom(GameRoom);
        -movement_in_progress(_);
        !play.

// Has tokens but does not know the cabinets yet: asks the envManager for the nearest ones, then plays.
+!play
    : tokens(T) & T > 0
    <- .print("Attempting to play a game...");
        lookupArtifact("envManager", ArtId);
        focus(ArtId);
        !retrieve_nearest_artifacts_by_type("SinglePlayerGame", Games, GameRooms);
        +games(Games);
        +gameRooms(GameRooms);
        !get_random_game;
        ?chosenGame(Game);
        ?chosenGameRoom(GameRoom);
        stopFocus(ArtId);
        !go_to(GameRoom, Game);
        .nth(0, Game, Upper); // Get the first character of the string
        .lower_case(Upper, Lower); // Make it lowercase
        .replace(Game, Upper, Lower, NormalizedName); // replace the first character.
        lookupArtifact(NormalizedName, ArtifactId);
        focus(ArtifactId);

        .my_name(Me);
        !acquire_access(ArtifactId, NormalizedName);

        playGame(Me)[artifact_id(ArtifactId)];
        -+tokens(T-1);
        Val = math.floor(2 + math.random((5 - 2) + 1)) * 1000;
        .wait(Val);
        stopGame(Me)[artifact_id(ArtifactId)];
        stopFocus(ArtifactId);
        -chosenGame(Game);
        -chosenGameRoom(GameRoom);
        -movement_in_progress(_);
        !play.

// No tokens: buy some.
+!play
    : tokens(T) & T == 0
    <- !buy_tokens.

/* --- Buy Tokens Logic --- */

// Answer of the envManager, printed.
+artifact_names(Names, Rooms)
   <- .print("Names: ", Names, " Rooms: ", Rooms).

// Enough budget: goes to the nearest token machine, waits for its turn, adds 1-4 tokens (as many as it can
// afford) and pays.
+!buy_tokens
    : budget(B) & token_price(TokenPrice) & B >= TokenPrice
    <- .print("Attempting to buy tokens...");
        lookupArtifact("envManager", ArtId);
        focus(ArtId);
        !retrieve_nearest_artifacts_by_type("TokenMachine", Artifacts, ArtRooms);
        Artifacts = [Game | _];
        ArtRooms = [GameRoom | _];
        stopFocus(ArtId);
        .print("Found TokenMachine");
        !go_to(GameRoom, Game);
        .nth(0, Game, Upper); // Get the first character of the string
        .lower_case(Upper, Lower); // Make it lowercase
        .replace(Game, Upper, Lower, NormalizedName); 
        lookupArtifact(NormalizedName, ArtifactId);
        focus(ArtifactId);

        .my_name(Me);
        !acquire_access(ArtifactId, NormalizedName);

        Qty = math.floor(1 + math.random((4 - 1) + 1));
        MaxAffordable = math.floor(B / TokenPrice);
        if (Qty > MaxAffordable) {
            PurchasedQty = MaxAffordable;
        } else {
            PurchasedQty = Qty;
        }
        !increment_tokens_times(PurchasedQty, ArtifactId);
        Val = math.floor(1 + math.random((3 - 1) + 1)) * 1000;
        .wait(Val);
        pay(Me)[artifact_id(ArtifactId)];
        -+tokens(PurchasedQty);
        TotalCost = PurchasedQty * TokenPrice;
        -+budget(B - TotalCost);
        .print("Tokens purchased successfully! Bought ", PurchasedQty, " tokens.");
        stopFocus(ArtifactId);
        -movement_in_progress(_);
        !play.

// Budget finished: goes to the nearest door.
+!buy_tokens
    : budget(B) & token_price(TokenPrice) & B < TokenPrice
    <- .print("Not enough budget to buy tokens. Please check your budget and try again.");
        lookupArtifact("envManager", ArtId);
        focus(ArtId);
        !retrieve_nearest_artifacts_by_type("Door", Artifacts, ArtRooms);
        Artifacts = [Door | _];
        ArtRooms = [DoorRoom | _];
        stopFocus(ArtId);
        !go_to(DoorRoom, Door).

/* --- Auxiliary plans --- */

// Presses incrementTokens N times.
+!increment_tokens_times(0, ArtifactId)
    <- true.

+!increment_tokens_times(N, ArtifactId)
    : N > 0 & budget(B) & token_price(TokenPrice) & B >= TokenPrice * N
    <- .my_name(Me);
        incrementTokens(Me)[artifact_id(ArtifactId)];
        .wait(700);
        N1 = N - 1;
        !increment_tokens_times(N1, ArtifactId).

// Picks a random cabinet (and its room, when the rooms are known).
+!get_random_game
    : games(Games) & not games([]) & gameRooms([])
    <- .shuffle(Games, ShuffledGames);
        .nth(0, ShuffledGames, Game);
        +chosenGame(Game).

+!get_random_game
    : games(Games) & not games([]) & gameRooms(GameRooms) & not gameRooms([])
    <- .length(Games, Len);
       .findall(I, .range(I, 0, Len-1), Indices);
       .shuffle(Indices, Shuffled);
       .nth(0, Shuffled, I);
       .nth(I, Games, Game);
       .nth(I, GameRooms, GameRoom);
       +chosenGame(Game);
       +chosenGameRoom(GameRoom).

// JaCaMo templates
{ include("$jacamo/templates/common-cartago.asl") }
{ include("$jacamo/templates/common-moise.asl") }
{ include("$moise/asl/org-obedient.asl") }