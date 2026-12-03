using UnityEngine;

/// <summary>
/// One physical end of a corridor: two per corridor, Pole_1 and Pole_2, children of CorridorData. It does not
/// talk to JaCaMo; it only raises OnPoleTouched when an agent touches it. ExplorationManager listens: the
/// first pole starts the transit from A to B, the second one starts the inspection of the doors. Layer
/// "corridor", so that the vision cone of the agent sees it.
/// </summary>
public class CorridorPoleScript : MonoBehaviour
{
    // Set by CorridorData.ConfigureChildren()
    [HideInInspector] public string corridorId;
    [HideInInspector] public string poleId; // "1" or "2"

    // Static event: any pole touched notifies ExplorationManager
    // Parameters: corridorId, poleId, world position
    public static event System.Action<string, string, Vector3> OnPoleTouched;

    // True after the first touch, until ResetTrigger.
    private bool triggered = false;

    // Trigger of 0.4 m radius.
    void Awake()
    {
        // Adds a trigger SphereCollider if missing
        var col = GetComponent<SphereCollider>();
        if (col == null) col = gameObject.AddComponent<SphereCollider>();
        col.radius    = 0.4f;
        col.isTrigger = true;
    }

    // First touch of an agent (tag Agent): raises OnPoleTouched.
    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (!other.CompareTag("Agent")) return;
        triggered = true;
        OnPoleTouched?.Invoke(corridorId, poleId, transform.position);
        Debug.Log($"[Pole] {corridorId} pole {poleId} touched at {transform.position}");
    }

    // Called by ExplorationManager when backtracking
    public void ResetTrigger() => triggered = false;
}
