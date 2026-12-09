using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Adds the vision cone of an avatar at start: loads the cone model of the chosen field of view from
/// Resources/FOVModels, places it on the anchorVisionCone child as a convex trigger, and adds ConeCollider to
/// it.
/// </summary>
public class AddVisionCone : MonoBehaviour
{
    // Field of view of the cone.
    public FOVEnum fovSize;
    private GameObject visionCone;
    private GameObject anchorVisionCone;

    // Cone model and anchor of the avatar.
    private void Awake()
    {
        visionCone = Resources.Load<GameObject>($"FOVModels/{fovSize.ToString()}");
        // Anchor of the avatar the cone is attached to
        anchorVisionCone = transform.Find("anchorVisionCone").gameObject;
    }

    // Creates the cone under the anchor, with a trigger MeshCollider and ConeCollider.
    void Start()
    {        
                if (visionCone != null)
        {
            // Instantiate the prefab as a child of the specified parent
            GameObject instance = Instantiate(visionCone, anchorVisionCone.transform);

            // Optionally reset the position and rotation relative to the parent
            instance.transform.localPosition = Vector3.zero;           
            instance.transform.localRotation = Quaternion.identity;

            // Add a MeshCollider to the instance
            MeshCollider meshCollider = instance.AddComponent<MeshCollider>();

            // Optionally, set properties for the MeshCollider
            if (meshCollider != null)
            {
                meshCollider.convex = true;
                meshCollider.isTrigger = true;
                // Tags are used, not layers.
                //meshCollider.includeLayers = LayerMask.GetMask("artifact", "agent");
            }

            // Script that handles what the cone sees
            instance.AddComponent<ConeCollider>();
        }
        else
        {
            Debug.LogWarning($"Prefab '{fovSize.ToString()}' not found in Resources/FOVModels!");
        }
    }

    // Available fields of view, in degrees.
    public enum FOVEnum
    {
        FOV30,
        FOV50,
        FOV70,
        FOV90,
        FOV110,
        FOV130,
        FOV150,
        FOV170
    }
}
