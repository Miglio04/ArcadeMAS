# Arcade Example

Arcade cabinets and a token machine that agents (and the VR user) use one at a time. The Shopping Mall example uses these prefabs in its arcade room.

| Prefab | Unity body | Java artifact | What it does |
|---|---|---|---|
| `Pacman`, `Tetris`, `Breakout` | `Scripts/SinglePlayerGameScript.cs` | `examples.arcade.SinglePlayerGameArtifact` | `playGame` / `stopGame`: the screen turns on and plays the game video |
| `TokenMachine` | `Scripts/TokenMachineScript.cs`, `Scripts/TokenLocalDisplay.cs` | `examples.arcade.TokenMachineArtifact` | `incrementTokens`, `decrementTokens`, `pay`, `clearTokenMachine`: updates the token and price screens |

Both Java artifacts extend `ExclusiveAccessArtifact`: an agent that finds the artifact busy calls `requestAccess` and receives `access_granted` when it is its turn.

## Folders

| Folder | Contents |
|---|---|
| `Prefabs/` | The four artifacts above, with their `AnchorPoint` in front (local −X) |
| `Models/` | Cabinet and token machine meshes |
| `Materials/`, `Textures/` | Cabinet and token machine materials and screen textures |
| `Videos/` | Game videos played on the cabinet screens |
| `Scenes/` | `GamingRoom`, the arcade room with three player agents |
| `Scripts/` | Unity bodies of the artifacts; `PlayerAvatarScript` and `PlayerBeliefs` (budget and token price) of the player agents |
| `Editor/` | `ArcadeTopologicalSetup`, which sets up the topological movement of the arcade scene |

The Java side and `arcade.jcm` are in `mind/src/env/examples/arcade/`. The agents that play (`player.asl`) are in `mind/src/agt/examples/arcade/`.
