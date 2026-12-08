// ============================================================
// CheckoutScript.cs  (Shopping Mall example)
// ============================================================
// Unity body of the shop checkout (artifact type Checkout, Java class
// examples.shoppingmall.CheckoutArtifact).
//
// Empty for now: the scene is already set up with it (tag Artifact,
// type Checkout, roomNode). The model has the QueueSlot1..3 points;
// the counter is the separate SnapPointArtifact "counterSpot".
// Still to do (spec § 5.4): queue area trigger for the user, queue
// slots sent to the agents.
// ============================================================

using JaCa_Unity.Examples.ShoppingMall.Scripts;

public class CheckoutScript : Artifact
{
    protected override void Awake()
    {
        artifactType = string.IsNullOrEmpty(artifactType) ? ShoppingMallArtifactTypes.Checkout : artifactType;
        base.Awake();
    }
}
