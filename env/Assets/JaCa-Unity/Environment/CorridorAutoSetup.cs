#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Custom Inspector of CorridorData (editor only; the file is named CorridorAutoSetup). The corridor node is
/// dragged in, its name becomes the id (refused if another corridor uses it), and the poles are renamed. It
/// also checks that the corridor has exactly two poles.
/// </summary>
[CustomEditor(typeof(CorridorData))]
public class CorridorDataEditor : Editor
{
    // Corridor node before the last change.
    private GameObject previousNode;

    // Remembers the current corridor node.
    void OnEnable()
    {
        previousNode = ((CorridorData)target).corridorNode;
    }

    // Corridor node field, read-only id, and check of the poles.
    public override void OnInspectorGUI()
    {
        var corridor = (CorridorData)target;

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Corridor", EditorStyles.boldLabel);

        // Drag & drop field (like roomFront/roomBack)
        EditorGUI.BeginChangeCheck();
        var newNode = (GameObject)EditorGUILayout.ObjectField(
            new GUIContent(
                "Corridor Node",
                "Drag the GameObject of the corridor here.\n" +
                "The ID is read from its name: same pattern as DoorVarcoScript."),
            corridor.corridorNode,
            typeof(GameObject),
            allowSceneObjects: true);

        if (EditorGUI.EndChangeCheck())
        {
            // Checks that no other corridor uses this node
            if (newNode != null && IsNodeTaken(newNode, corridor))
            {
                EditorUtility.DisplayDialog("Node already used",
                    $"'{newNode.name}' is already used by another CorridorData.", "OK");
            }
            else
            {
                Undo.RecordObject(corridor, "Assign Corridor Node");
                corridor.corridorNode = newNode;
                previousNode          = newNode;
                corridor.OnCorridorIdChanged();
                EditorUtility.SetDirty(corridor);
            }
        }

        // Derived ID, read-only
        EditorGUI.BeginDisabledGroup(true);
        EditorGUILayout.TextField(
            new GUIContent("Corridor ID (auto)", "Taken from the name of Corridor Node."),
            corridor.corridorId);
        EditorGUI.EndDisabledGroup();

        if (corridor.corridorNode == null)
            EditorGUILayout.HelpBox(
                "Drag a GameObject into 'Corridor Node' to assign the ID.",
                MessageType.Warning);

        // Poles found
        EditorGUILayout.Space(4);
        var poles = corridor.GetComponentsInChildren<CorridorPoleScript>();
        EditorGUILayout.LabelField($"Poles found: {poles.Length} / 2",
            poles.Length == 2 ? EditorStyles.label : EditorStyles.boldLabel);

        if (poles.Length != 2)
            EditorGUILayout.HelpBox("Exactly 2 CorridorPoleScript children are needed.",
                MessageType.Warning);

        EditorGUILayout.Space(4);
        if (GUILayout.Button("Refresh children"))
            corridor.OnCorridorIdChanged();
    }

    // True if another CorridorData uses node.
    private bool IsNodeTaken(GameObject node, CorridorData self)
    {
        foreach (var c in FindObjectsByType<CorridorData>(FindObjectsSortMode.None))
            if (c != self && c.corridorNode == node) return true;
        return false;
    }
}
#endif