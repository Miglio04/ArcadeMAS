using UnityEngine;
using WebSocketSharp;

/// <summary>
/// Example artifact: counts the agents (tag JacamoAgent) that enter its trigger and sends assign_number to
/// each of them.
/// </summary>
public class CounterScript : Artifact
{
    // Agents counted so far.
    private int counter = 0;

    protected override void Awake()
    {
        base.Awake();
    }

    // An agent entered: counts it and tells its mind.
    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("JacamoAgent"))
        {
            counter++;
            // Print the name of the object that entered the trigger
            Debug.Log("Trigger detected with " + other.gameObject.name);
            // Send message to JaCaMo
            wsChannel.sendMessage(UnityJacamoIntegrationUtil
                .CreateAndConvertJacamoMessageIntoJsonString("counter", null, "assign_number", other.name, null));
        }
    }
}
