using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Formation of a queue (QueueSocket): the owner of the artifact stands on the first place, in front of it, and
/// the others wait behind it, one place each in the order of the queue, all facing the artifact. As in FFormation,
/// every agent is sent to its place (a dest_&lt;agent&gt; object) and then turned towards the target. The VR user
/// is not moved: the socket only marks the place of the user.
/// </summary>
public static class QueueFormation
{
    // Sends the agents of the queue to their places and turns them towards the artifact. participants is the
    // owner (if any) followed by the wait list; previousPlaces is the place of each one before the change, so that
    // the agents that keep their place don't move.
    public static void ChangeFormation(QueueSocket socket, IList<string> participants,
                                       IDictionary<string, int> previousPlaces)
    {
        for (int i = 0; i < participants.Count; i++)
        {
            string agentName = participants[i];
            if (agentName == QueueSocket.User) continue; // The user walks alone: the socket marks the place.
            if (previousPlaces.TryGetValue(agentName, out int previousPlace) && previousPlace == i) continue;

            GameObject agentObj = GameObject.Find(agentName);
            AgentAvatar agentScript = agentObj != null ? agentObj.GetComponent<AgentAvatar>() : null;
            if (agentScript == null) continue;

            Vector3 targetPosition = socket.PlacePosition(i);
            GameObject destination = FFormation.GetOrCreateDestination(agentName, targetPosition);
            socket.KeepOnPlace(agentObj);
            agentScript.MoveAndRotateTowardsTarget(destination, socket.ArtifactName);

            Debug.Log($"Agent '{agentName}' has to move to place {i} of the queue of " +
                      $"'{socket.ArtifactName}', to {targetPosition}");
        }
    }
}
