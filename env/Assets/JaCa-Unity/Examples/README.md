# JaCa-Unity Examples

Example scenes that come with the library. Each example has a Unity folder here, a JaCaMo folder in `mind/src/env/examples/` (Java artifacts and `.jcm` file) and, when it has agents of its own, a folder in `mind/src/agt/examples/`.

| Example | Unity | JaCaMo (package) | What it shows |
|---|---|---|---|
| **Arcade** | `Arcade/` (scene `GamingRoom`) | `examples/arcade/` (`examples.arcade`), `arcade.jcm` | Arcade cabinets and a token machine that one agent at a time can use |
| **CateMiki** | `CateMiki/` (scene `CateMiki`) | `examples/catemiki/` (`examples.catemiki`), `conversations.jcm` | Shoppers that talk to each other and buy at the bar, the fruit shop and the dress shop |
| **Exploration** | `Exploration/` (scenes `GamingPlace`, `Ditta`) | `examples/exploration/`, `exploration.jcm` | Test scenes of the topological movement and of the explorer agent |
| **Grabbable** | `Grabbable/` (scenes `TestGrabbableArtifact*`) | – | Grabbable artifacts and snap points |
| **Shopping Mall** | `ShoppingMall/` (scene `ShoppingMall`) | `examples/shoppingmall/` (`examples.shoppingmall`), `mall.jcm` | A two-floor mall with lobby, shop, arcade and cinema. It reuses the Arcade cabinets |

The `jcmFilePath` of the `envManager` in `GamingRoom`, `CateMiki`, `GamingPlace` and `ShoppingMall` points to the `.jcm` file of its example. `Ditta` and the `TestGrabbableArtifact` scenes still point to files that do not exist.

## Requirements

- Universal Render Pipeline (URP).
- TextMesh Pro essential resources (*Window › TextMeshPro › Import TMP Essential Resources*), used by the token machine screens.
- The JaCaMo project in a folder named `mind` next to the Unity project (`../mind`).

## Layout of an example

```text
Examples/<Example>/
├── Scenes/      the scene to open
├── Models/      3D models (FBX) and their textures
├── Materials/   materials (URP Lit)
├── Prefabs/     one prefab per model, with colliders
├── Scripts/     Unity bodies of the example's own artifacts, agent scripts and beliefs of the example
└── Editor/      editor tools of the example
```

The Java artifacts of the example are in `mind/src/env/examples/<example>/`, together with its `.jcm` file. Its agents are in `mind/src/agt/examples/<example>/`.
