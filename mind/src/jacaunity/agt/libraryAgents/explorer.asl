// Explorer: the agent that explores the building for the topological movement.
// Its avatar walks through the rooms and Unity sends it the graph as beliefs (node, edge, corridor,
// connector_link, door_dist, new_object). When the exploration is complete, the explorer creates the
// artifacts of doors, open passages, corridors and objects and sends the whole graph to the
// environment manager (setCompleteGraph), which saves it and sets graphReady(true).
// Then it waits for navigation goals chosen in Unity (CheckTarget) and walks there with A* (ComputePath).
// Unity writes it in the .jcm file as libraryAgents/explorer.asl, without movement plans: it has its own.
// It needs the workspace main with the envManager artifact.
{ include("libraryAgents/genericAgent.asl") }
// TEMPORARY: initial goals of the CateMiki example (go_home, buy_coffee, reach_destination)
{ include("examples/catemiki/initialGoalsPlan.asl") }

name("explorer").

!start.

// Initial goal: join the workspace and focus on the envManager.
+!start <-
    !ensure_env_manager;
    .print("[explorer] pronto, ricevo il grafo da Unity...").

+!ensure_env_manager <-
    joinWorkspace("/main/main", _);
    lookupArtifact("envManager", EnvId);
    focus(EnvId);
    +env_manager(EnvId);
    .print("[explorer] envManager agganciato: ", EnvId).

// ── Helper: awaits for the envManager if it's not available yet ───────────
+!get_env(E) : env_manager(E).
+!get_env(E) <-
    .wait({+env_manager(_)}, 10000, _);
    ?env_manager(E).

// ── Unity graph reception ─────────────────────────────────────────────────
// Holds the graph information until exploration_completed is executed.

// The graph beliefs are only printed here; they are read all together at exploration_complete.
+node(Id, Type, Floor, X, Y, Z, CorridorId, PoleLabel, WsPort) <-
    .print("[explorer] nodo: ", Id).

+edge(GoName, From, To, Floor, EdgeType, DoorState, Side, Dir, DistA, DistB, WsPort, IsPhysical) <-
    .print("[explorer] arco: ", GoName, " da ", From, " a ", To).

+connector_link(Id, FloorA, FloorB, Bidirectional, PosAx, PosAy, PosAz, PosBx, PosBy, PosBz) <-
    .print("[explorer] connettore: ", Id, " piano ", FloorA, " <-> ", FloorB).

+door_dist(RoomA, RoomB, Floor, Dist) <-
    true.

// A corridor: its artifact is created with the positions of the two poles.
+corridor(CorridorId, PoleA, PoleB, Floor, WsPort) <-
    .print("[explorer] corridoio: ", CorridorId);
    ?node(PoleA, _, _, X1, Y1, Z1, _, _, _);
    ?node(PoleB, _, _, X2, Y2, Z2, _, _, _);
    makeArtifact(CorridorId, "jacaunity.env.topologicalmovement.artifacts.CorridorArtifact",
                 [CorridorId, WsPort, X1, Y1, Z1, X2, Y2, Z2], _).

// An object found in a room: its artifact is created and focused.
+new_object(ArtifactId, RoomId, ArtifactType, WsPort, X, Y, Z) <-
    .print("[explorer] oggetto: ", ArtifactId);
    makeArtifact(ArtifactId, "jacaunity.env.topologicalmovement.artifacts.RoomObjectArtifact",
                 [ArtifactId, WsPort, RoomId, X, Y, Z], Handle);
    focus(Handle).

// ── Graph completed: stored information is sent in a single batch ─────────
+exploration_complete(BuildingId, _, _, TotalNodes, TotalEdges, _) <-
    .print("[explorer] grafo completo: ", TotalNodes, " nodi, ", TotalEdges, " archi, invio in blocco...");
    !get_env(E);
    // -- Non connector nodes --
    .findall(Id,    node(Id,_,_,_,_,_,_,_,_),    NIds);
    .findall(Type,  node(_,Type,_,_,_,_,_,_,_),  NTypes);
    .findall(Floor, node(_,_,Floor,_,_,_,_,_,_), NFloors);
    .findall(X,     node(_,_,_,X,_,_,_,_,_),     NXs);
    .findall(Y,     node(_,_,_,_,Y,_,_,_,_),     NYs);
    .findall(Z,     node(_,_,_,_,_,Z,_,_,_),     NZs);

    // -- Connector nodes --
    .findall(Id2,          connector_link(Id2,_,_,_,_,_,_,_,_,_),         CIds);
    .findall("Connector",  connector_link(_,_,_,_,_,_,_,_,_,_),           CTypes);
    .findall(FloorA,       connector_link(_,FloorA,_,_,_,_,_,_,_,_),      CFloors);
    .findall(PosAx,        connector_link(_,_,_,_,PosAx,_,_,_,_,_),       CXs);
    .findall(PosAy,        connector_link(_,_,_,_,_,PosAy,_,_,_,_),       CYs);
    .findall(PosAz,        connector_link(_,_,_,_,_,_,PosAz,_,_,_),       CZs);

    .concat(NIds,    CIds,    AllIds);
    .concat(NTypes,  CTypes,  AllTypes);
    .concat(NFloors, CFloors, AllFloors);
    .concat(NXs,     CXs,     AllXs);
    .concat(NYs,     CYs,     AllYs);
    .concat(NZs,     CZs,     AllZs);

    // -- Edges --
    .findall(From,     edge(_,From,_,_,_,_,_,_,_,_,_,_),     EFroms);
    .findall(To,        edge(_,_,To,_,_,_,_,_,_,_,_,_),       ETos);
    .findall(EdgeType,  edge(_,_,_,_,EdgeType,_,_,_,_,_,_,_), ETypes);
    .findall(Dir,       edge(_,_,_,_,_,_,_,Dir,_,_,_,_),      EDirs);
    .findall(DistA,     edge(_,_,_,_,_,_,_,_,DistA,_,_,_),    EDistAs);
    .findall(DistB,     edge(_,_,_,_,_,_,_,_,_,DistB,_,_),    EDistBs);

    // -- Distances between doors --
    .findall(RoomA, door_dist(RoomA,_,_,_), DARooms);
    .findall(RoomB, door_dist(_,RoomB,_,_), DBRooms);
    .findall(Dist,  door_dist(_,_,_,Dist),  DDists);

    // -- Objects --
    .findall(ArtId,  new_object(ArtId,_,_,_,_,_,_),  OArtIds);
    .findall(RoomId, new_object(_,RoomId,_,_,_,_,_), ORoomIds);

    // Door/passage artifacts should exist before the graphReady signal.
    !create_door_artifacts;

    // -- CArtAgO operation to complete and send the graph --
    setCompleteGraph(
        AllIds, AllTypes, AllFloors, AllXs, AllYs, AllZs,
        EFroms, ETos, ETypes, EDirs, EDistAs, EDistBs,
        DARooms, DBRooms, DDists,
        OArtIds, ORoomIds
    )[artifact_id(E)];

    .print("[explorer] grafo inviato correttamente all'envManager");
    !poll_target.


+current_room(Where) : at(Where) <- true.     // ignore if it's already known
+current_room(Where) <-
	.abolish(at(_));
    +at(Where);
    .print("[explorer] posizione iniziale: ", Where).


// ── Target polling from bridge (ai_bridge.py → target.json) ───────────────
+!poll_target <-
    .wait(1500);
    !try_navigate;
    !poll_target.

// A new target from Unity: walk to the room, then to the artifact, if any. CheckTarget fails when
// there is no new target.
+!try_navigate : at(Start) & not navigating <-
    jacaunity.vesna.CheckTarget(Goal, Artifact);
    +navigating;
    .print("[explorer] target: ", Goal);
    !navigate_to(Start, Goal);
    !final_approach(Goal, Artifact);
    -navigating.

// safety guard (i.e. the agent is already navigating)
+!try_navigate <- true.

// If there is no target the agent continues what it was doing
-!try_navigate <- .abolish(navigating).

// If there is no artifact stop the agent when it arrives in the last room
+!final_approach(_, "") <- true.

+!final_approach(Room, Artifact) <-
    !!reach_dest(Artifact);
    -movement_in_progress(Artifact);
    .abolish(at(_));
    +at(Room);
    .print("[explorer] arrivato a ", Artifact, ", stanza corrente: ", Room).


// ── Creates door/passage artifacts ────────────────────────────────────────
// Whether a door is a physical door or an open passage is decided by 
// isPhysical, which arrives directly from a field in the Unity Inspector.
// EdgeType == "Central" is excluded, since the edge is in the corridor
// and it doesn't represent a physical element. The Open/Closed state 
// modifies only the initial state of the door.
+!create_door_artifacts <-
    for( edge(GoName, _, _, _, EdgeType, DoorState, _, Dir, _, _, WsPort, IsPhysical) ) {
        if (not created_opening(GoName) & EdgeType \== "Central") {
            if (IsPhysical) {
                if (DoorState == "Open") { IsOpen = "true" } else { IsOpen = "false" };
                makeArtifact(GoName, "jacaunity.env.artifacts.DoorArtifact",
                             [GoName, WsPort, IsOpen, "false", 0.0, 0.0, 0.0], _);
                +created_opening(GoName)
            } else {
                makeArtifact(GoName, "jacaunity.env.topologicalmovement.artifacts.VarcoArtifact",
                             [GoName, WsPort, 0.0, 0.0, 0.0], _);
                +created_opening(GoName)
            }
        }
    }.

// ── Navigates towards a room using A* ─────────────────────────────────────
+!navigate_to(StartId, GoalId) <-
    .print("[explorer] Calcolo percorso: ", StartId, " → ", GoalId);
    jacaunity.vesna.ComputePath(StartId, GoalId, Path, Cost);
    if (Path == []) {
        .print("[explorer] Nessun percorso trovato da ", StartId, " a ", GoalId)
    } else {
        .print("[explorer] Percorso (", Cost, "m): ", Path);
        Path = [_First | StepsToWalk];   // discards the first node
        !follow_path(StepsToWalk);
        .print("[explorer] Percorso completato.")
    }.


// node mid path
+!follow_path([Next | Rest]) : Rest \== [] <-
    .print("[explorer] -> ", Next);
    !!reach_dest(Next);
    .wait({ +reached(place, Next) });
    -movement_in_progress(Next);
    .abolish(at(_)); +at(Next);
    .print("[explorer] arrivato in: ", Next);
    !follow_path(Rest).

// last node
+!follow_path([Last]) <-
    .print("[explorer] -> ", Last);
    !!reach_dest(Last);
    .wait({ +reached(place, Last) });
    -movement_in_progress(Last);
    .abolish(at(_)); +at(Last);
    .print("[explorer] sei a destinazione: ", Last).

+!follow_path([]).
