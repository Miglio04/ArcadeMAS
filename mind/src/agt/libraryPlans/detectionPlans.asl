/* PLANS FOR AGENT VISION */
seen_agent([]).

@artifact_seen_append
+seen(artifact, ArtModel, ArtName)
    <-  .print("The avatar has seen the artifact ", ArtName, " of type ", ArtModel);
        +seen_artifact(ArtName, ArtModel).

@agent_seen_append
+seen(agent, _, AgentElement)
    : seen_agent(SeenElements)
    <-  .print(["The avatar has seen another agent ", AgentElement]);
        if ( not .member( AgentElement, SeenElements ) ) {
            .concat( SeenElements, [ AgentElement ], UpdatedElements );
            -+seen_agent( UpdatedElements );
        }
        +new_agent_seen(AgentElement).