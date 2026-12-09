using System.Collections.Generic;
using System.Linq;
using JaCa_Unity.Core.Types;
using script.core.util;
using script.environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor command that sets up GamingRoom.unity (a single room) for topological movement:
/// the room node "arcade", the graph declared in the scene on envManager, and on every player
/// TopologicalMovement, AgentJacamoBridge and LocalizationTest instead of the other movement models.
/// Menu: JaCa-Unity/Tools/Set Up Arcade For Topological Movement. It works on the open scene, keeps
/// its unsaved changes, can be run again and supports Undo; the scene must then be saved.
/// </summary>
public static class ArcadeTopologicalSetup
{
    private const string RoomNodeName = "arcade";
    private const string RoomGeometryRoot = "room";
    private const string EnvManagerName = "envManager";

    [MenuItem("JaCa-Unity/Tools/Set Up Arcade For Topological Movement")]
    // Menu command: room node, scene graph and topological movement on the players of the open scene.
    public static void SetUp()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();

        var room = CreateRoomNode(scene, roots);
        if (room == null) return;

        var artifacts = AssignRoomNode(scene, room);
        var envManagerReady = SetUpEnvManager(room);
        var players = SetUpPlayers(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = room;
        Debug.Log($"[ArcadeSetup] Room node \"{RoomNodeName}\" assigned to {artifacts} artifacts; " +
                  $"envManager {(envManagerReady ? "set up" : "NOT FOUND")}; {players} players with TopologicalMovement. " +
                  "Save the scene to keep the changes.");
    }

    // Trigger box on the RoomNode layer covering the renderers of the root object "room"; reused if it exists.
    private static GameObject CreateRoomNode(Scene scene, GameObject[] roots)
    {
        var geometry = roots.FirstOrDefault(go => go.name == RoomGeometryRoot);
        var renderers = geometry != null ? geometry.GetComponentsInChildren<Renderer>() : new Renderer[0];
        if (renderers.Length == 0)
        {
            EditorUtility.DisplayDialog("Arcade set-up", $"No root object \"{RoomGeometryRoot}\" with renderers in {scene.name}.", "OK");
            return null;
        }
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);

        var node = roots.FirstOrDefault(go => go.name == RoomNodeName);
        if (node == null)
        {
            node = new GameObject(RoomNodeName);
            Undo.RegisterCreatedObjectUndo(node, "Create room node");
        }
        Undo.RecordObject(node.transform, "Place room node");
        node.layer = LayerMask.NameToLayer("RoomNode");
        node.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        var box = node.GetComponent<BoxCollider>();
        if (box == null) box = Undo.AddComponent<BoxCollider>(node);
        Undo.RecordObject(box, "Size room node");
        box.isTrigger = true;
        box.center = new Vector3(0f, bounds.size.y / 2f, 0f);
        box.size = bounds.size;
        return node;
    }

    // Sets the room node of every artifact of the scene that has none.
    private static int AssignRoomNode(Scene scene, GameObject room)
    {
        var assigned = 0;
        foreach (var artifact in Object.FindObjectsByType<Artifact>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (artifact.gameObject.scene != scene || artifact.roomNode != null) continue;
            var so = new SerializedObject(artifact);
            so.FindProperty("roomNode").objectReferenceValue = room;
            so.ApplyModifiedProperties();
            assigned++;
        }
        return assigned;
    }

    // envManager: NodesPositionFinder as position finder and the graph declared in the scene (one room).
    private static bool SetUpEnvManager(GameObject room)
    {
        var manager = Object.FindObjectsByType<EnvironmentManagerArtifact>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(m => m.name == EnvManagerName);
        if (manager == null) return false;

        var go = manager.gameObject;
        var finder = go.GetComponent<NodesPositionFinder>();
        if (finder == null) finder = Undo.AddComponent<NodesPositionFinder>(go);

        var graph = go.GetComponent<SceneRoomGraph>();
        if (graph == null) graph = Undo.AddComponent<SceneRoomGraph>(go);
        Undo.RecordObject(graph, "Scene graph");
        graph.rooms = new List<GameObject> { room };
        graph.floor = 0;

        var so = new SerializedObject(manager);
        so.FindProperty("placesPositionFinder").objectReferenceValue = finder;
        so.ApplyModifiedProperties();
        return true;
    }

    // Every player: type Player, TopologicalMovement as the only movement model, AgentJacamoBridge
    // (arrivals and current room to JaCaMo) and LocalizationTest (current room at start-up).
    private static int SetUpPlayers(Scene scene)
    {
        var count = 0;
        var roomLayer = LayerMask.NameToLayer("RoomNode");
        foreach (var player in Object.FindObjectsByType<PlayerAvatarScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (player.gameObject.scene != scene) continue;
            var go = player.gameObject;

            var avatar = new SerializedObject(player);
            avatar.FindProperty("agentType").stringValue = AgentTypes.Explorer;
            avatar.ApplyModifiedProperties();

            foreach (var model in go.GetComponents<MovementModel>())
                if (model is not TopologicalMovement) Undo.DestroyObjectImmediate(model);
            if (go.GetComponent<TopologicalMovement>() == null) Undo.AddComponent<TopologicalMovement>(go);

            var bridge = go.GetComponent<AgentJacamoBridge>();
            if (bridge == null) bridge = Undo.AddComponent<AgentJacamoBridge>(go);
            Undo.RecordObject(bridge, "Bridge receiver");
            bridge.jacamoReceiver = go.name;

            var localization = go.GetComponent<LocalizationTest>();
            if (localization == null) localization = Undo.AddComponent<LocalizationTest>(go);
            var loc = new SerializedObject(localization);
            loc.FindProperty("roomColliderMask").intValue = 1 << roomLayer;
            loc.ApplyModifiedProperties();

            count++;
        }
        return count;
    }
}
