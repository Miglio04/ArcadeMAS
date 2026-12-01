# Shopping Mall Example

A two-floor shopping mall, built to use every JaCa-Unity feature in one scenario: info point, shop with checkout, arcade, cinema with showtimes board, automatic sliding doors and wide stairs.

**Scene:** `Scenes/ShoppingMall.unity` · **MAS file:** `mind/src/env/jacaunity/examples/shoppingmall/mall.jcm`

## Status

The scene is set up on the Unity side: building, VR user, every artifact with its type, tag and room node, and the objects for topological movement. The scripts of the new artifacts are **empty** for now and their Java classes are not written yet, so Unity writes them in `mall.jcm` as `GenericArtifact` (products as `GrabbableArtifact`). The agents are not in the scene yet.

## Hierarchy

| Root object | Contents |
|---|---|
| `System` | `RunGame` (`RunJacamo`, `UnityMainThreadDispatcher`), `envManager` (type `EnvManager`, `NodesPositionFinder`, *Jcm File Path* pointing at `mall.jcm`), `ChatBDI` |
| `User` | The VR user, as in `GamingRoom.unity`: `XR Interaction Manager`, `InputActionManager`, `XR Origin (XR Rig)` (`VRGazeInteraction` and a capsule collider on its camera), `XR Device Simulator`, `AppVoiceExperience`, `EventSystem` |
| `Environment` | Static objects, by floor and room: walls, floors, ceiling, furniture without behaviour (`InfoPointDesk`, `Stairs`), signs, queue markers, stanchions, `Lights` |
| `Artifacts` | Objects agents interact with, by floor and room (table below) |
| `Navigation` | Topological movement: `BuildingGraph`, `NavMesh`, `RoomNodes` (one trigger per graph node, layer `RoomNode`), `Corridors` (`corridor1` with its poles), `Passages` (open passages into arcade and shop), `Connectors` (`stairs_0_1`) |

Groups in `Environment` and `Artifacts` have capitalised names (`Lobby`, `Shop`); the lower-case names (`lobby`, `shop`) belong only to the graph nodes in `Navigation`, which agents find by name.

## Layout and NavMesh

Building 24 × 26 m, two 3 m floors; on the first floor `corridor1` is 6 m wide. Windows on the exterior walls (not in the cinema), lawn around the building. The NavMesh (agent radius 0.3 m, height 2 m, slope 60°, step 0.75 m) covers both floors: the stairs are a walkable ramp under the slab opening. Door leaves, signs, floor stickers and the lawn are left out of the bake with `NavMeshModifier`; the builder logs a path check between the rooms after baking.

## Artifacts

| Object | Script | Type | Room node |
|---|---|---|---|
| `showtimesBoard` | `ShowtimesBoardScript` (library, empty) | `ShowtimesBoard` | `lobby` |
| `Shelf`, `Shelf2` | `Scripts/ShelfScript` (empty) | `Shelf` | `shop` |
| `tshirt`, `jeans`, `cap`, `tshirt_2`, … (children of the shelves) | `Artifact`, *Is Grabbable* | `Product` | `shop` |
| `Checkout` | `Scripts/CheckoutScript` (empty) | `Checkout` | `shop` |
| `counterSpot` | `SnapPointArtifact` | `SnapPoint` | `shop` |
| `cinemaHall` | `Scripts/CinemaHallScript` (empty) | `CinemaHall` | `cinema` |
| `TokenMachine`, `Pacman`, `Tetris`, `Breakout` | Arcade example | `TokenMachine`, `SinglePlayerGame` | `arcade` |
| `entranceDoor`, `cinemaDoor` | `DoorVarcoScript`, `DoorVarcoArtifactBridge`, `SlidingDoorDriver` (library, empty) | – (not tagged `Artifact`: the explorer creates the `DoorArtifact`) | `roomFront` / `roomBack`: `entrance`/`lobby`, `corridor1`/`cinema` |

## Rooms

| Floor | Room (graph node) | Contents |
|---|---|---|
| Ground (y 0) | `entrance` | Forecourt, sliding door `entranceDoor` |
| | `lobby` | `InfoPointDesk` with waiting marker, `showtimesBoard` (with `AnchorPoint`), `Stairs` to the first floor |
| First (y 3) | `corridor1` | Links all rooms; hanging signs |
| | `arcade` | `Pacman`, `Tetris`, `Breakout`, `TokenMachine` (from the Arcade example) |
| | `shop` | Two shelves on the wall to the right of the entrance (`Shelf`, `Shelf2`), each with 6 t-shirts, 6 jeans and 4 caps (`tshirt`, `tshirt_2`, …); `Checkout` near the back of the shop, with queue markers towards the entrance, stanchions and `counterSpot` |
| | stairwell (part of `corridor1`) | Stair opening with railing |
| | `cinema` | `cinemaDoor`; `cinemaHall` with screen, 24 seats (`A1`–`C8`, approach points `A1Approach`–`C8Approach`) and `AnchorPoint` |

## Run it

1. Open `Scenes/ShoppingMall.unity` and press **Play**. Unity rewrites `mall.jcm` with the artifacts and agents in the scene.
2. In the `mind` folder run:

    ```bash
    ./gradlew run -Pjcm=src/env/jacaunity/examples/shoppingmall/mall.jcm
    ```

Always start Unity first: the Java artifacts connect to the Unity scene.

## Folders

| Folder | Contents |
|---|---|
| `Scenes/` | `ShoppingMall.unity`, and `ShoppingMall/NavMesh.asset` (baked NavMesh) |
| `Scripts/` | Unity bodies of the example's artifacts: `ShelfScript`, `CheckoutScript`, `CinemaHallScript` (empty for now) |
| `Models/` | The 22 FBX models made in Blender, with `Textures/` |
| `Materials/` | Materials extracted from the models (URP Lit; signs and screens emissive, glass transparent) and the building materials (`Structure_*`) |
| `Prefabs/` | One prefab per model, with colliders (none on signs and floor markers; frame only on the sliding door) |
| `Editor/` | `ShoppingMallSceneBuilder`: rebuilds materials, prefabs and scene |

## Rebuild the scene

*JaCa-Unity › Examples › Rebuild Shopping Mall Scene* recreates materials, prefabs and the scene from the models, bakes the NavMesh and saves preview images in `Library/ShoppingMallPreviews`. The scene you have open is not touched. Changes made by hand to `ShoppingMall.unity` are lost when you rebuild.

## Requirements

Besides the library: URP, TextMesh Pro essential resources, AI Navigation, the XR Interaction Toolkit samples *Starter Assets* and *XR Device Simulator*, and the Meta Voice SDK. The builder links `AppVoiceExperience` to the project's Wit configuration (`voiceApp.asset`) if it finds one.
