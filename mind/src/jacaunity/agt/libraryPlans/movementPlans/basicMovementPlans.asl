// Movement plans shared by every movement model. reach_dest(Dest) sends the body to Dest and waits
// for reached(place, Dest); movement_in_progress(Dest) holds while the agent moves and is removed by the
// movement files. Included by genericAgent.asl.

/* REACH DESTINATION PLANS */
// Already moving: wait for the current movement to end, then go.
@reach_dest_wait_previous_dest
+!reach_dest(DestToReach) 
    : movement_in_progress(ActualDest) 
    <-  .print("Agent wants to move to ", DestToReach, " but is already moving towards another destination ", ActualDest);
        .wait( { -movement_in_progress(ActualDest) });
        .print("Agent has finished moving to ", ActualDest, " and will now move to ", DestToReach);
        !reach_dest(DestToReach).

// Not moving: walk to Dest and wait until the body reaches it.
+!reach_dest(DestToReach)
    : not movement_in_progress(_)
    <-  +movement_in_progress(DestToReach);
        .print("Go to the ", DestToReach);
        jacaunity.vesna.walk( DestToReach );
        .wait( { +reached( place, DestToReach) } );
        .print("Destination reached ", DestToReach).
