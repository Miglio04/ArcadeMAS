using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Trigger of the vision cone made by AddVisionCone. An artifact (tag Artifact) or an agent (layer Agent)
/// entering the cone is shown in the balloon and sent to the mind as artifactSeen or agentSeen, through the
/// AgentAvatarWithEyesAndVoice of the avatar (two levels up).
/// </summary>
public class ConeCollider : MonoBehaviour
{

    // Unused.
    private NavMeshAgent agent;
    bool reachedArtifact = false;
    GameObject root;
    // Any avatar with eyes (Shopper, Player, ...): it has the balloon and the channel to JaCaMo
    AgentAvatarWithEyesAndVoice mainAvatarScript;

    private void Awake()
    {
        // Retrieve the root gameobject that represent the avatar
        root = transform.parent.transform.parent.gameObject;
        // Avatar with the balloon and the channel to the mind
        mainAvatarScript = root.GetComponent<AgentAvatarWithEyesAndVoice>();

    }

    // Something entered the cone: artifacts and agents are reported, the rest is ignored.
    void OnTriggerEnter(Collider other)
    {

        if (mainAvatarScript == null) return;
        GameObject obj = other.gameObject;
        Debug.Log($"OnTriggerEnter: {obj.name}, tag: {obj.tag}");
        if (obj.CompareTag("Artifact"))
        {
            Debug.Log("Agent " + root.name + " has seen the artifact " + other.name);
            mainAvatarScript.SetBaloonText("Artifact seen: " + other.name.FirstCharacterToLower());
            // Prepare artifact info to send
            ArtifactInfo artifactInfo = new ArtifactInfo
            {
                ArtifactName = other.name,
                ArtifactType = RetrieveArtifactType(obj),                
            };

            mainAvatarScript.SendMessageToJaCaMoBrain(UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString("eyes", null,
                "artifactSeen", null, artifactInfo));
        }
        else if (obj.layer == LayerMask.NameToLayer("Agent"))
        {
            Debug.Log("Agent " + root.name + " has met another avatar: " + obj.transform.parent.name);
            mainAvatarScript.SetBaloonText("Agent seen: " + obj.transform.parent.name);
            mainAvatarScript.SendMessageToJaCaMoBrain(UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString("eyes", null,
                "agentSeen", null, obj.transform.parent.name));
        }
    }

    // Artifact Type of the object, in lower case.
    private static string RetrieveArtifactType(GameObject other)
    {
        // Get artifact type 
        var artifactType = other.GetComponent<Artifact>().ArtifactType;
        
        return artifactType.ToString().ToLower();
    }
}
