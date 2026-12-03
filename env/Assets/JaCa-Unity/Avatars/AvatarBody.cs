using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// Trigger collider of the body, child of the avatar. Touching a door or passage (DoorVarcoScript) opens it;
/// touching an artifact (tag Artifact, except counters) tells the mind reached(place, artifact) and turns the
/// vision cone off until the avatar leaves it.
/// </summary>
public class AvatarBody : MonoBehaviour
{
    GameObject root;
    AgentAvatarSocial mainAvatarScript;
    string artifactReached = "";

    // The avatar is the parent of the body.
    void Awake()
    {
        root = transform.parent.gameObject;
        mainAvatarScript = root.GetComponent<AgentAvatarSocial>();
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Agent " + root.name + " reached " + other.name);

        // DOORS/PASSAGES: found by their COMPONENT
        DoorVarcoScript door = other.GetComponent<DoorVarcoScript>()
                            ?? other.GetComponentInParent<DoorVarcoScript>();
        if (door != null)
        {
            if (!door.isOpen)
            {
                Debug.Log("[AvatarBody] Touched " + other.name + " (DoorVarcoScript), opening it.");
                door.TryOpen();
            }
            return;
        }
    
        if (!other.gameObject.name.Contains("counter") && (other.gameObject.tag == "Artifact"))
        {
            print("Agent " + root.name + " reached destination " + other.name.FirstCharacterToLower());
            mainAvatarScript.SetBaloonText("Reached destination: " + other.name.FirstCharacterToLower());
            
            mainAvatarScript.SendMessageToJaCaMoBrain(
                UnityJacamoIntegrationUtil.CreateAndConvertJacamoMessageIntoJsonString(
                    "destinationReached", null, "reached_destination", null, other.name.FirstCharacterToLower()
                )
            );
            
            artifactReached = other.name.FirstCharacterToLower();
            mainAvatarScript.EnableDisableVisionCone(false);
        }
    }

    // Leaving the artifact reached turns the vision cone on again.
    private void OnTriggerExit(Collider other)
    {
        if (!artifactReached.Equals("") && other.name.FirstCharacterToLower().Equals(artifactReached)){
            mainAvatarScript.EnableDisableVisionCone(true);
            artifactReached = "";
        }        
    }
}
