// Plans for what the avatar sees. VesnaAgent turns the "sight" messages of the body into the signal
// seen(Type, Model, Name). Included by genericAgent.asl.

/* PLANS FOR AGENT VISION */
// Agents seen so far.
seen_agent([]).

// An artifact: remembered as seen_artifact(Name, Model).
@artifact_seen_append
+seen(artifact, ArtModel, ArtName)
    <-  .print("The avatar has seen the artifact ", ArtName, " of type ", ArtModel);
        +seen_artifact(ArtName, ArtModel).

// An agent: added to seen_agent and announced with new_agent_seen (used by the conversation plans).
@agent_seen_append
+seen(agent, _, AgentElement)
    : seen_agent(SeenElements)
    <-  .print(["The avatar has seen another agent ", AgentElement]);
        if ( not .member( AgentElement, SeenElements ) ) {
            .concat( SeenElements, [ AgentElement ], UpdatedElements );
            -+seen_agent( UpdatedElements );
        }
        +new_agent_seen(AgentElement).