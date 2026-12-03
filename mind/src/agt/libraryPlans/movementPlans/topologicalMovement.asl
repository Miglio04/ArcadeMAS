// ── Main goal: move towards the Target ─────────────────────────────────────

!start.

+!start <-
    .wait(2000);
    .print("[vesna] avviata, aggancio envManager...");
    !ensure_env_manager;
    .print("[vesna] attendo grafo pronto...");
    !wait_graph_ready;
    .print("[vesna] attendo posizione iniziale...");
    .wait({+current_room(_)}, 60000, _);
    ?current_room(Start);
    .print("[vesna] posizione iniziale: ", Start).

+!wait_graph_ready : graphReady(true).
+!wait_graph_ready <-
    .wait({+graphReady(true)}, 120000, _).


// If the agent is already moving, ignore the instruction
+!go_to(Target, _) : movement_in_progress(ActualDest) <-
    .print("[vesna] Comando ignorato: movimento in corso verso ", ActualDest).

// valid instruction: navigate towards the room, then (if the agent has to
// move towards an artifact) get near the object.
+!go_to(Target, Artifact) : at(Start) & env_manager(EnvId) <-
    .print("[vesna] da ", Start, " verso ", Target);
    computePath(Start, Target, ResolvedGoal, Path, Cost)[artifact_id(EnvId)];
    if (Path == []) {
        if (not path_attempts(_)) { +path_attempts(0) };
        ?path_attempts(N);
        if (N >= 15) {
            -path_attempts(_);
            .print("[vesna] ERRORE: nessun percorso verso ", Target, " dopo ", N, " tentativi");
        } else {
            M = N + 1; -+path_attempts(M);
            .wait(1000);
            !go_to(Target, Artifact);
        };
    } else {
        -path_attempts(_);                   // reset in case of success
        .print("[vesna] percorso verso ", ResolvedGoal, " (", Cost, "m): ", Path);
        Path = [_First|StepsToWalk];
        !follow_path(StepsToWalk);
        .print("[vesna] arrivata alla stanza: ", Target);
        !final_approach(Target, Artifact);
    }.

+!go_to(Target, Arts) <-
    .print("[vesna] posizione non nota o envManager non pronto, attendo... \n Target: ", Target);
    .wait(1000);
    !go_to(Target, Arts).


+current_room(_) : at(_) <- true.
+current_room(Where) <-
    +at(Where);
    .print("[vesna] posizione iniziale: ", Where).

// Overwrites the plan for random walk
+!start_walking <- true.

+!ensure_env_manager <-
	joinWorkspace("/main/main", _);
    lookupArtifact("envManager", EnvId);
    focus(EnvId);
    +env_manager(EnvId);
    ?name(N);
    .print("[", N, "] envManager agganciato: ", EnvId).

-!ensure_env_manager <-
    ?name(N);
    .print("[", N, "] ensure_env_manager fallito, ritento...");
    .wait(500);
    !ensure_env_manager.

// ── Object approach ───────────────────────
// if the target is a room, the agent doesn't look for an object and stops
+!final_approach(_, "") <- true.

// If the target is an artifact, the agent looks for the object via its ID.
// fire-and-forget: this approach doesn't expect +reached(place, Artifact).
+!final_approach(Room, Artifact) <-
    !reach_dest(Artifact);
    -movement_in_progress(Artifact);
    .abolish(at(_));
    +at(Room);
    ?name(N);
    .print("[", N, "] arrivato a ", Artifact, ", stanza corrente: ", Room).


// intermediate node
+!follow_path([Next | Rest]) : Rest \== [] <-
    ?name(N);
    .print("[", N, "] -> ", Next);
    !reach_dest(Next);
    .wait({ +reached(place, Next) });
    -movement_in_progress(Next);
    .abolish(at(_)); +at(Next);
    .print("[", N, "] arrivato in: ", Next);
    !follow_path(Rest).

// last node
+!follow_path([Last]) <-
    ?name(N);
    .print("[", N, "] -> ", Last);
    !reach_dest(Last);
    .wait({ +reached(place, Last) });
    -movement_in_progress(Last);
    .abolish(at(_)); +at(Last);
    .print("[", N, "] sei a destinazione. Percorso completato").
+!follow_path([]).