# JaCa-Unity Examples (JaCaMo side)

Java artifacts and `.jcm` files of the examples that come with the library. The agents of each example are in `mind/src/agt/examples/<example>/`, the Unity side in `env/Assets/JaCa-Unity/Examples/<Example>/`.

| Example | Java and `.jcm` (this folder) | Agents (`src/agt/examples/`) | Unity scene |
|---|---|---|---|
| Arcade | `arcade/` (`examples.arcade`): `SinglePlayerGameArtifact` (arcade cabinets), `TokenMachineArtifact`, `arcade.jcm` | `arcade/player.asl` | `Arcade/Scenes/GamingRoom` |
| CateMiki | `catemiki/` (`examples.catemiki`): bar, fruit shop and dress shop (`BarArtifact`, `FruitShopArtifact`, `DressShopArtifact`, their base class `ShopAbstractMasElementArtifact`, `ItemInfoModel`, `ShopItemEnum`), `conversations.jcm` | `catemiki/shopper.asl`, `buyItemPlans.asl`, `initialGoalsPlan.asl` | `CateMiki/Scenes/CateMiki` |
| Exploration | `exploration/`: `exploration.jcm`. It uses the library and arcade artifacts | – (arcade players and the library explorer) | `Exploration/Scenes/GamingPlace`, `Ditta` |
| Grabbable | – | `grabbable/grabber.asl` | `Grabbable/Scenes/TestGrabbableArtifact*` |
| Shopping Mall | `shoppingmall/` (`examples.shoppingmall`): `mall.jcm`. The scenario's artifacts (showtimes board, cinema hall, shelf, checkout) go in this package | – | `ShoppingMall/Scenes/ShoppingMall` |

Unity finds the Java class of an artifact in any folder under `mind/src/jacaunity/env` (library) or `mind/src/env` (examples), and the `.asl` file of an agent in any folder under `mind/src/jacaunity/agt` or `mind/src/agt`, so example artifacts and agents work like the library ones. The generated `.jcm` files set `asl-path: ., src/agt, src/jacaunity/agt`, so includes between `.asl` files use paths relative to one of these folders (e.g. `examples/catemiki/buyItemPlans.asl`, `libraryPlans/movementPlans/directMovement.asl`).

## Run an example

Press Play in the example scene first, then in the `mind` folder:

```bash
./gradlew run -Pjcm=src/env/examples/shoppingmall/mall.jcm
```

Without `-Pjcm`, `./gradlew run` starts the Arcade example (`arcade/arcade.jcm`).
