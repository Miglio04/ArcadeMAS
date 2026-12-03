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
        EditorGUILayout.LabelField("Corridoio", EditorStyles.boldLabel);

        // Drag & drop field (like roomFront/roomBack)
        EditorGUI.BeginChangeCheck();
        var newNode = (GameObject)EditorGUILayout.ObjectField(
            new GUIContent(
                "Corridor Node",
                "Trascina qui il GameObject del corridoio.\n" +
                "L'ID viene letto dal suo nome — stesso pattern di DoorVarcoScript."),
            corridor.corridorNode,
            typeof(GameObject),
            allowSceneObjects: true);

        if (EditorGUI.EndChangeCheck())
        {
            // Checks that no other corridor uses this node
            if (newNode != null && IsNodeTaken(newNode, corridor))
            {
                EditorUtility.DisplayDialog("Node già usato",
                    $"'{newNode.name}' è già usato da un altro CorridorData.", "OK");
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
            new GUIContent("Corridor ID (auto)", "Derivato dal nome di Corridor Node."),
            corridor.corridorId);
        EditorGUI.EndDisabledGroup();

        if (corridor.corridorNode == null)
            EditorGUILayout.HelpBox(
                "Trascina un GameObject in 'Corridor Node' per assegnare l'ID.",
                MessageType.Warning);

        // Poles found
        EditorGUILayout.Space(4);
        var poles = corridor.GetComponentsInChildren<CorridorPoleScript>();
        EditorGUILayout.LabelField($"Poli trovati: {poles.Length} / 2",
            poles.Length == 2 ? EditorStyles.label : EditorStyles.boldLabel);

        if (poles.Length != 2)
            EditorGUILayout.HelpBox("Servono esattamente 2 CorridorPoleScript figli.",
                MessageType.Warning);

        EditorGUILayout.Space(4);
        if (GUILayout.Button("Refresh figli"))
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