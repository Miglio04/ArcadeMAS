# JaCa-Unity Examples

Example scenes that come with the library. Each example has a Unity folder here and a JaCaMo folder in `mind/src/env/jacaunity/examples/`.

| Example | Unity | JaCaMo (package) | What it shows |
|---|---|---|---|
| **Arcade** | `Arcade/` | `jacaunity/examples/arcade/` (`jacaunity.examples.arcade`) | Arcade cabinets and a token machine that one agent at a time can use |
| **Shopping Mall** | `ShoppingMall/` | `jacaunity/examples/shoppingmall/` (`jacaunity.examples.shoppingmall`) | A two-floor mall with lobby, shop, arcade and cinema. It reuses the Arcade cabinets |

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
├── Scripts/     Unity bodies of the example's own artifacts
└── Editor/      editor tools of the example
```

The Java artifacts of the example are in `mind/src/env/jacaunity/examples/<example>/`, together with its `.jcm` file.
