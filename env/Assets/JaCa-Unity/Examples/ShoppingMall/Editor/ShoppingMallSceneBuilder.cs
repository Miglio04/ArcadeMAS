using System.Collections.Generic;
using System.IO;
using System.Linq;
using JaCa_Unity.Core.Types;
using JaCa_Unity.Examples.ShoppingMall.Scripts;
using UnityEditor;
using UnityEditor.SceneManagement;
using Oculus.Voice;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

// ============================================================
// ShoppingMallSceneBuilder.cs  (Editor only)
// ============================================================
// Builds the Shopping Mall example scene of the JaCa-Unity library
// from the Blender models in <example folder>/Models:
//   1. imports the FBX files and extracts their materials (URP Lit),
//      with emission on signs and screens and transparent glass;
//   2. creates one prefab per model, with colliders;
//   3. builds <example folder>/Scenes/ShoppingMall.unity, with one root
//      group per kind of object:
//        System      RunGame, envManager, ChatBDI
//        User        the VR user (XR rig, voice), as in GamingRoom.unity
//        Environment static objects: building, furniture, signs, lights
//        Artifacts   artifacts by room (with their empty example scripts),
//                    sliding doors, cabinets of the Arcade example
//        Navigation  topological movement: room nodes, corridor and poles,
//                    open passages, stairs connector, BuildingGraph, NavMesh
//      and bakes the NavMesh (Scenes/ShoppingMall/NavMesh.asset);
//   4. renders preview images into Library/ShoppingMallPreviews.
//
// All paths are found from this script's own location, so the example
// works wherever the JaCa-Unity folder is installed.
//
// Menu: JaCa-Unity › Examples › Rebuild Shopping Mall Scene
// The scene is built and saved on its own: the scene you have open
// is not touched.
//
// Layout (metres, Unity axes, building x -12..12, z 0..26, see the constants below):
//   ground floor (y 0): entrance plaza (z < 0), lobby (whole floor)
//   first floor  (y 3): arcade (x -12..0), shop (x 0..7), stairwell (x 7..12) for z 0..11,
//                       corridor1 (z 11..17, 6 m wide), cinema (z 17..26)
//   windows on the exterior walls (not in the cinema), grass around the building
// ============================================================
public static class ShoppingMallSceneBuilder
{
    // <JaCa-Unity>/Examples/ShoppingMall, from the location of this script
    private static string Root
    {
        get
        {
            var guid = AssetDatabase.FindAssets("ShoppingMallSceneBuilder t:MonoScript").First();
            var scriptPath = AssetDatabase.GUIDToAssetPath(guid);              // .../ShoppingMall/Editor/ShoppingMallSceneBuilder.cs
            return Path.GetDirectoryName(Path.GetDirectoryName(scriptPath))!.Replace('\\', '/');
        }
    }
    private static string ModelsDir => Root + "/Models";
    private static string MaterialsDir => Root + "/Materials";
    private static string PrefabsDir => Root + "/Prefabs";
    private static string ScenePath => Root + "/Scenes/ShoppingMall.unity";
    private static string ArcadePrefabsDir => Path.GetDirectoryName(Root)!.Replace('\\', '/') + "/Arcade/Prefabs";
    private const string PreviewDir = "Library/ShoppingMallPreviews";

    // .jcm file of the example, relative to the Unity project folder (JaCaMo project in ../mind).
    // Unity rewrites it every time Play is pressed.
    private const string JcmFilePath = "../mind/src/env/examples/shoppingmall/mall.jcm";

    private const float FloorHeight = 3f;     // Muro/Porta modules are 3 m
    private const float SlabThickness = 0.2f;
    private const float WallThin = 0.1f;      // like Muro.fbx
    private const float WallThick = 0.2f;     // exterior walls

    // Layout: building x -HalfWidth..HalfWidth, z 0..Depth.
    // First floor: arcade (x < 0), shop (0..ShopEnd), stairwell (ShopEnd..HalfWidth) for z 0..RoomsDepth;
    // corridor1 for z RoomsDepth..CinemaStart; cinema for z CinemaStart..Depth.
    private const float HalfWidth = 12f;
    private const float Depth = 26f;
    private const float RoomsDepth = 11f;
    private const float CinemaStart = 17f;    // corridor1 is 6 m wide
    private const float ShopEnd = 7f;
    private const float StairsX = 9.5f;       // centre of the stairs (3.3 m wide)
    private const float ArcadeDoorX = -6f;
    private const float ShopDoorX = 3.5f;
    private const float CinemaDoorX = -6f;

    // Materials that glow (signs and screens), as listed in the models README
    private static readonly string[] EmissiveMaterials =
    {
        "Info Sign", "Info Front", "Info Screen", "Shop Sign", "Arcade Sign", "Cinema Sign", "Exit Sign",
        "Checkout Sign", "POS Screen", "Customer Display", "Card Screen", "Sign First Floor",
        "Showtimes Screen", "Status Light", "Sensor LED", "Screen Surface"
    };

    // Models without colliders (flat stickers and signs out of reach)
    private static readonly string[] NoColliderModels =
    {
        "FloorMarker_Queue1", "FloorMarker_Queue2", "FloorMarker_Queue3", "FloorMarker_InfoWait",
        "HangingSign_Shop", "HangingSign_Arcade", "HangingSign_Cinema", "WallSign_FirstFloor", "ExitSign"
    };

    private static readonly Dictionary<string, Material> StructureMaterials = new();

    // Menu command: rebuilds the scene, unless ShoppingMall.unity is the open scene.
    [MenuItem("JaCa-Unity/Examples/Rebuild Shopping Mall Scene")]
    public static void BuildFromMenu()
    {
        if (SceneManager.GetSceneByPath(ScenePath).isLoaded)
        {
            EditorUtility.DisplayDialog("Shopping Mall",
                "ShoppingMall.unity is open. Close it (or open another scene) and run the builder again.", "OK");
            return;
        }
        Build();
        EditorUtility.DisplayDialog("Shopping Mall",
            $"Scene saved to {ScenePath}.\nPreviews in {PreviewDir}.", "OK");
    }

    // Entry point for batch mode: -executeMethod ShoppingMallSceneBuilder.Build
    public static void Build()
    {
        Debug.Log("[ShoppingMall] Build started");
        EnsureFolder(MaterialsDir);
        EnsureFolder(PrefabsDir);

        var models = ImportModels();
        var prefabs = CreatePrefabs(models);
        BuildScene(prefabs);
        Debug.Log("[ShoppingMall] Build finished");
    }

    // ========================================================
    // 1. MODELS AND MATERIALS
    // ========================================================
    private static List<string> ImportModels()
    {
        var paths = Directory.GetFiles(ModelsDir, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p).ToList();

        foreach (var path in paths)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.SaveAndReimport();

            // Extract every embedded material once; models that use a material with the
            // same name (Body, Metal, Accent, ...) share the extracted asset.
            var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().ToList();
            foreach (var mat in embedded)
            {
                var target = $"{MaterialsDir}/{SafeName(mat.name)}.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(target);
                if (existing == null)
                {
                    var error = AssetDatabase.ExtractAsset(mat, target);
                    if (!string.IsNullOrEmpty(error))
                        Debug.LogError($"[ShoppingMall] {path}: {error}");
                }
                else
                {
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(mat), existing);
                }
            }
            AssetDatabase.WriteImportSettingsIfDirty(path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        FixMaterials();
        AssetDatabase.SaveAssets();
        return paths;
    }

    // Every extracted material becomes URP Lit, with emission on signs and screens and transparency on glass.
    private static void FixMaterials()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialsDir }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null || mat.name.StartsWith("Structure_")) continue;

            // Make sure every material is URP Lit (the importer may create built-in ones)
            if (lit != null && mat.shader != lit)
            {
                var color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                var tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                mat.shader = lit;
                mat.SetColor("_BaseColor", color);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
            }

            if (EmissiveMaterials.Contains(mat.name))
            {
                var tex = mat.GetTexture("_BaseMap");
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (tex != null)
                {
                    mat.SetTexture("_EmissionMap", tex);
                    mat.SetColor("_EmissionColor", Color.white);
                }
                else
                {
                    mat.SetColor("_EmissionColor", mat.GetColor("_BaseColor") * 1.5f);
                }
            }

            if (mat.name == "Glass Pane" || mat.name == "Glass Band")
                MakeTransparent(mat, mat.name == "Glass Pane" ? 0.25f : 0.6f);

            EditorUtility.SetDirty(mat);
        }
    }

    // Turns a URP Lit material transparent, with the given alpha.
    private static void MakeTransparent(Material mat, float alpha)
    {
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        var c = mat.GetColor("_BaseColor");
        c.a = alpha;
        mat.SetColor("_BaseColor", c);
    }

    // ========================================================
    // 2. PREFABS
    // ========================================================
    private static Dictionary<string, GameObject> CreatePrefabs(List<string> modelPaths)
    {
        var prefabs = new Dictionary<string, GameObject>();
        foreach (var path in modelPaths)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.name = name;

            AddColliders(instance, name);

            var prefabPath = $"{PrefabsDir}/{name}.prefab";
            prefabs[name] = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);

            var b = LocalBounds(prefabs[name]);
            Debug.Log($"[ShoppingMall] Prefab {name}: size {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2}");
        }
        return prefabs;
    }

    // Colliders of a prefab: none for stickers and signs, the frame only for sliding doors, mesh colliders
    // otherwise.
    private static void AddColliders(GameObject go, string name)
    {
        if (NoColliderModels.Contains(name))
        {
            // Signs and floor stickers are left out of the NavMesh bake too: the hanging signs
            // end 2.08 m above the floor, too close to the agent height (2 m), and would
            // close the entrances of arcade, shop and cinema.
            go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            return;
        }

        if (name == "Stairs")
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            return;
        }

        if (name == "SlidingDoor")
        {
            // Frame only: the leaves stay without colliders until SlidingDoorDriver moves them,
            // otherwise the closed door would block agents and the NavMesh.
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name.StartsWith("Leaf")) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            return;
        }

        var bounds = LocalBounds(go);
        var box = go.AddComponent<BoxCollider>();
        box.center = bounds.center;
        box.size = bounds.size;
    }

    // Bounds of all renderers in the root's local space
    private static Bounds LocalBounds(GameObject root)
    {
        var first = true;
        var result = new Bounds(Vector3.zero, Vector3.zero);
        var toLocal = root.transform.worldToLocalMatrix;
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            var m = toLocal * mf.transform.localToWorldMatrix;
            for (var i = 0; i < 8; i++)
            {
                var corner = mb.center + Vector3.Scale(mb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = m.MultiplyPoint3x4(corner);
                if (first) { result = new Bounds(p, Vector3.zero); first = false; }
                else result.Encapsulate(p);
            }
        }
        return result;
    }

    // ========================================================
    // 3. SCENE
    // ========================================================
    // Root objects of the scene, one group per kind of object:
    //   System      start-up objects (RunGame, envManager, ChatBDI)
    //   User        the VR user (XR rig, voice), as in GamingRoom.unity
    //   Environment static, non-interactive objects: building, furniture, signs, lights
    //   Artifacts   objects with an artifact (tag Artifact), doors included, grouped by room
    //   Navigation  what topological (graph) movement needs: room nodes, corridor with
    //               poles, open passages, stairs connector, BuildingGraph, NavMesh
    // Environment and Artifacts groups have capitalised names (Lobby, Shop, ...): the
    // lower-case names (lobby, shop, ...) belong to the graph nodes in Navigation, which
    // are found by name.

    // Graph nodes (room volumes on the RoomNode layer), by node name
    private static readonly Dictionary<string, GameObject> Rooms = new();

    // Builds the scene with its root groups, both floors, the navigation objects and the NavMesh, then saves
    // it.
    private static void BuildScene(Dictionary<string, GameObject> prefabs)
    {
        // Build next to the open scene when possible, so it stays untouched. An untitled
        // scene (always the case in batch mode) can't have another scene added next to it.
        var previous = SceneManager.GetActiveScene();
        var additive = !string.IsNullOrEmpty(previous.path);
        if (!additive && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
            additive ? NewSceneMode.Additive : NewSceneMode.Single);
        SceneManager.SetActiveScene(scene);

        var system = new GameObject("System").transform;
        var user = new GameObject("User").transform;
        var environment = new GameObject("Environment").transform;
        var artifacts = new GameObject("Artifacts").transform;
        var navigation = new GameObject("Navigation").transform;

        var envGround = Group(environment, "GroundFloor");
        var envFirst = Group(environment, "FirstFloor");
        var artGround = Group(artifacts, "GroundFloor");
        var artFirst = Group(artifacts, "FirstFloor");

        BuildRoomNodes(navigation);
        BuildOutdoor(environment);
        var stairs = BuildGroundFloor(envGround, artGround, prefabs);
        BuildFirstFloor(envFirst, artFirst, prefabs);
        BuildNavigationLinks(navigation, stairs);
        BuildLighting(environment);
        BakeNavMesh(navigation);          // before the user, so the XR rig isn't baked
        BuildUser(user);
        BuildStartupObjects(system);

        EditorSceneManager.SaveScene(scene, ScenePath);
        var firstFloorLights = environment.Find("Lights/FirstFloor").gameObject;
        RenderPreviews(new[] { envFirst.gameObject, artFirst.gameObject, firstFloorLights }, envFirst.Find("Ceiling")?.gameObject);

        if (additive && previous.IsValid() && previous.isLoaded)
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
        Debug.Log($"[ShoppingMall] Scene saved: {ScenePath}");
    }

    // Ground around the building, so the windows don't open onto the void.
    // NavMeshModifier keeps it out of the NavMesh: agents stay inside and on the entrance plaza.
    private static void BuildOutdoor(Transform environment)
    {
        var outdoor = Group(environment, "Outdoor");
        var grass = StructureMat("Grass", new Color(0.42f, 0.55f, 0.33f), 0.05f);
        BoxPiece(outdoor, "Ground", new Vector3(0f, -0.11f, Depth / 2f), new Vector3(90f, 0.1f, 90f), grass);
        var modifier = outdoor.gameObject.AddComponent<NavMeshModifier>();
        modifier.ignoreFromBuild = true;
    }

    // ---------------- Ground floor ----------------
    // Returns the Stairs model, whose BottomNode / TopNode points are the ends of the stairs connector
    private static Transform BuildGroundFloor(Transform env, Transform arts, Dictionary<string, GameObject> p)
    {
        var floorMat = StructureMat("Floor", new Color(0.82f, 0.80f, 0.76f), 0.45f);
        var wallMat = StructureMat("Wall", new Color(0.93f, 0.92f, 0.89f), 0.15f);
        var plazaMat = StructureMat("Plaza", new Color(0.55f, 0.56f, 0.58f), 0.1f);
        var h = FloorHeight - SlabThickness;
        const float w = HalfWidth;

        // ---- Environment
        // Entrance plaza (outside, in front of the sliding door)
        var entrance = Group(env, "Entrance");
        Box(entrance, "PlazaFloor", new Vector3(0, -0.05f, -3f), new Vector3(12f, 0.1f, 6f), plazaMat);

        // Lobby: the whole ground floor, with windows on every side (not behind the stairs)
        var lobby = Group(env, "Lobby");
        Box(lobby, "Floor", new Vector3(0, -0.05f, Depth / 2f), new Vector3(2f * w, 0.1f, Depth), floorMat);
        var walls = Group(lobby, "Walls");
        WallX(walls, "SouthWall", 0f, -w, w, 0f, h, WallThick, wallMat,
            Door(0f, 3f, h), Window(-9f, 2.4f), Window(-4.5f, 2.4f), Window(4.5f, 2.4f), Window(9f, 2.4f));   // door module fills the gap
        WallX(walls, "NorthWall", Depth, -w, w, 0f, h, WallThick, wallMat,
            Window(-9f, 2.4f), Window(-4.5f, 2.4f), Window(0f, 2.4f), Window(4.5f, 2.4f), Window(9f, 2.4f));
        WallZ(walls, "WestWall", -w, 0f, Depth, 0f, h, WallThick, wallMat,
            Window(3.5f, 2.4f), Window(8.5f, 2.4f), Window(13.5f, 2.4f), Window(18.5f, 2.4f), Window(23f, 2.4f));
        WallZ(walls, "EastWall", w, 0f, Depth, 0f, h, WallThick, wallMat,
            Window(13.5f, 2.4f), Window(18.5f, 2.4f), Window(23f, 2.4f));

        // Info point desk (model only: the staff agent is the interactive part), customer side towards the entrance
        var desk = Place(p, "InfoPointDesk", lobby, "InfoPointDesk", new Vector3(-5f, 0f, 8f), 180f);
        PlaceAt(p, "FloorMarker_InfoWait", lobby, "FloorMarker_InfoWait", Child(desk, "WaitingSpot"));

        // Stairs along the east wall, climbing north from z 3; top landing at z 8.04-9.04, y 3
        var stairs = Place(p, "Stairs", lobby, "Stairs", new Vector3(StairsX, 0f, 3f), 180f);
        Place(p, "WallSign_FirstFloor", lobby, "WallSign_FirstFloor", new Vector3(w - 0.1f, 0f, 2f), -90f);

        // Exit sign above the entrance door, inside
        Place(p, "ExitSign", lobby, "ExitSign_Entrance", new Vector3(0f, 0f, 0.17f), 0f);

        // ---- Artifacts
        // Sliding door between entrance and lobby; its front (+Z) faces outside (spec § 5.9)
        var door = Place(p, "SlidingDoor", arts, "entranceDoor", new Vector3(0, 0, 0), 180f);
        SetupSlidingDoor(door, Rooms["entrance"], Rooms["lobby"]);

        // Showtimes board facing the entrance; AnchorPoint at the ReadSpot (spec § 5.7)
        var artLobby = Group(arts, "Lobby");
        var board = Place(p, "ShowtimesBoard", artLobby, "showtimesBoard", new Vector3(3f, 0f, 7f), 180f);
        AddAnchorPoint(board, Child(board, "ReadSpot"));
        SetupArtifact<ShowtimesBoardScript>(board, ShoppingMallArtifactTypes.ShowtimesBoard, Rooms["lobby"]);

        return stairs;
    }

    // ---------------- First floor ----------------
    private static void BuildFirstFloor(Transform env, Transform arts, Dictionary<string, GameObject> p)
    {
        var y = FloorHeight;
        var slabMat = StructureMat("Floor", new Color(0.82f, 0.80f, 0.76f), 0.45f);
        var wallMat = StructureMat("Wall", new Color(0.93f, 0.92f, 0.89f), 0.15f);
        var arcadeFloor = StructureMat("ArcadeFloor", new Color(0.16f, 0.15f, 0.22f), 0.3f);
        var cinemaFloor = StructureMat("CinemaCarpet", new Color(0.35f, 0.07f, 0.09f), 0.05f);
        var cinemaWall = StructureMat("CinemaWall", new Color(0.12f, 0.11f, 0.13f), 0.1f);
        var railMat = StructureMat("Railing", new Color(0.36f, 0.37f, 0.39f), 0.7f, 1f);
        var h = FloorHeight;
        const float w = HalfWidth;

        // ================= Environment =================
        // Slab (top at y = 3) with the stairwell opening around the stairs (x StairsX ± 1.8, z 3..9.04)
        var slab = Group(env, "Slab");
        var sy = y - SlabThickness / 2f;
        float ox0 = StairsX - 1.8f, ox1 = StairsX + 1.8f;
        SlabRect(slab, "Slab_A", -w, ox0, 0f, Depth, sy, slabMat);
        SlabRect(slab, "Slab_B", ox1, w, 0f, Depth, sy, slabMat);
        SlabRect(slab, "Slab_C", ox0, ox1, 0f, 3f, sy, slabMat);
        SlabRect(slab, "Slab_D", ox0, ox1, 9.04f, Depth, sy, slabMat);

        // Exterior walls. Windows: high ones over the arcade cabinets, normal ones in shop,
        // stairwell and at both ends of corridor 1; none in the cinema.
        var outer = Group(env, "ExteriorWalls");
        WallX(outer, "SouthWall", 0f, -w, w, y, h, WallThick, wallMat,
            Window(-9f, 2f, 1.95f, 2.7f), Window(-6f, 2f, 1.95f, 2.7f), Window(-3f, 2f, 1.95f, 2.7f),   // arcade
            Window(1.8f, 2.2f), Window(5f, 2.2f),                                                      // shop
            Window(StairsX, 2.4f));                                                                    // stairwell
        WallX(outer, "NorthWall", Depth, -w, w, y, h, WallThick, cinemaWall);
        WallZ(outer, "WestWall", -w, 0f, Depth, y, h, WallThick, wallMat,
            Window(4.5f, 2.4f),                                                   // arcade
            Window((RoomsDepth + CinemaStart) / 2f, 4f, 0.6f, 2.6f));             // corridor 1
        WallZ(outer, "EastWall", w, 0f, Depth, y, h, WallThick, wallMat,
            Window(5.5f, 2.4f),                                                   // stairwell
            Window((RoomsDepth + CinemaStart) / 2f, 4f, 0.6f, 2.6f));             // corridor 1

        // Ceiling over the whole first floor (y 6); hidden in the top-down previews
        var ceilingMat = StructureMat("Ceiling", new Color(0.95f, 0.95f, 0.94f), 0.1f);
        var ceiling = Group(env, "Ceiling");
        SlabRect(ceiling, "Ceiling", -w - 0.1f, w + 0.1f, -0.1f, Depth + 0.1f, y + h + SlabThickness / 2f, ceilingMat);

        // Corridor 1 (z RoomsDepth..CinemaStart, 6 m wide): links arcade, shop, stairs and cinema
        var corridor = Group(env, "Corridor1");
        WallX(corridor, "SouthWall", RoomsDepth, -w, ShopEnd, y, h, WallThin, wallMat,
            Door(ArcadeDoorX, 2f, 2.4f),     // arcade entrance
            Door(ShopDoorX, 2f, 2.4f));      // shop entrance
        Place(p, "HangingSign_Arcade", corridor, "HangingSign_Arcade", new Vector3(ArcadeDoorX, y + h, RoomsDepth + 0.5f), 0f);
        Place(p, "HangingSign_Shop", corridor, "HangingSign_Shop", new Vector3(ShopDoorX, y + h, RoomsDepth + 0.5f), 0f);
        Place(p, "HangingSign_Cinema", corridor, "HangingSign_Cinema", new Vector3(CinemaDoorX, y + h, CinemaStart - 0.6f), 180f);

        // Stairwell (x ShopEnd..w, z 0..RoomsDepth), open towards corridor 1
        var stairwell = Group(env, "Stairwell");
        WallZ(stairwell, "WestWall", ShopEnd, 0f, RoomsDepth, y, h, WallThin, wallMat);
        Box(stairwell, "Railing_South", new Vector3(StairsX, y + 0.5f, 3f), new Vector3(3.6f, 1.0f, 0.05f), railMat);
        Box(stairwell, "Railing_West", new Vector3(ox0 + 0.05f, y + 0.5f, 6.02f), new Vector3(0.05f, 1.0f, 6.04f), railMat);

        // Arcade (x -w..0, z 0..RoomsDepth)
        var arcadeEnv = Group(env, "Arcade");
        SlabRect(arcadeEnv, "Floor", -w, 0f, 0f, RoomsDepth, y + 0.005f, arcadeFloor, 0.01f);
        WallZ(arcadeEnv, "EastWall", 0f, 0f, RoomsDepth, y, h, WallThin, wallMat);

        // Shop (x 0..ShopEnd, z 0..RoomsDepth): floor markers of the queue and stanchions
        var shopEnv = Group(env, "Shop");

        // Cinema (x -w..w, z CinemaStart..Depth): light wall on the corridor side, dark lining inside the hall
        var cinemaEnv = Group(env, "Cinema");
        SlabRect(cinemaEnv, "Carpet", -w, w, CinemaStart, Depth, y + 0.005f, cinemaFloor, 0.01f);
        WallX(cinemaEnv, "SouthWall", CinemaStart, -w, w, y, h, WallThin, wallMat, Door(CinemaDoorX, 3f, h));
        WallX(cinemaEnv, "SouthWall_Lining", CinemaStart + 0.07f, -w, w, y, h, 0.04f, cinemaWall, Door(CinemaDoorX, 3.3f, h));
        Place(p, "ExitSign", cinemaEnv, "ExitSign_Cinema", new Vector3(CinemaDoorX, y, CinemaStart + 0.17f), 0f);

        // ================= Artifacts =================
        // ---- Arcade: the cabinets and the token machine of the Arcade example.
        // Their front (and AnchorPoint) is along local -X: yaw 90 turns it towards +Z
        // (into the room), yaw 180 towards +X.
        var arcade = Group(arts, "Arcade");
        PlaceExisting(arcade, "TokenMachine", new Vector3(-w + 0.6f, y, 8.5f), 180f, Rooms["arcade"]);
        PlaceExisting(arcade, "Pacman", new Vector3(-9f, y, 0.6f), 90f, Rooms["arcade"]);
        PlaceExisting(arcade, "Tetris", new Vector3(-6f, y, 0.6f), 90f, Rooms["arcade"]);
        PlaceExisting(arcade, "Breakout", new Vector3(-3f, y, 0.6f), 90f, Rooms["arcade"]);

        // ---- Shop: entrance from corridor 1
        var shop = Group(arts, "Shop");

        // Two shelves against the wall on the right of whoever enters (x = 0), facing into the shop.
        // The products are children of their shelf (spec § 5.2) and grabbable artifacts.
        var shelfX = 0.05f + 0.25f + 0.02f;                                    // wall face + half shelf depth
        var shelf1 = Place(p, "Shelf", shop, "Shelf", new Vector3(shelfX, y, 7.2f), 90f);
        var shelf2 = Place(p, "Shelf", shop, "Shelf2", new Vector3(shelfX, y, 4.2f), 90f);
        var counts = new Dictionary<string, int>();
        foreach (var shelf in new[] { shelf1, shelf2 })
        {
            SetupArtifact<ShelfScript>(shelf, ShoppingMallArtifactTypes.Shelf, Rooms["shop"]);
            // 3 columns per level; t-shirts and jeans in piles of 2, caps side by side
            StockShelf(p, shelf, "Anchor_tshirt", "TShirt", "tshirt", new[] { -0.45f, 0f, 0.45f }, 2, 0.05f, counts);
            StockShelf(p, shelf, "Anchor_jeans", "Jeans", "jeans", new[] { -0.45f, 0f, 0.45f }, 2, 0.07f, counts);
            StockShelf(p, shelf, "Anchor_cap", "Cap", "cap", new[] { -0.54f, -0.18f, 0.18f, 0.54f }, 1, 0f, counts);
        }

        // Checkout near the back of the shop; the queue runs towards the entrance
        var checkout = Place(p, "Checkout", shop, "Checkout", new Vector3(4.6f, y, 2.6f), 0f);
        SetupArtifact<CheckoutScript>(checkout, ShoppingMallArtifactTypes.Checkout, Rooms["shop"]);
        for (var i = 1; i <= 3; i++)
            PlaceAt(p, $"FloorMarker_Queue{i}", shopEnv, $"FloorMarker_Queue{i}", Child(checkout, $"QueueSlot{i}"));
        var counter = new GameObject("counterSpot").transform;       // SnapPointArtifact on the counter (spec § 5.4)
        counter.SetParent(shop, false);
        CopyPose(Child(checkout, "CounterSpot"), counter);
        SetupArtifact<script.environment.SnapPointArtifact>(counter, ArtifactTypes.SnapPoint, Rooms["shop"]);
        var slot1 = Child(checkout, "QueueSlot1");
        if (slot1 != null)
        {
            Place(p, "QueueStanchion", shopEnv, "QueueStanchion_1", slot1.position + new Vector3(0.7f, 0, -0.4f), -90f);
            Place(p, "QueueStanchion", shopEnv, "QueueStanchion_2", slot1.position + new Vector3(0.7f, 0, 0.8f), -90f);
        }

        // ---- Cinema
        var cinema = Group(arts, "Cinema");
        // Sliding door between corridor 1 and the cinema; its front (+Z) faces corridor 1 (spec § 5.9)
        var door = Place(p, "SlidingDoor", cinema, "cinemaDoor", new Vector3(CinemaDoorX, y, CinemaStart), 180f);
        SetupSlidingDoor(door, Rooms["corridor1"], Rooms["cinema"]);

        // Cinema hall: screen, seat rows and AnchorPoint (spec § 5.8)
        var hall = Group(cinema, "cinemaHall");
        hall.position = new Vector3(0f, y, (CinemaStart + Depth) / 2f);
        var screenZ = Depth - 0.1f;
        Place(p, "CinemaScreen", hall, "CinemaScreen", new Vector3(0f, y, screenZ), 180f);
        var anchor = new GameObject("AnchorPoint").transform;         // side aisle, near the door
        anchor.SetParent(hall, false);
        anchor.position = new Vector3(CinemaDoorX, y, CinemaStart + 1.6f);
        anchor.rotation = Quaternion.LookRotation(Vector3.forward);

        // 3 rows (A nearest the screen), 2 blocks of 4 seats each, rows 1.4 m apart
        var rowZ = new[] { screenZ - 3.4f, screenZ - 4.8f, screenZ - 6.2f };
        var rowNames = new[] { "A", "B", "C" };
        for (var r = 0; r < 3; r++)
        {
            var row = Group(hall, $"Row{rowNames[r]}");
            var left = Place(p, "CinemaSeatRow4", row, $"Row{rowNames[r]}_Left", new Vector3(-1.85f, y, rowZ[r]), 0f);
            var right = Place(p, "CinemaSeatRow4", row, $"Row{rowNames[r]}_Right", new Vector3(1.85f, y, rowZ[r]), 0f);
            RenameSeats(rowNames[r], left, right);
        }
        SetupArtifact<CinemaHallScript>(hall, ShoppingMallArtifactTypes.CinemaHall, Rooms["cinema"]);
    }

    // Puts several products of one type on a shelf level: columns along the shelf
    // (offsets in metres from the anchor point) and piles of 'stack' items.
    // The first product of each type keeps the spec name (tshirt, jeans, cap), the others
    // get a number (tshirt_2, tshirt_3, ...). Every product is a grabbable artifact.
    private static void StockShelf(Dictionary<string, GameObject> p, Transform shelf, string anchorName,
        string prefab, string baseName, float[] offsets, int stack, float itemHeight, Dictionary<string, int> counts)
    {
        var anchor = Child(shelf, anchorName);
        if (anchor == null)
        {
            Debug.LogError($"[ShoppingMall] Missing {anchorName} on {shelf?.name}");
            return;
        }
        foreach (var offset in offsets)
        for (var level = 0; level < stack; level++)
        {
            counts.TryGetValue(baseName, out var n);
            counts[baseName] = ++n;
            var name = n == 1 ? baseName : $"{baseName}_{n}";
            var pos = anchor.position + anchor.right * offset + Vector3.up * (level * itemHeight);
            var product = Place(p, prefab, shelf, name, pos, anchor.eulerAngles.y);
            SetupArtifact<Artifact>(product, ShoppingMallArtifactTypes.Product, Rooms["shop"], grabbable: true);
        }
    }

    // Seats A1..C8 numbered from left to right as seen from the audience (spec § 5.8, § 9.1)
    private static void RenameSeats(string row, Transform left, Transform right)
    {
        var seats = new List<Transform>();
        var approaches = new List<Transform>();
        foreach (var block in new[] { left, right })
        {
            foreach (var t in block.GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("SeatApproach")) approaches.Add(t);
                else if (t.name.StartsWith("Seat")) seats.Add(t);
            }
        }
        seats = seats.OrderBy(t => t.position.x).ToList();
        approaches = approaches.OrderBy(t => t.position.x).ToList();
        for (var i = 0; i < seats.Count; i++) seats[i].name = $"{row}{i + 1}";
        for (var i = 0; i < approaches.Count; i++) approaches[i].name = $"{row}{i + 1}Approach";
    }

    // ---------------- Artifacts ----------------
    // Adds the artifact component, with tag and layer Artifact, the artifact type and the
    // room that contains it (roomNode). The Java class is <type>Artifact if it exists under
    // mind/src/jacaunity/env or mind/src/env, otherwise GrabbableArtifact (grabbable) or GenericArtifact.
    private static T SetupArtifact<T>(Transform t, string type, GameObject room, bool grabbable = false)
        where T : Artifact
    {
        if (t == null) return null;
        var go = t.gameObject;
        go.tag = "Artifact";
        go.layer = LayerMask.NameToLayer("Artifact");
        var artifact = go.AddComponent<T>();
        var so = new SerializedObject(artifact);
        so.FindProperty("artifactType").stringValue = type;
        so.FindProperty("isGrabbable").boolValue = grabbable;
        so.FindProperty("roomNode").objectReferenceValue = room;
        so.ApplyModifiedPropertiesWithoutUndo();
        return artifact;
    }

    // Sliding door (spec § 5.9): DoorVarcoScript (door between two graph nodes),
    // DoorVarcoArtifactBridge (link with the DoorArtifact the explorer creates) and
    // SlidingDoorDriver. Layer "doors", so that the explorer's vision cone sees it;
    // a trigger in the opening is what the cone hits. Not tagged Artifact.
    private static void SetupSlidingDoor(Transform door, GameObject front, GameObject back)
    {
        if (door == null) return;
        SetLayer(door.gameObject, LayerMask.NameToLayer("doors"));
        var trigger = door.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.15f, 0f);
        trigger.size = new Vector3(1.5f, 2.3f, 0.4f);

        var script = door.gameObject.AddComponent<DoorVarcoScript>();
        script.elementType = DoorVarcoScript.ElementType.Door;
        script.isOpen = false;
        script.isLocked = false;
        script.roomFront = front;
        script.roomBack = back;
        door.gameObject.AddComponent<DoorVarcoArtifactBridge>().doorScript = script;
        door.gameObject.AddComponent<SlidingDoorDriver>();

        // The leaves are left out of the NavMesh bake: otherwise the closed door would cut
        // the path between the two rooms. Whether the door lets agents through is up to
        // DoorVarcoScript / SlidingDoorDriver at runtime.
        foreach (var t in door.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Leaf") && !t.name.EndsWith("Open"))
                t.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
    }

    // ---------------- Navigation (topological movement) ----------------
    // Graph nodes: one trigger volume per room on the RoomNode layer, named like the node.
    // The transform sits on the floor in the middle of the room.
    private static void BuildRoomNodes(Transform navigation)
    {
        Rooms.Clear();
        var nodes = Group(navigation, "RoomNodes");
        var ground = Group(nodes, "GroundFloor");
        var first = Group(nodes, "FirstFloor");
        var y = FloorHeight;
        var h = FloorHeight;
        const float w = HalfWidth;
        var corridorZ = (RoomsDepth + CinemaStart) / 2f;
        var corridorDepth = CinemaStart - RoomsDepth;

        RoomNode(ground, "entrance", new Vector3(0f, 0f, -3f), new Vector3(12f, 2.8f, 6f));
        RoomNode(ground, "lobby", new Vector3(0f, 0f, Depth / 2f), new Vector3(2f * w, 2.8f, Depth));
        // corridor1 includes the stairwell, which is open towards it
        var corridor = RoomNode(first, "corridor1", new Vector3(0f, y, corridorZ), new Vector3(2f * w, h, corridorDepth));
        AddVolume(corridor, new Vector3((ShopEnd + w) / 2f, y, RoomsDepth / 2f), new Vector3(w - ShopEnd, h, RoomsDepth));
        RoomNode(first, "arcade", new Vector3(-w / 2f, y, RoomsDepth / 2f), new Vector3(w, h, RoomsDepth));
        RoomNode(first, "shop", new Vector3(2.8f, y, 6f), new Vector3(ShopEnd, h, RoomsDepth))
            .GetComponent<BoxCollider>().center = new Vector3(ShopEnd / 2f - 2.8f, h / 2f, RoomsDepth / 2f - 6f);
        RoomNode(first, "cinema", new Vector3(0f, y, (CinemaStart + Depth) / 2f), new Vector3(2f * w, h, Depth - CinemaStart));
    }

    // Graph node of a room: a trigger volume on the RoomNode layer, registered by name.
    private static GameObject RoomNode(Transform parent, string name, Vector3 floorCenter, Vector3 size)
    {
        var go = new GameObject(name) { layer = LayerMask.NameToLayer("RoomNode") };
        go.transform.SetParent(parent, false);
        go.transform.position = floorCenter;
        AddVolume(go, floorCenter, size);
        Rooms[name] = go;
        return go;
    }

    // Trigger box with its base centred on floorCenter (world position)
    private static void AddVolume(GameObject room, Vector3 floorCenter, Vector3 size)
    {
        var box = room.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = room.transform.InverseTransformPoint(floorCenter) + new Vector3(0f, size.y / 2f, 0f);
        box.size = size;
    }

    // Corridor with its poles, open passages, stairs connector and BuildingGraph
    private static void BuildNavigationLinks(Transform navigation, Transform stairsModel)
    {
        var y = FloorHeight;

        // ---- Corridor: CorridorData + CorridorArtifactBridge, two poles at the ends (layer "corridors").
        // The corridor id is the name of its node (corridorNode), not of this object.
        var corridors = Group(navigation, "Corridors");
        var corridor = new GameObject("Corridor_corridor1") { layer = LayerMask.NameToLayer("corridors") };
        corridor.transform.SetParent(corridors, false);
        var corridorZ = (RoomsDepth + CinemaStart) / 2f;
        corridor.transform.position = new Vector3(0f, y, corridorZ);
        corridor.AddComponent<CorridorData>().corridorNode = Rooms["corridor1"];
        corridor.AddComponent<CorridorArtifactBridge>();
        foreach (var (pole, x) in new[] { ("Pole_1_corridor1", -HalfWidth + 0.7f), ("Pole_2_corridor1", HalfWidth - 0.7f) })
        {
            var go = new GameObject(pole) { layer = LayerMask.NameToLayer("corridors") };
            go.transform.SetParent(corridor.transform, false);
            go.transform.position = new Vector3(x, y, corridorZ);
            go.AddComponent<CorridorPoleScript>();
        }

        // ---- Open passages (varchi) from corridor 1 into arcade and shop; forward points into the room
        var passages = Group(navigation, "Passages");
        Passage(passages, "varco_arcade_corridor1", new Vector3(ArcadeDoorX, y, RoomsDepth), 180f, 2f, 2.4f, Rooms["arcade"], Rooms["corridor1"]);
        Passage(passages, "varco_shop_corridor1", new Vector3(ShopDoorX, y, RoomsDepth), 180f, 2f, 2.4f, Rooms["shop"], Rooms["corridor1"]);

        // ---- Stairs connector stairs_0_1 (spec § 2, § 5.6): ends at the model's BottomNode / TopNode
        var connectors = Group(navigation, "Connectors");
        var stairs = new GameObject("stairs_0_1");
        stairs.transform.SetParent(connectors, false);
        var bottomPoint = Child(stairsModel, "BottomNode");
        var topPoint = Child(stairsModel, "TopNode");
        if (bottomPoint == null || topPoint == null)
            Debug.LogError("[ShoppingMall] BottomNode / TopNode not found on the Stairs model");
        var bottom = ConnectorEnd(stairs, "stairs_0_1_Bottom", bottomPoint != null ? bottomPoint.position : new Vector3(StairsX, 0f, 2.4f), 1);
        var top = ConnectorEnd(stairs, "stairs_0_1_Top", topPoint != null ? topPoint.position : new Vector3(StairsX, y, 9.6f), 0);

        // ---- BuildingGraph: floors, their rooms and the connectors (read by the explorer)
        var graph = new GameObject("BuildingGraph").AddComponent<BuildingGraph>();
        graph.transform.SetParent(navigation, false);
        graph.transform.SetSiblingIndex(0);
        graph.floors.Add(new FloorNode
        {
            floorIndex = 0, floorName = "GroundFloor", spawnObject = Rooms["entrance"],
            roomObjects = new List<GameObject> { Rooms["entrance"], Rooms["lobby"] }
        });
        graph.floors.Add(new FloorNode
        {
            floorIndex = 1, floorName = "FirstFloor", spawnObject = Rooms["corridor1"],
            roomObjects = new List<GameObject> { Rooms["corridor1"], Rooms["arcade"], Rooms["shop"], Rooms["cinema"] }
        });
        graph.connectors.Add(new VerticalConnector
        {
            type = VerticalConnector.ConnectorType.Stairs, idObject = stairs,
            floorFrom = 0, floorTo = 1, bidirectional = true, costUp = 2f, costDown = 1f,
            triggerStartObject = bottom, triggerEndObject = top
        });
    }

    // Open passage (Varco) between two rooms, on the doors layer, with its DoorVarcoScript.
    private static void Passage(Transform parent, string name, Vector3 pos, float yaw, float width, float height,
        GameObject front, GameObject back)
    {
        var go = new GameObject(name) { layer = LayerMask.NameToLayer("doors") };
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, height / 2f, 0f);
        box.size = new Vector3(width, height, 0.3f);
        var script = go.AddComponent<DoorVarcoScript>();
        script.elementType = DoorVarcoScript.ElementType.Varco;
        script.isOpen = true;
        script.roomFront = front;
        script.roomBack = back;
        go.AddComponent<DoorVarcoArtifactBridge>().doorScript = script;
    }

    // One end of the stairs: VerticalConnectorScript adds its trigger sphere at Play
    private static GameObject ConnectorEnd(GameObject connector, string name, Vector3 pos, int targetFloor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(connector.transform, false);
        go.transform.position = pos;
        var script = go.AddComponent<VerticalConnectorScript>();
        script.connectorIdObject = connector;
        script.connectorType = VerticalConnector.ConnectorType.Stairs;
        script.targetFloor = targetFloor;
        return go;
    }

    // NavMesh of the whole building (render meshes of Environment and Artifacts),
    // saved next to the scene in Scenes/ShoppingMall/NavMesh.asset
    private static void BakeNavMesh(Transform navigation)
    {
        var go = new GameObject("NavMesh");
        go.transform.SetParent(navigation, false);
        go.transform.SetSiblingIndex(1);
        var surface = go.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surface.BuildNavMesh();
        CheckNavMesh();

        var folder = Path.GetDirectoryName(ScenePath)!.Replace('\\', '/') + "/ShoppingMall";
        EnsureFolder(folder);
        var path = folder + "/NavMesh.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(surface.navMeshData, path);
        Debug.Log($"[ShoppingMall] NavMesh baked: {path}");
    }

    // Logs whether agents can walk between rooms on the baked NavMesh, stairs included
    private static void CheckNavMesh()
    {
        var path = new NavMeshPath();
        foreach (var (from, to) in new[] { ("entrance", "lobby"), ("lobby", "corridor1"), ("corridor1", "arcade"),
                     ("corridor1", "shop"), ("corridor1", "cinema"), ("entrance", "cinema") })
        {
            if (!NavMesh.SamplePosition(Rooms[from].transform.position, out var a, 3f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(Rooms[to].transform.position, out var b, 3f, NavMesh.AllAreas))
            {
                Debug.LogError($"[ShoppingMall] NavMesh check {from} -> {to}: no NavMesh near the node");
                continue;
            }
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            var length = 0f;
            for (var i = 1; i < path.corners.Length; i++) length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            var end = path.corners.Length > 0 ? path.corners[^1] : a.position;
            var log = $"[ShoppingMall] NavMesh check {from} -> {to}: {path.status}, {length:F1} m (from {a.position} to {b.position}, ends at {end})";
            if (path.status == NavMeshPathStatus.PathComplete) Debug.Log(log);
            else Debug.LogError(log);
        }
    }

    // ---------------- User ----------------
    // The VR user as in GamingRoom.unity: XR Interaction Manager, InputActionManager,
    // XR Origin (XR Rig) with VRGazeInteraction and a capsule collider on its camera,
    // XR Device Simulator, AppVoiceExperience (Wit.ai voice) and the EventSystem.
    // It starts on the entrance plaza, facing the door.
    private static void BuildUser(Transform user)
    {
        new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>().transform.SetParent(user, false);

        var inputManager = new GameObject("InputActionManager").AddComponent<InputActionManager>();
        inputManager.transform.SetParent(user, false);
        var actions = FindAsset<InputActionAsset>("XRI Default Input Actions", ".inputactions");
        if (actions != null) inputManager.actionAssets = new List<InputActionAsset> { actions };
        else Debug.LogWarning("[ShoppingMall] XRI Default Input Actions not found (XR Interaction Toolkit Starter Assets sample)");

        var voice = new GameObject("AppVoiceExperience").AddComponent<AppVoiceExperience>();
        voice.transform.SetParent(user, false);
        var witConfig = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(VoiceConfigGuid));
        if (witConfig == null)
        {
            var guid = AssetDatabase.FindAssets("t:WitConfiguration").FirstOrDefault();
            if (guid != null) witConfig = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(guid));
        }
        if (witConfig != null)
        {
            var so = new SerializedObject(voice);
            so.FindProperty("witRuntimeConfiguration.witConfiguration").objectReferenceValue = witConfig;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else Debug.LogWarning("[ShoppingMall] No Wit configuration found for AppVoiceExperience");

        var origin = InstantiatePrefab("XR Origin (XR Rig)", user);
        if (origin != null)
        {
            origin.transform.SetPositionAndRotation(new Vector3(0f, 0f, -3.5f), Quaternion.identity);
            var cam = Child(origin.transform, "Main Camera");
            if (cam != null)
            {
                cam.tag = "MainCamera";
                var capsule = cam.gameObject.AddComponent<CapsuleCollider>();
                capsule.radius = 0.31f;
                capsule.height = 1f;
                cam.gameObject.AddComponent<VRGazeInteraction>().appVoiceExperience = voice;
            }
        }
        InstantiatePrefab("XR Device Simulator", user);

        var events = new GameObject("EventSystem");
        events.transform.SetParent(user, false);
        events.AddComponent<EventSystem>();
        events.AddComponent<InputSystemUIInputModule>();
    }

    // Wit.ai configuration used by GamingRoom.unity (Assets/voiceApp.asset)
    private const string VoiceConfigGuid = "f30f70c6ac12c4e7893530e6ecafe3a0";

    // Prefab of the XR Interaction Toolkit samples, found by file name
    private static GameObject InstantiatePrefab(string fileName, Transform parent)
    {
        var path = AssetDatabase.FindAssets($"t:Prefab {fileName.Split(' ')[0]}")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == fileName);
        if (path == null)
        {
            Debug.LogWarning($"[ShoppingMall] Prefab '{fileName}' not found: import the XR Interaction Toolkit samples");
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent.gameObject.scene);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static T FindAsset<T>(string fileName, string extension) where T : Object
    {
        var path = AssetDatabase.FindAssets(fileName)
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileName(p) == fileName + extension);
        return path == null ? null : AssetDatabase.LoadAssetAtPath<T>(path);
    }

    // ---------------- Start-up objects ----------------
    // The same objects as the RunGame / envManager prefabs of "Your First Scene",
    // created from their components so that the example doesn't depend on assets
    // outside the library.
    private static void BuildStartupObjects(Transform system)
    {
        // Configures the .jcm file, opens the WebSocket servers and starts JaCaMo on Play
        var run = new GameObject("RunGame");
        run.transform.SetParent(system, false);
        run.AddComponent<UnityMainThreadDispatcher>();
        run.AddComponent<RunJacamo>();

        // Environment manager: artifact searches, path of the .jcm file, place positions
        var env = new GameObject("envManager") { tag = "Artifact" };
        env.transform.SetParent(system, false);
        var positions = env.AddComponent<script.environment.NodesPositionFinder>();
        var manager = env.AddComponent<EnvironmentManagerArtifact>();
        manager.jcmFilePath = JcmFilePath;
        manager.placesPositionFinder = positions;
        var so = new SerializedObject(manager);
        so.FindProperty("artifactType").stringValue = ArtifactTypes.EnvManager;
        so.ApplyModifiedPropertiesWithoutUndo();

        // ChatBDI: lets the VR user talk to the agents (port 8080)
        var chat = new GameObject("ChatBDI");
        chat.transform.SetParent(system, false);
        chat.AddComponent<ChatBDIConfigurator>();
        chat.AddComponent<chatBdiConnetor>();
    }

    // ---------------- Lights ----------------
    private static void BuildLighting(Transform environment)
    {
        var lights = Group(environment, "Lights");

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.transform.SetParent(lights, false);
        sun.type = LightType.Directional;
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);

        // Ceiling lights: a point light just below each ceiling panel, on a ~5 m grid.
        // Ground floor ceiling (slab underside) at 2.8 m, first floor ceiling at 6 m.
        var warm = new Color(1f, 0.96f, 0.9f);
        var neutral = new Color(1f, 0.98f, 0.95f);
        var ground = Group(lights, "GroundFloor");
        foreach (var x in new[] { -9f, -4.5f, 0f, 4.5f })
        foreach (var z in new[] { 2.5f, 7.5f, 12.5f, 17.5f, 22.5f })
            CeilingLight(ground, $"Lobby_{x}_{z}", new Vector3(x, 2.8f, z), 8f, 1.6f, warm);
        foreach (var z in new[] { 12.5f, 17.5f, 22.5f })                                         // beyond the stairs
            CeilingLight(ground, $"Lobby_East_{z}", new Vector3(StairsX, 2.8f, z), 8f, 1.6f, warm);
        CeilingLight(ground, "Lobby_Entrance_E", new Vector3(StairsX, 2.8f, 1.2f), 6f, 1.6f, warm);

        var first = Group(lights, "FirstFloor");
        foreach (var x in new[] { -9f, -3f })
        foreach (var z in new[] { 3f, 8f })
            CeilingLight(first, $"Arcade_{x}_{z}", new Vector3(x, 6f, z), 7f, 2.0f, new Color(0.85f, 0.82f, 1f));
        foreach (var x in new[] { 1.8f, 5.2f })
        foreach (var z in new[] { 3f, 8f })
            CeilingLight(first, $"Shop_{x}_{z}", new Vector3(x, 6f, z), 7f, 2.2f, neutral);
        CeilingLight(first, "Stairwell_S", new Vector3(StairsX, 6f, 1.5f), 6f, 1.8f, neutral);
        CeilingLight(first, "Stairwell_N", new Vector3(StairsX, 6f, 6.5f), 8f, 2.2f, neutral);
        foreach (var x in new[] { -9f, -4.5f, 0f, 4.5f, 9f })
        foreach (var z in new[] { RoomsDepth + 1.5f, CinemaStart - 1.5f })
            CeilingLight(first, $"Corridor_{x}_{z}", new Vector3(x, 6f, z), 6f, 2.0f, neutral);
        foreach (var x in new[] { -7f, 0f, 7f })
        foreach (var z in new[] { 19.5f, 23.5f })
            CeilingLight(first, $"Cinema_{x}_{z}", new Vector3(x, 6f, z), 7f, 1.8f, new Color(1f, 0.88f, 0.75f));

        // Bright ambient, so that nothing is left in the dark (point lights don't cast shadows here)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.80f, 0.80f, 0.82f);
        RenderSettings.ambientEquatorColor = new Color(0.70f, 0.69f, 0.68f);
        RenderSettings.ambientGroundColor = new Color(0.45f, 0.44f, 0.43f);
    }

    // ========================================================
    // 4. PREVIEWS
    // ========================================================
    // firstFloor: the first-floor groups, hidden for the ground floor top-down view
    private static void RenderPreviews(GameObject[] firstFloor, GameObject ceiling)
    {
        Directory.CreateDirectory(PreviewDir);

        foreach (var go in firstFloor) go.SetActive(false);
        RenderTopDown("GroundFloor_TopDown", new Vector3(0f, 25f, 10f), 17f);
        foreach (var go in firstFloor) go.SetActive(true);

        // The ceiling is hidden only for the views from above
        ceiling?.SetActive(false);
        RenderTopDown("FirstFloor_TopDown", new Vector3(0f, 30f, 13f), 14.5f);
        RenderView("Overview", new Vector3(-19f, 17f, -14f), new Vector3(0f, 2f, 12f));
        ceiling?.SetActive(true);

        RenderView("Outside", new Vector3(-16f, 2.5f, -12f), new Vector3(0f, 2.5f, 6f));
        RenderView("Entrance", new Vector3(-1f, 1.8f, -3.5f), new Vector3(1f, 0.8f, 7f));
        RenderView("Lobby", new Vector3(-10.5f, 2.2f, 1f), new Vector3(2f, 0.8f, 8f));
        RenderView("Lobby_North", new Vector3(10.5f, 2.2f, 25f), new Vector3(-2f, 0.8f, 10f));
        RenderView("Shop", new Vector3(6.4f, 4.8f, 10.4f), new Vector3(0.8f, 3.8f, 5f));
        RenderView("Shop_Checkout", new Vector3(1.2f, 4.7f, 10.2f), new Vector3(4.6f, 3.7f, 2.4f));
        RenderView("Shop_Shelves", new Vector3(3.6f, 4.5f, 5.7f), new Vector3(0.3f, 4.1f, 5.7f));
        RenderView("Arcade", new Vector3(-1.2f, 5f, 10.4f), new Vector3(-7f, 3.8f, 1.5f));
        RenderView("Cinema", new Vector3(-10.5f, 5.2f, 17.8f), new Vector3(0f, 4f, 24f));
        RenderView("Corridor", new Vector3(11f, 4.7f, 14f), new Vector3(-8f, 4.2f, 14f));
        RenderView("Corridor_West", new Vector3(-11f, 4.7f, 12f), new Vector3(8f, 4.2f, 15f));
        RenderView("Stairs", new Vector3(5f, 2.2f, 1.2f), new Vector3(StairsX, 2.0f, 7f));
    }

    // Top-down orthographic preview image.
    private static void RenderTopDown(string name, Vector3 pos, float size)
    {
        var cam = PreviewCamera();
        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Capture(cam, name, 1400, 1400);
    }

    // Perspective preview image from pos towards lookAt.
    private static void RenderView(string name, Vector3 pos, Vector3 lookAt)
    {
        var cam = PreviewCamera();
        cam.fieldOfView = 60f;
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation(lookAt - pos);
        Capture(cam, name, 1600, 900);
    }

    // Temporary camera for the previews.
    private static Camera PreviewCamera()
    {
        var go = new GameObject("_PreviewCamera");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.72f, 0.80f, 0.88f);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        return cam;
    }

    // Renders the camera to a PNG in Library/ShoppingMallPreviews and removes the camera.
    private static void Capture(Camera cam, string name, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        cam.Render();
        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = previous;
        File.WriteAllBytes(Path.Combine(PreviewDir, name + ".png"), tex.EncodeToPNG());
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(cam.gameObject);
    }

    // ========================================================
    // HELPERS
    // ========================================================
    private static Transform Group(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    // Instance of a prefab under parent, with name, position and yaw; null if the prefab is missing.
    private static Transform Place(Dictionary<string, GameObject> prefabs, string prefab, Transform parent,
        string name, Vector3 position, float yaw)
    {
        if (!prefabs.TryGetValue(prefab, out var asset))
        {
            Debug.LogError($"[ShoppingMall] Missing prefab {prefab}");
            return null;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent.gameObject.scene);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return go.transform;
    }

    // Places a prefab on a reference point of another model (position and rotation)
    private static void PlaceAt(Dictionary<string, GameObject> prefabs, string prefab, Transform parent,
        string name, Transform point)
    {
        if (point == null)
        {
            Debug.LogError($"[ShoppingMall] Missing reference point for {name}");
            return;
        }
        var t = Place(prefabs, prefab, parent, name, point.position, 0f);
        if (t != null) t.rotation = Quaternion.Euler(0f, point.eulerAngles.y, 0f);
    }

    // Existing project prefab (arcade games): bottom on the floor, centred on the position
    // and roomNode set on all its artifacts
    private static void PlaceExisting(Transform parent, string prefab, Vector3 position, float yaw, GameObject room)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{ArcadePrefabsDir}/{prefab}.prefab");
        if (asset == null)
        {
            Debug.LogWarning($"[ShoppingMall] Arcade prefab {prefab} not found in {ArcadePrefabsDir}");
            return;
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent.gameObject.scene);
        go.name = prefab;
        go.transform.SetParent(parent, true);
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * go.transform.rotation;
        foreach (var artifact in go.GetComponentsInChildren<Artifact>(true))
        {
            var so = new SerializedObject(artifact);
            so.FindProperty("roomNode").objectReferenceValue = room;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            go.transform.position = position;
            return;
        }
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        var offset = new Vector3(position.x - b.center.x, position.y - b.min.y, position.z - b.center.z);
        go.transform.position += offset;
        Debug.Log($"[ShoppingMall] {prefab}: size {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2}");
    }

    // AnchorPoint child of an artifact, at the pose of point (where agents stand).
    private static void AddAnchorPoint(Transform artifact, Transform point)
    {
        if (artifact == null || point == null) return;
        var anchor = new GameObject("AnchorPoint").transform;
        anchor.SetParent(artifact, false);
        CopyPose(point, anchor);
    }

    // Sets the layer of the object and all its children.
    private static void SetLayer(GameObject go, int layer)
    {
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    // Copies position and rotation.
    private static void CopyPose(Transform from, Transform to)
    {
        if (from == null) return;
        to.SetPositionAndRotation(from.position, from.rotation);
    }

    // Child (at any depth) with the given name, or null.
    private static Transform Child(Transform root, string name)
    {
        if (root == null) return null;
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
    }

    // URP (Forward) lights each object with at most 4 point lights: large floors, ceilings
    // and walls are split into pieces of about TileSize metres, so every part of a room
    // is lit by the lights near it.
    private const float TileSize = 4f;

    // Box made of tiles of at most TileSize, so each piece gets its own lights.
    private static void Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
    {
        int nx = Mathf.Max(1, Mathf.CeilToInt(size.x / TileSize - 0.01f));
        int nz = Mathf.Max(1, Mathf.CeilToInt(size.z / TileSize - 0.01f));
        if (nx == 1 && nz == 1)
        {
            BoxPiece(parent, name, center, size, mat);
            return;
        }
        var group = Group(parent, name);
        var piece = new Vector3(size.x / nx, size.y, size.z / nz);
        var min = center - new Vector3(size.x, 0f, size.z) / 2f;
        for (var i = 0; i < nx; i++)
        for (var k = 0; k < nz; k++)
        {
            var c = new Vector3(min.x + piece.x * (i + 0.5f), center.y, min.z + piece.z * (k + 0.5f));
            BoxPiece(group, $"{name}_{i}_{k}", c, piece, mat);
        }
    }

    // One cube with the material and a collider.
    private static void BoxPiece(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
    }

    // Floor or ceiling slab over a rectangle, with its top at y.
    private static void SlabRect(Transform parent, string name, float x0, float x1, float z0, float z1, float y,
        Material mat, float thickness = SlabThickness)
    {
        Box(parent, name, new Vector3((x0 + x1) / 2f, y, (z0 + z1) / 2f), new Vector3(x1 - x0, thickness, z1 - z0), mat);
    }

    // Opening in a wall: from Bottom to Top (metres above the wall base), Width wide,
    // centred at Center along the wall. Windows have a sill, glass and a frame.
    private readonly struct Opening
    {
        public readonly float Center, Width, Bottom, Top;
        public readonly bool IsWindow;
        // Opening centred at center along the wall.
        public Opening(float center, float width, float bottom, float top, bool isWindow)
        {
            Center = center; Width = width; Bottom = bottom; Top = top; IsWindow = isWindow;
        }
    }

    private static Opening Door(float center, float width, float height) => new(center, width, 0f, height, false);
    private static Opening Window(float center, float width, float sill = 0.9f, float top = 2.4f) => new(center, width, sill, top, true);

    // Wall along X at depth z, from x0 to x1
    private static void WallX(Transform parent, string name, float z, float x0, float x1, float y0, float h,
        float thickness, Material mat, params Opening[] openings)
    {
        Wall(parent, name, x0, x1, y0, h, thickness, mat, openings,
            (u, size) => new Vector3(u, 0f, z), size => new Vector3(size.x, size.y, size.z));
    }

    // Wall along Z at x, from z0 to z1
    private static void WallZ(Transform parent, string name, float x, float z0, float z1, float y0, float h,
        float thickness, Material mat, params Opening[] openings)
    {
        Wall(parent, name, z0, z1, y0, h, thickness, mat, openings,
            (u, size) => new Vector3(x, 0f, u), size => new Vector3(size.z, size.y, size.x));
    }

    // Builds a wall along an axis u from u0 to u1. at(u) gives the position on the wall's line;
    // orient turns a size (along, height, across) into world axes.
    private static void Wall(Transform parent, string name, float u0, float u1, float y0, float h, float thickness,
        Material mat, Opening[] openings, System.Func<float, Vector3, Vector3> at, System.Func<Vector3, Vector3> orient)
    {
        var cur = u0;
        var i = 0;
        // One solid piece of the wall between a and b, from bottom to top.
        void Piece(string n, float a, float b, float bottom, float top)
        {
            if (b - a < 0.001f || top - bottom < 0.001f) return;
            var size = new Vector3(b - a, top - bottom, thickness);
            var c = at((a + b) / 2f, size) + Vector3.up * (y0 + (bottom + top) / 2f);
            Box(parent, n, c, orient(size), mat);
        }
        foreach (var o in openings.OrderBy(o => o.Center))
        {
            float a = o.Center - o.Width / 2f, b = o.Center + o.Width / 2f;
            Piece($"{name}_{i++}", cur, a, 0f, h);                    // wall up to the opening
            Piece($"{name}_Sill{i++}", a, b, 0f, o.Bottom);          // under a window
            Piece($"{name}_Lintel{i++}", a, b, o.Top, h);            // above the opening
            if (o.IsWindow)
                WindowPane(parent, $"{name}_Window{i++}", at(o.Center, Vector3.zero) + Vector3.up * y0,
                    o.Width, o.Bottom, o.Top, thickness, orient);
            cur = b;
        }
        Piece($"{name}_{i}", cur, u1, 0f, h);
    }

    // Glass with a thin frame and, on wide windows, a mullion in the middle
    private static void WindowPane(Transform parent, string name, Vector3 basePos, float width, float bottom, float top,
        float thickness, System.Func<Vector3, Vector3> orient)
    {
        var glass = StructureMat("WindowGlass", new Color(0.75f, 0.86f, 0.92f), 0.95f);
        MakeTransparent(glass, 0.18f);                                // StructureMat resets the alpha
        EditorUtility.SetDirty(glass);
        var frame = StructureMat("WindowFrame", new Color(0.30f, 0.31f, 0.33f), 0.5f, 0.6f);
        var group = Group(parent, name);
        var height = top - bottom;
        var centre = basePos + Vector3.up * (bottom + height / 2f);
        const float f = 0.05f;

        var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pane.name = "Glass";
        pane.transform.SetParent(group, false);
        pane.transform.position = centre;
        pane.transform.localScale = orient(new Vector3(width, height, 0.02f));
        var r = pane.GetComponent<MeshRenderer>();
        r.sharedMaterial = glass;
        r.shadowCastingMode = ShadowCastingMode.Off;                  // let the sun in

        var along = orient(Vector3.right).normalized;
        var depth = thickness + 0.02f;
        BoxPiece(group, "Frame_Top", centre + Vector3.up * (height / 2f - f / 2f), orient(new Vector3(width, f, depth)), frame);
        BoxPiece(group, "Frame_Bottom", centre - Vector3.up * (height / 2f - f / 2f), orient(new Vector3(width, f, depth)), frame);
        BoxPiece(group, "Frame_Left", centre - along * (width / 2f - f / 2f), orient(new Vector3(f, height, depth)), frame);
        BoxPiece(group, "Frame_Right", centre + along * (width / 2f - f / 2f), orient(new Vector3(f, height, depth)), frame);
        if (width > 1.8f)
            BoxPiece(group, "Mullion", centre, orient(new Vector3(f, height, depth)), frame);
    }

    // Light panel on the ceiling (emissive) with a point light just below it
    private static void CeilingLight(Transform parent, string name, Vector3 ceilingPos, float range, float intensity, Color color)
    {
        var panelMat = StructureMat("LightPanel", Color.white, 0.2f);
        if (!panelMat.IsKeywordEnabled("_EMISSION"))
        {
            panelMat.EnableKeyword("_EMISSION");
            panelMat.SetColor("_EmissionColor", new Color(1f, 0.97f, 0.9f) * 1.6f);
            panelMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(panelMat);
        }
        BoxPiece(parent, $"Panel_{name}", ceilingPos - new Vector3(0f, 0.015f, 0f), new Vector3(0.6f, 0.03f, 0.6f), panelMat);
        PointLight(parent, name, ceilingPos - new Vector3(0f, 0.6f, 0f), range, intensity, color);
    }

    // Point light under parent.
    private static void PointLight(Transform parent, string name, Vector3 pos, float range, float intensity, Color color)
    {
        var light = new GameObject($"Light_{name}").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.position = pos;
        light.type = LightType.Point;
        light.range = range;
        light.intensity = intensity;
        light.color = color;
    }

    // Material of the building structure, created once and saved in Materials.
    private static Material StructureMat(string name, Color color, float smoothness, float metallic = 0f)
    {
        var key = "Structure_" + name;
        if (StructureMaterials.TryGetValue(key, out var cached) && cached != null) return cached;

        var path = $"{MaterialsDir}/{key}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        StructureMaterials[key] = mat;
        return mat;
    }

    // Name usable as a file name.
    private static string SafeName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name.Replace('&', '_');
    }

    // Creates the asset folder and its parents if missing.
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
