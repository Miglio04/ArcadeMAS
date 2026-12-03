/* REACH DESTINATION PLANS */
@reach_dest_wait_previous_dest
+!reach_dest(DestToReach) 
    : movement_in_progress(ActualDest) 
    <-  .print("Agent wants to move to ", DestToReach, " but is already moving towards another destination ", ActualDest);
        .wait( { -movement_in_progress(ActualDest) });
        .print("Agent has finished moving to ", ActualDest, " and will now move to ", DestToReach);
        !reach_dest(DestToReach).

+!reach_dest(DestToReach)
    : not movement_in_progress(_)
    <-  +movement_in_progress(DestToReach);
        .print("Go to the ", DestToReach);
        vesna.walk( DestToReach );
        .wait( { +reached( place, DestToReach) } );
        .print("Destination reached ", DestToReach).

/* START WALKING PLANS */
@start_walking
+!start_walking : not busy <-
    vesna.walk( random ).

+!start_walking : busy <-
    .print("Agent is doing something else").