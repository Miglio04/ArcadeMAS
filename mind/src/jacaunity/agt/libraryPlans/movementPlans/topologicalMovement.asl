// Topological movement: the agent moves from room to room along the shortest path on the graph of the
// building, computed by the environment manager (computePath). Unity includes this file in
// generatedFiles/topological<Type>.asl for the avatars with TopologicalMovement.
// It needs the workspace main with the envManager, a graph (sent by the explorer or declared in the
// scene: graphReady(true)) and the belief name(N) of the agent.

/* START-UP: join the envManager, wait for the graph and for the initial room */

!start.

+!start <-
    .wait(2000);
    .print("[vesna] started, looking for the envManager...");
    !ensure_env_manager;
    .print("[vesna] waiting for the graph...");
    !wait_graph_ready;
    .print("[vesna] waiting for the initial position...");
    .wait({+current_room(_)}, 60000, _);
    ?current_room(Start);
    .print("[vesna] initial position: ", Start).

// Waits up to two minutes for graphReady(true).
+!wait_graph_ready : graphReady(true).
+!wait_graph_ready <-
    .wait({+graphReady(true)}, 120000, _).


// If the agent is already moving, ignore the instruction
+!go_to(Target, _) : movement_in_progress(ActualDest) <-
    .print("[vesna] Command ignored: already moving towards ", ActualDest).

// valid instruction: navigate towards the room, then (if the agent has to
// move towards an artifact) get near the object.
+!go_to(Target, Artifact) : at(Start) & env_manager(EnvId) <-
    .print("[vesna] from ", Start, " towards ", Target);
    computePath(Start, Target, ResolvedGoal, Path, Cost)[artifact_id(EnvId)];
    if (Path == []) {
        if (not path_attempts(_)) { +path_attempts(0) };
        ?path_attempts(N);
        if (N >= 15) {
            -path_attempts(_);
            .print("[vesna] ERROR: no path towards ", Target, " after ", N, " attempts");
        } else {
            M = N + 1; -+path_attempts(M);
            .wait(1000);
            !go_to(Target, Artifact);
        };
    } else {
        -path_attempts(_);                   // reset in case of success
        .print("[vesna] path towards ", ResolvedGoal, " (", Cost, "m): ", Path);
        Path = [_First|StepsToWalk];
        !follow_path(StepsToWalk);
        .print("[vesna] arrived in room: ", Target);
        !final_approach(Target, Artifact);
    }.

+!go_to(Target, Arts) <-
    .findall(S, at(S), Ats);
    .findall(E, env_manager(E), Envs);
    .findall(G, graphReady(G), Graph);
    .findall(C, current_room(C), Cur);
    .print("[vesna] go_to ", Target, " blocked. at=", Ats, " env_manager=", Envs,
           " graphReady=", Graph, " current_room=", Cur);
    .wait(1000);
    !go_to(Target, Arts).


// Initial room, sent by the body: at(Room) is the room where the agent is.
+current_room(_) : at(_) <- true.
+current_room(Where) <-
    +at(Where);
    .print("[vesna] initial position: ", Where).

// Topological agents do not walk at random: start_walking does nothing
+!start_walking <- true.

// Joins the workspace main and focuses on the envManager; tries again until it succeeds.
+!ensure_env_manager <-
	joinWorkspace("/main/main", _);
    lookupArtifact("envManager", EnvId);
    focus(EnvId);
    +env_manager(EnvId);
    ?name(N);
    .print("[", N, "] envManager found: ", EnvId).

-!ensure_env_manager <-
    ?name(N);
    .print("[", N, "] ensure_env_manager failed, retrying...");
    .wait(500);
    !ensure_env_manager.

/* FINAL APPROACH: from the room to the artifact */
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
    .print("[", N, "] arrived at ", Artifact, ", current room: ", Room).


// intermediate node
+!follow_path([Next | Rest]) : Rest \== [] <-
    ?name(N);
    .print("[", N, "] -> ", Next);
    !reach_dest(Next);
    .wait({ +reached(place, Next) });
    -movement_in_progress(Next);
    .abolish(at(_)); +at(Next);
    .print("[", N, "] arrived in: ", Next);
    !follow_path(Rest).

// last node
+!follow_path([Last]) <-
    ?name(N);
    .print("[", N, "] -> ", Last);
    !reach_dest(Last);
    .wait({ +reached(place, Last) });
    -movement_in_progress(Last);
    .abolish(at(_)); +at(Last);
    .print("[", N, "] destination reached. Path completed").
+!follow_path([]).