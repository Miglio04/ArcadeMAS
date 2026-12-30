# Arcade Example

Arcade cabinets and a token machine that agents (and the VR user) use one at a time, and two game tables (foosball, billiards) where several players play together. The Shopping Mall example uses the cabinet and token machine prefabs in its arcade room.

| Prefab | Unity body | Java artifact | What it does |
|---|---|---|---|
| `Pacman`, `Tetris`, `Breakout` | `Scripts/SinglePlayerGameScript.cs` | `examples.arcade.SinglePlayerGameArtifact` | `playGame` / `stopGame`: the screen turns on and plays the game video |
| `TokenMachine` | `Scripts/TokenMachineScript.cs`, `Scripts/TokenLocalDisplay.cs` | `examples.arcade.TokenMachineArtifact` | `incrementTokens`, `decrementTokens`, `pay`, `clearTokenMachine`: updates the token and price screens |
| `Foosball` (4 seats), `Billiards` (2 seats) | `Scripts/MultiPlayerGameScript.cs` | `examples.arcade.MultiPlayerGameArtifact` | `startMatch` / `endMatch`: a match starts when all the seats are taken and ends for all the players together; the label shows the state of the match |

All the Java artifacts extend `SharedAccessArtifact`, with one seat for the cabinets and the token machine and one seat per `UseSocket` of the `QueueSocket` for the tables: an agent calls `requestAccess` and receives `access_granted` when it gets a seat, and the observable property `owners` lists the owner of every seat (`""` if free).

## Folders

| Folder | Contents |
|---|---|
| `Prefabs/` | The artifacts above, with their `AnchorPoint` in front (local −X for the cabinets and the token machine) |
| `Models/` | Cabinet and token machine meshes (the table meshes are `Assets/Meshes/Calcetto.fbx` and `Biliardo.fbx`) |
| `Materials/`, `Textures/` | Cabinet and token machine materials and screen textures |
| `Videos/` | Game videos played on the cabinet screens |
| `Scenes/` | `GamingRoom`, the arcade room with three player agents |
| `Scripts/` | Unity bodies of the artifacts; `PlayerAvatarScript` and `PlayerBeliefs` (budget and token price) of the player agents |
| `Editor/` | `ArcadeTopologicalSetup`, which sets up the topological movement of the arcade scene |

The Java side and `arcade.jcm` are in `mind/src/env/examples/arcade/`. The agents that play (`player.asl`) are in `mind/src/agt/examples/arcade/`.
