// ============================================================
// ShelfScript.cs  (Shopping Mall example)
// ============================================================
// Unity body of a shop shelf (artifact type Shelf, Java class
// examples.shoppingmall.ShelfArtifact).
//
// Empty for now: the scene is already set up with it (tag Artifact,
// type Shelf, roomNode). The products (tshirt, jeans, cap, ...) are
// grabbable artifacts placed on the shelf's Anchor_* points.
// Still to do (spec § 5.2): stock and prices of the products.
// ============================================================

using JaCa_Unity.Examples.ShoppingMall.Scripts;
using WebSocketSharp;

public class ShelfScript : Artifact
{
    protected override void Awake()
    {
        artifactType = string.IsNullOrEmpty(ArtifactType) ? ShoppingMallArtifactTypes.Shelf : ArtifactType;
        base.Awake();
    }
}
