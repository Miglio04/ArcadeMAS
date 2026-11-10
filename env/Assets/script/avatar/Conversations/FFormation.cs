using System;
using System.Collections.Generic;
using UnityEngine;

public static class FFormation
{
    private const float RADIUS = 2.7f;
    
    
    public static void ChangeFormation(string conversationName)
    {
        if (!ConversationRegistry.ConversationExists(conversationName)) return;

        var conv = ConversationRegistry.GetConversationData(conversationName);
        Vector3 center = ConversationRegistry.GetObjectPosition(conversationName);
        List<string> participants = conv.Participants;
        int count = participants.Count;

        Debug.Log("Partecipanti alla conversazione: " + count);

        for (int i = 0; i < count; i++)
        {
            string agentName = participants[i];
            GameObject agentObj = GameObject.Find(agentName);
            AgentAvatar agentScript = agentObj.GetComponent<AgentAvatar>();
            if (agentScript == null) continue;

            Vector3 offset = ComputeOffset(participants, i, count);
            Vector3 targetPosition = center + offset;

            GameObject destination = GetOrCreateDestination(agentName, targetPosition);
            agentScript.ShortlyMoveAndRotateTowardsTarget(destination, conversationName); 

            float actualDistance = Vector3.Distance(targetPosition, center);
            Debug.Log($"Agente '{agentName}' deve muoversi a distanza {actualDistance:F2} " +
                      $"da '{conversationName}', verso {targetPosition}");
        }
    }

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

    private static GameObject GetOrCreateDestination(string agentName, Vector3 position)
    {
        GameObject dest = GameObject.Find($"dest_{agentName}");
        if (dest == null)
        {
            dest = new GameObject($"dest_{agentName}");
            dest.tag = "Artifact";
        }

        dest.transform.position = position;
        return dest;
    }
    
}
