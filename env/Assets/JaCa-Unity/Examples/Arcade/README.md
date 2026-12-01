# Arcade Example

Arcade cabinets and a token machine that agents (and the VR user) use one at a time. The Shopping Mall example uses these prefabs in its arcade room.

| Prefab | Unity body | Java artifact | What it does |
|---|---|---|---|
| `Pacman`, `Tetris`, `Breakout` | `Scripts/SinglePlayerGameScript.cs` | `jacaunity.examples.arcade.SinglePlayerGameArtifact` | `playGame` / `stopGame`: the screen turns on and plays the game video |
| `TokenMachine` | `Scripts/TokenMachineScript.cs`, `Scripts/TokenLocalDisplay.cs` | `jacaunity.examples.arcade.TokenMachineArtifact` | `incrementTokens`, `decrementTokens`, `pay`, `clearTokenMachine`: updates the token and price screens |

Both Java artifacts extend `ExclusiveAccessArtifact`: an agent that finds the artifact busy calls `requestAccess` and receives `access_granted` when it is its turn.

## Folders

| Folder | Contents |
|---|---|
| `Prefabs/` | The four artifacts above, with their `AnchorPoint` in front (local −X) |
| `Models/` | Cabinet and token machine meshes |
| `Materials/`, `Textures/` | Cabinet and token machine materials and screen textures |
| `Videos/` | Game videos played on the cabinet screens |
| `Scripts/` | Unity bodies of the artifacts |

The Java side is in `mind/src/env/jacaunity/examples/arcade/`. The agents that play (`player.asl`) are in `mind/src/agt/`.
