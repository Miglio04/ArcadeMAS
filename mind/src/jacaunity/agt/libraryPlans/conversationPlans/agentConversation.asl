{ include( "conversation_data.asl" ) }

is_friend( Name ) :- friends( Friends ) & .member( Name, Friends ).
is_neutral( Name ) :- neutrals( Neutrals ) & .member( Name, Neutrals ). //AGGIUNTA

@agent_not_busy_start_conversation
+!stop_and_talk[source(Friend)]
    : not busy <- 
    -+actual_intention(talk);
    jacaunity.vesna.walk(Friend).
    
+!start_conversation( Friend )
    <-  .send(Friend, askAll, talking_to(_), A);
        for( .member(T, A ) ) {
            +T;
            .print(Friend, " is ", T);
        }
        !join_conversation( Friend );
        !talk("Hello").

+!join_conversation( Friend )
    :   not talking_to( _ )[ source( Friend ) ]
    <-  .my_name(Me);
        +conversation([Me, Friend]);
        .send(Friend, signal, conversation_update( [Me, Friend]));
        +talking_to(Friend);
        -+actual_intention(talk);
        .print("Starting conversation with: ", Friend );
        jacaunity.vesna.says(Friend, "Heiiii!", happiness);
        .send(Friend, achieve, stop_and_talk).

+!join_conversation(Friend) 
    :   .count( talking_to( _ )[source( Friend)], N ) & N > 2
    <-  .print("Conversation full (", N, " agents), cannot join");
        !walk_and_not_talk.

+!join_conversation( Friend )
    <-  jacaunity.vesna.walk(Friend);
        .my_name(Me);
        .send( Friend, askOne, conversation( _ ), conversation( AgList ));
        .union(AgList, [Me], NewAgList);
        +conversation(NewAgList);
        for( .member( Ag, AgList ) ) {
            +talking_to( Ag );
        }
        -+actual_intention(talk);
        .send(AgList, signal, conversation_update(NewAgList));
        .print("I successfully joined conversation with ", Friend, " we are ", NewAgList ).

+!talk( Msg )
    :   conversation( AgList )
    <-  .wait(10000);
        .my_name( Me );
        .delete( Me, AgList, Others );
        .print("Others in TALK: ", Others);
        .send( Others, signal, msg( Msg ) );
        .print( "CONVERSATION ", Msg ).

-!talk( _ )
    <-  .print( "You cannot talk if you are not inside a conversation..." ).


+!walk_and_not_talk
    <-   .findall(talking_to(_)[source(_)], talking_to(_)[source(_)], L);
        for(.member(talking_to(X)[source(Y)], L)) {
            -talking_to(X)[source(Y)];
        }
        .wait(2000);
        -+actual_intention(start_walking);
        !start_walking.

+conversation_update( AgList )[source(Sender)]
    :   conversation( _ ) 
    <-  -+conversation( AgList );
        +talking_to( Sender );
        .print("Conversation aggiornata: ", AgList ).

+conversation_update( AgList )[source(Sender)] 
    <-  +conversation( AgList );
        .my_name( Me );
        .delete( Me, AgList, AgOthers);
        .print( "Conversazione creata", AgList );
        for (.member( Ag, AgOthers ) ) {
            +talking_to( Ag );
        }.

+msg( Content )[source(Friend)]
    :   conversation( AgList ) & ans( Content, Mood , Answer ) 
    <-  .my_name( Me );
        jacaunity.vesna.says( Me, Answer, Mood );
        .print( "CONVERSATION (Answer to ", Friend, ") ", Answer );
        .delete(Me, AgList, Others);
        if (Answer == "Bye") {
            .send( self, signal, exit_conversation);
        } else {
            !talk( Answer );  
        };
        .send(Others, signal, msg( Answer ) ).

@[atomic]
+exit_conversation
    :   conversation( AgList )
    <-  .print( "Scambio le informazioni" );
        -conversation(_);
        .findall( talking_to(_)[source(_)], talking_to(_)[source(_)], L );
        for( .member(talking_to(X)[source(Y)], L ) ) {
            -talking_to(X)[source(Y)];
        }
        .my_name( Me );
        .delete( Me, AgList, Others );
        .findall(seen_artifact(_, _), seen_artifact(_, _), Artifacts);
        .send( Others, tell, Artifacts );
        .send( Others, signal, leaving);
        -+actual_intention( start_walking );
        !start_walking.

@[atomic]
+leaving[source(Ag)]
    :   conversation( AgList )
    <-  .delete( Ag, AgList, NewAgList );
        -+conversation( NewAgList ).

+!evaluate_if_friend( Ag )
    :   is_friend( Ag )
    <-  .print( "It is a friend " );
        jacaunity.vesna.stop;
        jacaunity.vesna.rotate( Ag );
        +met_new_friend( Ag ).

+!evaluate_if_friend( Ag )
    :   is_neutral( Ag )
    <-  .print( "It is a neutral " );
        jacaunity.vesna.stop;
        jacaunity.vesna.rotate( Ag );
        +met_new_friend( Ag ).

+!evaluate_if_friend( Ag )
    <-  .print( "It is not a friend" ).

+new_agent_seen(AgentElement) <-
    !evaluate_if_friend(AgentElement);
    -new_agent_seen(AgentElement).

+met_new_friend(AgentElement) <-
    !start_conversation(AgentElement);
    -met_new_friend(AgentElement).

