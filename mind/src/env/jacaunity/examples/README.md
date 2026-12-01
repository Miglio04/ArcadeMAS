# JaCa-Unity Examples (JaCaMo side)

Java artifacts and `.jcm` files of the examples that come with the library. The Unity side of each example is in `env/Assets/JaCa-Unity/Examples/<Example>/`.

| Folder | Package | Contents |
|---|---|---|
| `arcade/` | `jacaunity.examples.arcade` | `SinglePlayerGameArtifact` (arcade cabinets), `TokenMachineArtifact` |
| `shoppingmall/` | `jacaunity.examples.shoppingmall` | `mall.jcm`, the MAS file of the Shopping Mall example. The scenario's artifacts (showtimes board, cinema hall, shelf, checkout) go in this package |

Unity finds the Java class of an artifact in any folder under `mind/src/env`, so example artifacts work like the library ones.

## Run an example

Press Play in the example scene first, then in the `mind` folder:

```bash
./gradlew run -Pjcm=src/env/jacaunity/examples/shoppingmall/mall.jcm
```
