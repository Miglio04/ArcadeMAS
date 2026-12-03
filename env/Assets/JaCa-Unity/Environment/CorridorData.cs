using UnityEngine;

/// <summary>
/// A corridor of the building, on the parent GameObject of its two poles (CorridorPoleScript). The id is the
/// name of corridorNode; at start the poles get the corridor id and the ids "1" and "2".
/// </summary>
public class CorridorData : MonoBehaviour
{
    [Header("Identification")]
    [Tooltip("Drag the GameObject of this corridor in from the Inspector.\n" +
             "The ID is read from the name of the GameObject: do not type it by hand.\n" +
             "Same pattern as roomFront/roomBack in DoorVarcoScript.")]
    public GameObject corridorNode;

    // ID taken from the GameObject: read-only, never set by hand.
    public string corridorId => corridorNode != null
        ? corridorNode.name
        : gameObject.name;

    // Read from the children at Awake: read-only for other scripts
    public Vector3 Pole1Position { get; private set; }
    public Vector3 Pole2Position { get; private set; }

    // The poles, used by ExplorationManager
    public CorridorPoleScript Pole1 { get; private set; }
    public CorridorPoleScript Pole2 { get; private set; }

    // Configures the poles, in Play mode only.
    void Awake()
    {
        if (!Application.IsPlaying(gameObject)) return;
        ConfigureChildren();
    }

    // Gives the two poles their ids and reads their positions; an error if there are not exactly two.
    private void ConfigureChildren()
    {
        var poles = GetComponentsInChildren<CorridorPoleScript>();
        if (poles.Length != 2)
        {
            Debug.LogError($"[CorridorData] {corridorId}: 2 poles needed, {poles.Length} found");
            return;
        }

        Pole1 = poles[0];
        Pole2 = poles[1];

        Pole1.corridorId = corridorId;
        Pole1.poleId     = "1";
        Pole2.corridorId = corridorId;
        Pole2.poleId     = "2";

        Pole1Position = Pole1.transform.position;
        Pole2Position = Pole2.transform.position;

        Debug.Log($"[CorridorData] {corridorId} configured: P1={Pole1Position} P2={Pole2Position}");
    }

    // Renames the poles when corridorNode changes in the Editor.
    // Called by CorridorDataEditor when the field changes.
    public void OnCorridorIdChanged()
    {
        var poles = GetComponentsInChildren<CorridorPoleScript>();
        if (poles.Length > 0) { poles[0].gameObject.name = $"Pole_1_{corridorId}"; poles[0].corridorId = corridorId; }
        if (poles.Length > 1) { poles[1].gameObject.name = $"Pole_2_{corridorId}"; poles[1].corridorId = corridorId; }
    }
}