// Buying an item in a CateMiki shop (ShopAbstractMasElementArtifact): buy_item checks budget and
// quantity, buys, leaves the queue (dequeue) and updates the budget. Included by shopper.asl and grabber.asl.

// Plan to buy item by calling shop artifact
@buy_item
+!buy_item(ItemName, Quantity, Price, ShopQt, ArtifactId) : budget(B) & (B - (Quantity * Price) >= 0) & Quantity <= ShopQt <-
    .my_name(AgName);
    buyItem(message(AgName, ItemName, Quantity))[artifact_id(ArtifactId)];
    .print("Bought ", Quantity, " ", ItemName);
    dequeue(AgName)[artifact_id(ArtifactId)];
    //Update budget
    TotalSpent = (Quantity * Price);
    NewBudget = B - TotalSpent;
    -+budget(NewBudget).

@buy_item_no_enough_money
+!buy_item(ItemName, Quantity, Price, ShopQt, ArtifactId) : budget(B) & (B - (Quantity * Price) < 0) <-
    .my_name(Name);
    dequeue(Name)[artifact_id(ArtifactId)];
    .print("Agent hasn't enough money to buy ", ItemName).

// Quantity > ShopQuantity -> buy the maximum available in the shop
@buy_item_no_enough_quantity
+!buy_item(ItemName, Quantity, Price, ShopQt, ArtifactId) : budget(B) & Quantity > ShopQt & ShopQt \== 0 <-
    .print("The shop hasn't the quantity requested. Proceed to buy just the max available.");
    .my_name(AgName);
    buyItem(message(AgName, ItemName, ShopQt))[artifact_id(ArtifactId)];
    .print("Bought ", ShopQt, " ", ItemName);
    dequeue(AgName)[artifact_id(ArtifactId)];
    TotalSpent = (ShopQt * Price);
    NewBudget = B - TotalSpent;
    -+budget(NewBudget).

// The shop has no more pieces of the item.
@buy_item_item_finished
+!buy_item(ItemName, Quantity, Price, ShopQt, ArtifactId) : ShopQt == 0 <-
    .my_name(Name);
    dequeue(Name)[artifact_id(ArtifactId)];
    .print("The shop has finished the item.").

// Artifact id of a shop, from its name.
@retrieve_shop_artifact
+!retrieve_shop_artifact_by_shop_name(ShopName, ArtifactId) <-
    lookupArtifact(ShopName, ArtifactId).