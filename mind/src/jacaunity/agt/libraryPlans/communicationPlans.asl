/* PREPARE AND SEND MESSAGE TO UNITY */
@define_payload // e.g. message(agentName, messageType, messagePayload)
+!define_payload(MessageType, MessagePayload, ReturnMsg) <-
    .my_name(Name);
    ReturnMsg = message(Name, MessageType, MessagePayload).

@send_message_to_unity // forward message to unity side
+!sendMessageToUnity(Map) <-
    !retrieve_agent_artifact_id(AgentArtifactId);
    focus(AgentArtifactId);
    notifyUnity(Map).