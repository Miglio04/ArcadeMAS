// Player of the Arcade example: buys tokens at the token machine and plays the arcade cabinets and the game
// tables (foosball, billiards) until the budget runs out, then goes to the door. Beliefs written by Unity
// (PlayerBeliefs): budget, tokens, token_price. Initial goal: play. Unity wraps this file in
// generatedFiles/<movement>Player.asl, which adds the movement plans (go_to).

{ include("libraryAgents/genericAgent.asl") }

name("player").


/* --- Play Logic --- */

// Has tokens and already knows the games: picks one and plays it.
+!play
    : tokens(T) & T > 0 & games(Games) & not games([])
    <- !get_random_game;
        ?chosenGame(Game);
        ?chosenGameRoom(GameRoom);
        !play_at(Game, GameRoom);
        !play.

// There are no games in the scene.
+!play
    : tokens(T) & T > 0 & games([])
    <- .print("No games to play.").

// Has tokens but does not know the games yet: asks the envManager for the nearest cabinets and game tables,
// then plays.
+!play
    : tokens(T) & T > 0
    <- .print("Attempting to play a game...");
        lookupArtifact("envManager", ArtId);
        focus(ArtId);
        !retrieve_nearest_artifacts_by_type("SinglePlayerGame", Cabinets, CabinetRooms);
        !retrieve_nearest_artifacts_by_type("MultiPlayerGame", Tables, TableRooms);
        stopFocus(ArtId);
        .concat(Cabinets, Tables, Games);
        .concat(CabinetRooms, TableRooms, GameRooms);
        +games(Games);
        +gameRooms(GameRooms);
        !play.

// No tokens: buy some.
+!play
    : tokens(T) & T == 0
    <- !buy_tokens.

// Walks to the game, waits for a seat (its turn, at a cabinet) and plays (play_game), then forgets the choice.
+!play_at(Game, GameRoom)
    <- .print("Attempting to play ", Game, "...");
        !go_to(GameRoom, Game);
        .nth(0, Game, Upper); // Get the first character of the string
        .lower_case(Upper, Lower); // Make it lowercase
        .replace(Game, Upper, Lower, NormalizedName); // replace the first character.
        lookupArtifact(NormalizedName, ArtifactId);
        focus(ArtifactId);
        !acquire_access(ArtifactId, NormalizedName);
        !play_game(ArtifactId, NormalizedName);
        stopFocus(ArtifactId);
        -chosenGame(Game);
        -chosenGameRoom(GameRoom);
        -movement_in_progress(_).

// Arcade cabinet (SinglePlayerGameArtifact): plays for 2-5 s with one token, then leaves the cabinet to the
// next in its queue.
+!play_game(ArtifactId, NormalizedName)
    : type("singlePlayerGame")[artifact_id(ArtifactId)] & tokens(T)
    <- .my_name(Me);
        playGame(Me)[artifact_id(ArtifactId)];
        -+tokens(T-1);
        Val = math.floor(2 + math.random((5 - 2) + 1)) * 1000;
        .wait(Val);
        stopGame(Me)[artifact_id(ArtifactId)].

// Game table (MultiPlayerGameArtifact: foosball, billiards): seated, waits until the match has been played or
// cancelled for lack of players. The table frees the seat by itself.
+!play_game(ArtifactId, NormalizedName)
    : type("multiPlayerGame")[artifact_id(ArtifactId)]
    <- .print("Waiting for the other players at ", NormalizedName, "...");
        .wait(match_result(NormalizedName, Result));
        -match_result(NormalizedName, Result);
        !pay_match(Result).

// A match played costs one token, a cancelled one nothing.
+!pay_match(played)
    : tokens(T)
    <- -+tokens(T-1).

+!pay_match(cancelled)
    <- .print("Not enough players: the match is cancelled.").

// Signals of MultiPlayerGameArtifact: the result of the match is kept as a belief for play_game, which may
// start waiting for it later.
+match_started(Table)
    <- .print("The match at ", Table, " started.").

+match_ended(Table)
    <- +match_result(Table, played).

+match_cancelled(Table)
    <- +match_result(Table, cancelled).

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