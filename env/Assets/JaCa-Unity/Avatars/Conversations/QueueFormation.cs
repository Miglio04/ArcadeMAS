using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Formation of a queue (QueueSocket): the owners of the artifact stand on its seats (the first place of the queue
/// for an artifact with one seat, the use sockets of a game table), and the others wait behind, one place each in
/// the order of the queue, all facing the artifact. As in FFormation, every agent is sent to its place (a
/// dest_&lt;agent&gt; object) and then turned towards the target. The VR user is not moved: the socket only marks
/// the place of the user.
/// </summary>
public static class QueueFormation
{
    // Sends the agents of the queue to their places and turns them towards the artifact. slots gives the slot of
    // every agent (see QueueSocket.SlotPosition); previousSlots the slot of each one before the change, so that the
    // agents that keep their place don't move.
    public static void ChangeFormation(QueueSocket socket, IReadOnlyDictionary<string, int> slots,
                                       IReadOnlyDictionary<string, int> previousSlots)
    {
        foreach (var (agentName, slot) in slots)
        {
            if (agentName == QueueSocket.User) continue; // The user walks alone: the socket marks the place.
            if (previousSlots.TryGetValue(agentName, out int previousSlot) && previousSlot == slot) continue;

            GameObject agentObj = GameObject.Find(agentName);
            AgentAvatar agentScript = agentObj != null ? agentObj.GetComponent<AgentAvatar>() : null;
            if (agentScript == null) continue;

            Vector3 targetPosition = socket.SlotPosition(slot);
            GameObject destination = FFormation.GetOrCreateDestination(agentName, targetPosition);
            socket.KeepOnPlace(agentObj);
            agentScript.MoveAndRotateTowardsTarget(destination, socket.ArtifactName);

            Debug.Log($"Agent '{agentName}' has to move to slot {slot} of the queue of " +
                      $"'{socket.ArtifactName}', to {targetPosition}");
        }
    }
}
