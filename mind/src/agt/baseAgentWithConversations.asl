{ include("libraryPlans.asl") }
{ include("initialGoalsPlan.asl") }

is_friend( Name ) :- friends( Friends ) & .member( Name, Friends ).
is_neutral( Name ) :- neutrals( Neutrals ) & .member( Name, Neutrals ). //AGGIUNTA


+new_agent_seen(AgentElement) <-
    !evaluate_if_friend(AgentElement);
    -new_agent_seen(AgentElement).

+met_new_friend(AgentElement) <-
    !start_conversation(AgentElement);
    -met_new_friend(AgentElement).