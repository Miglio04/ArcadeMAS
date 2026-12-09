using script.avatar.ExplorationHelpers;
using UnityEngine;

/// <summary>
/// Physical trigger of stairs or a lift, on their GameObject. When an agent enters it, it raises
/// OnConnectorReached with the floor on the other side; ExplorationManager decides whether to use it (only
/// when the current floor is fully explored). connectorIdObject must be the same GameObject as the connector
/// in BuildingGraph. Layer "connector", so that the vision cone sees it.
/// </summary>
public class VerticalConnectorScript : MonoBehaviour
{
    [Header("Configuration")]
    public GameObject connectorIdObject;
    public string connectorId => connectorIdObject != null ? connectorIdObject.name : string.Empty;// a property, so the code that reads connectorId did not have to change
    public VerticalConnector.ConnectorType connectorType;
    public int targetFloor;
    

    // Static event: ExplorationManager listens to it
    public static event System.Action<string, int, Vector3> OnConnectorReached;

    // True after the first touch, until ResetTrigger.
    private bool triggered = false;

    // Trigger of 1 m radius.
    void Awake()
    {
        var col = GetComponent<SphereCollider>();
        if (col == null) col = gameObject.AddComponent<SphereCollider>();
        col.radius    = 1.0f;
        col.isTrigger = true;
    }

    // An agent entered: finds the connector in BuildingGraph and the floor on the other side; if the
    // connector cannot be used from the current floor, the trigger is reset.
    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (!other.CompareTag("Agent")) return;
        triggered = true;

        var expData = other.GetComponent<ExplorationData>()
                ?? FindFirstObjectByType<ExplorationData>();
        if (expData == null) { Debug.LogWarning("[Connector] ExplorationManager not found!"); return; }

        var connector = expData.buildingGraph?.connectors.Find(c => c.id == connectorId);
        if (connector == null) { Debug.LogWarning($"[Connector] '{connectorId}' not found!"); return; }

        int currentFloor = expData.currentFloor;
        int resolvedTarget;

        if (connector.floorFrom == currentFloor)
            resolvedTarget = connector.floorTo;
        else if (connector.bidirectional && connector.floorTo == currentFloor)
            resolvedTarget = connector.floorFrom;
        else
        {
            Debug.LogWarning($"[Connector] '{connectorId}' cannot be used from floor {currentFloor}");
            triggered = false;
            return;
        }

        OnConnectorReached?.Invoke(connectorId, resolvedTarget, transform.position);
        Debug.Log($"[Connector] {connectorId} reached → floor {resolvedTarget}");
    }

    // Lets the connector be touched again.
    public void ResetTrigger() => triggered = false;
}