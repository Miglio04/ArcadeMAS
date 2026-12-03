using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tells the mind of this agent where its body is, for topological movement: the current room (current_room,
/// from LocalizationTest) and the arrival at a node or an object (reached_destination, from
/// TopologicalMovement). It has nothing to do with the graph, which BeliefTransmitter sends. Messages go
/// through avatar.SendMessageToJaCaMoBrain, on the channel of this agent only, so the receiver is null. It
/// goes on the explorer and on the agents with TopologicalMovement, next to AgentAvatar and NavMeshAgent.
/// </summary>
public class AgentJacamoBridge : MonoBehaviour
{
    [Tooltip("Nome dell'agente Jason di QUESTO body (come nel .jcm / nel log della MAS Console). " +
             "Es: \"vesna_agent\" per il navigatore, \"explorer\" per l'esploratore.")]
    public string jacamoReceiver = "vesna_agent";

    private AgentAvatar avatar;

    private string _lastArrivedNode = null;
    public string LastArrivedNode => _lastArrivedNode;

    // The avatar of this agent sends the messages.
    void Awake()
    {
        avatar = GetComponent<AgentAvatar>();
        if (avatar == null)
            Debug.LogError("[AgentJacamoBridge] Nessun AgentAvatar sul GameObject.");
    }

    // Arrival at a node: reached(place, Node) in the mind, then current_room(Node).
    public void SendMovementCompleted(string targetNode)
    {
        _lastArrivedNode = targetNode;

        avatar?.SendMessageToJaCaMoBrain(
            UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString(
                "destinationReached", null, "reached_destination", null, targetNode));

        SendCurrentRoom(targetNode);
    }

    // Current room: current_room(Room) in the mind. After an arrival the node reached wins over roomId.
    public void SendCurrentRoom(string roomId)
    {
        string toSend = _lastArrivedNode ?? roomId;

        var msg = new BeliefMessage
        {
            beliefType = "current_room",
            payload = new Dictionary<string, object> { { "roomId", toSend } }
        };

        string json = Newtonsoft.Json.JsonConvert.SerializeObject(msg);
        string fullMsg = UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString(
            msg.beliefType, null, null, null, json);

        avatar?.SendMessageToJaCaMoBrain(fullMsg);
        Debug.Log($"[AgentJacamoBridge] current_room inviata: {toSend}");
    }
    // Arrival at an OBJECT: reached(place, Label), WITHOUT changing current_room.
    public void SendObjectReached(string label)
    {
        avatar?.SendMessageToJaCaMoBrain(
            UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString(
                "destinationReached", null, "reached_destination", null, label));
    }

    [System.Serializable]
    // Payload of a belief message: {beliefType, payload}.
    private class BeliefMessage
    {
        public string beliefType;
        public Dictionary<string, object> payload;
    }
}