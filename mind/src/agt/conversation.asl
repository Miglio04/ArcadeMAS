+!evaluate_if_friend( Ag )
    :   is_friend( Ag ) //& not talking_to( _ )
    <-  .print( "It is a friend " );
        vesna.stop;
        vesna.rotate( Ag );
        +met_new_friend( Ag ).

// Added acquaintances plan
+!evaluate_if_friend( Ag )
    :   is_neutral( Ag ) //& not talking_to( _ )
    <-  .print( "It is a neutral " );
        vesna.stop;
        vesna.rotate( Ag );
        +met_new_friend( Ag ).

+!evaluate_if_friend( Ag )
    <-  .print( "It is not a friend" ).

