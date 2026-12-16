using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// F-formation of a conversation: places the participants around its centre, facing it. Two agents stand at
/// their social distance, three at 120 degrees, more on a circle of radius RADIUS.
/// </summary>
public static class FFormation
{
    private const float RADIUS = 2.7f;
    
    
    // Sends every participant to its place in the formation (a dest_<agent> object) and turns it towards the
    // conversation.
    public static void ChangeFormation(GameObject conversationObj)
    {
        if (!ConversationRegistry.TryGetConversationData(conversationObj, out ConversationData conv))
            return;
        Vector3 center = conv.Conversation.transform.position;
        List<string> participants = conv.Participants;
        int count = participants.Count;

        Debug.Log("Participants in the conversation: " + count);

        for (int i = 0; i < count; i++)
        {
            string agentName = participants[i];
            GameObject agentObj = GameObject.Find(agentName);
            AgentAvatar agentScript = agentObj.GetComponent<AgentAvatar>();
            if (agentScript == null) continue;

            Vector3 offset = ComputeOffset(participants, i, count);
            Vector3 targetPosition = center + offset;

            GameObject destination = GetOrCreateDestination(agentName, targetPosition);
            agentScript.MoveAndRotateTowardsTarget(destination, conversationObj.name); 

            float actualDistance = Vector3.Distance(targetPosition, center);
            Debug.Log($"Agent '{agentName}' has to move at distance {actualDistance:F2} " +
                      $"from '{conversationObj.name}', to {targetPosition}");
        }
    }

    // Offset of participant index from the centre.
    private static Vector3 ComputeOffset(List<string> participants, int index, int count)
    {
        float angle;
        if (count == 3)
        {
            angle = index * 120f * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * RADIUS;
        }
        if (count == 2)
        {
            string agentA = participants[0];
            string agentB = participants[1];

            GameObject objA = GameObject.Find(agentA);
            GameObject objB = GameObject.Find(agentB);
            if (objA == null || objB == null) return Vector3.zero;

            var beliefsA = objA.GetComponent<AgentAvatar>()?.AgentBeliefs;
            if (beliefsA == null) return Vector3.zero;

            float distAB = SocialDistance.GetStoppingDistance(agentB, beliefsA);

            Vector3 direction = (objB.transform.position - objA.transform.position).normalized;

            // Return symmetric offset for the agent
            Vector3 offset = direction * (distAB / 2f);
            return (participants[index] == agentA) ? -offset : offset;
        }
        float angleStep = 360f / count;
        angle = index * angleStep * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * RADIUS;
    }

    // Destination object dest_<agent> (tag Artifact, with an AnchorPoint child), moved to position. Also used by
    // QueueFormation: an agent is in one formation at a time, so the two share the object.
    public static GameObject GetOrCreateDestination(string agentName, Vector3 position)
    {
        GameObject dest = GameObject.Find($"dest_{agentName}");
        if (dest == null)
        {
            dest = new GameObject($"dest_{agentName}");
            dest.tag = "Artifact";
            var anchorPoint = new GameObject("AnchorPoint");
            anchorPoint.transform.parent = dest.transform;
        }

        dest.transform.position = position;
        return dest;
    }
    
}
