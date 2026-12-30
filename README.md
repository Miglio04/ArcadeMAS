# MAS Arcade
This project is a **Multi Agent System (MAS)** for an arcade game room. The system enables the user through vr in unity to interact with the agents in the arcade, which are implemented using JaCaMo. JaCaMo and Unity are connected through the JaCa-Unity library, which extends Vesna-Unity, and the communication between agents and the user is implemented using ChatBDI.

## Installation
To run the project, you need to have installed on your machine:
- Unity (version 6000.0.47f1)
- Java 21
- git-lfs

Gradle does not need to be installed: `./gradlew` downloads the right version by itself.

## Usage
To run the project, follow these steps:
1. Clone the repository to your local machine.
2. Open the env folder in Unity.
3. Open the scene `Assets/JaCa-Unity/Examples/Arcade/Scenes/GamingRoom.unity`.
4. Press Play in Unity. Unity writes the `.jcm` file of the scene and waits for JaCaMo.
5. With the scene running, open the `mind` folder in the terminal and run `./gradlew run` (`gradlew.bat run` on Windows) to start the JaCaMo agents. It starts the system of the scene played last; use `./gradlew run -Pjcm=<file.jcm>` to choose another one.
6. Interact with the agents in the arcade through vr in Unity.

The other example scenes are listed in [env/Assets/JaCa-Unity/Examples/README.md](env/Assets/JaCa-Unity/Examples/README.md).

## Technologies Used
- Unity: A cross-platform game engine used for developing the arcade environment and vr interactions.
- JaCaMo: A framework for developing multi-agent systems, used to implement the agents in the arcade.
- JaCa-Unity: The library of this repository, which extends Vesna-Unity. It connects JaCaMo agents and artifacts to their bodies in Unity.
- ChatBDI: A communication protocol used for interaction between agents and the user.

## Background
The MAS Arcade project was developed with the goal of extending the pre-existing library Vesna-Unity. The initial version of this project can be found at [this repository](https://github.com/VEsNA-ToolKit/vesna-unity) under the branch `ZirpoliM`.


## Goals
Our work focused on:
- Enhancing the interaction between the user and the Cartago Artifacts, allowing the interaction to follow the same logic as the interaction with the agents.
- Enabling the user to interact with the agents through vr in Unity, allowing for a more immersive experience.

## Project Structure
The project is organized into the following folders:
- `env`: Contains the Unity project files.
    - `Assets/JaCa-Unity`: The Unity side of the JaCa-Unity library.
        - `Core`: WebSocket connection, message models, start-up of the system and ChatBDI connector.
        - `Avatars`: Bodies of the agents: movement, vision cones, conversations, facial expressions and exploration.
        - `Artifacts`: Bodies of the artifacts, including the queue of the shared ones.
        - `Environment`, `TopologicalMovement`: Rooms, doors, corridors and graph of the building.
        - `Human`: Voice interaction of the vr user.
        - `Editor`: Editor tools of the library.
        - `Examples`: Example scenes with their scripts and prefabs (`Arcade`, `CateMiki`, `Exploration`, `Grabbable`, `ShoppingMall`).
    - `Assets` (other folders): Models, textures, prefabs and third-party packages.

- `mind`: Contains the JaCaMo project files, including the agent definitions and behaviors.
    - `src`: Contains the source code for the JaCaMo agents and artifacts.
        - `jacaunity`: The JaCa-Unity library: library agents and plans (`agt`), Cartago artifacts (`env`), the agent body `vesna`, `chatbdi`, and the shared `websocket`, `model`, `utils` and `pathfinding` code.
        - `agt/examples`: Agents of the examples (`arcade/player.asl`, `catemiki/shopper.asl`, `grabbable/grabber.asl`, ...).
        - `agt/generatedFiles`: Agent files written by Unity at Play (`<movement><Type>.asl`).
        - `env/examples`: Artifacts and `.jcm` files of the examples (`arcade`, `catemiki`, `exploration`, `shoppingmall`).

The communication between Unity and JaCaMo is described in [ARCHITECTURE.md](ARCHITECTURE.md) (in Italian).
