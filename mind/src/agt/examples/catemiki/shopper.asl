// Shopper of the CateMiki example: walks in the town, talks to the agents it meets and buys at the shops
// (bar, fruit shop, dress shop). Beliefs written by Unity (ShopperBeliefs): budget, shoppingList, friends,
// neutrals, personality. Unity wraps this file in generatedFiles/<movement>Shopper.asl.

/* INCLUDE */
{ include("libraryAgents/conversationAgent.asl") }
{ include("examples/catemiki/initialGoalsPlan.asl") }
{ include("examples/catemiki/buyItemPlans.asl") }

/* ----------------- INITIAL BELIEFS ---------------------*/
sells("FruitShop", [apple, banana, orange, mango, pineapple, strawberry, grape, pear, peach, watermelon]).
sells("DressShop", [shirt, pants, jacket, shoes, hat, dress, skirt, shorts, sweater]).
// Agent at startup is outside the supermarket
inside_supermarket(false).
// Agent at startup has not chosen the shop
actual_shop(none).

/* ----------------- LOGIC PLANS ---------------------*/

// Agent reached supermarket door - Inside supermarket
+!do_shopping
    :   shoppingList(Items) & Items \== [] 
    <-  -+inside_supermarket(true);
        !process_items(Items).

// Shopping list done: leave.
@process_items_finished
+!process_items([]) 
    <-  .print("All items have been processed. Exit from supermarket");
        !reach_dest("exitDoor");
        -movement_in_progress(Dest).

// Next item: find the nearest shop that sells it, buy it there, go on with the rest.
@process_items_recursive
+!process_items([FirstItem | Rest]) 
    : is_door_open(true) 
    <-  !retrieve_shop_type(ShopType, FirstItem);
        // Get shop names given the shop type
        !retrieve_nearest_artifacts_by_type(ShopType, Artifacts, _);
        Artifacts = [FirstShop | RestShop];
        .print("Let's reach ", FirstShop);
        // reach shop and buy
        !reach_shop_and_buy(FirstShop, FirstItem);
        // Update shopping list
        -+shoppingList(Rest);
        .print("Proceed to buy the next item");
        !process_items(Rest). // recursive call

// Walks to the shop, waits for its turn in the queue, buys and walks on.
@reach_shop_and_buy[movement]
+!reach_shop_and_buy(Shop, item(ItemName, Quantity)) 
    :   actual_shop(A) & A \== Shop 
    <-  !reach_dest(Shop);
        -+shop_selected(true);
        -+actual_shop(Shop);
        lookupArtifact(Shop, ArtifactId);
        focus(ArtifactId);
        .wait(1000);
        !joinQueue(Shop, ArtifactId);
        .wait("+can_proceed"); // wait for my turn
        !check_item_and_buy(Shop, ItemName, Quantity); // buy item
        stopFocus(ArtifactId);
        -can_proceed;
        -+your_turn(false);
        -movement_in_progress(_);
        // Keep moving random again
        !start_walking.

// Already in the shop: waits for its turn and buys.
@reach_shop_and_buy_already_in_the_shop[movement]
+!reach_shop_and_buy(Shop, item(ItemName, Quantity)) 
    : actual_shop(Shop) 
    <-  .print("Agent already inside the shop ", Shop);
        lookupArtifact(Shop, ArtifactId);
        focus(ArtifactId);
        .print("Focus done");
        .wait(1000);
        // Put into the queue
        !joinQueue(Shop, ArtifactId);
        .wait("+can_proceed");
        !check_item_and_buy(Shop, ItemName, Quantity);
        stopFocus(ArtifactId);
        -can_proceed;
        -+your_turn(false).

@check_and_buy[atomic] // At this point i just have to buy the item. I can't be interrupted
+!check_item_and_buy(ShopName, ItemName, Quantity) <-
    .print("I want to buy ", Quantity, " ", ItemName);
    !retrieve_shop_artifact_by_shop_name(ShopName, ArtifactId);
    .my_name(AgName);
    getItemInfo(message(AgName, ItemName), ItemInfoResponse)[artifact_id(ArtifactId)];
    ItemInfoResponse = iteminfo(Name, Price, ShopQt);
    .print("Response is: ", Name, Price, ShopQt);
    !buy_item(ItemName, Quantity, Price, ShopQt, ArtifactId);
    ?budget(B);
    .print("New budget available: ", B);
    -+shop_selected(false).

// Retrieve the SHOP TYPE where the agent can buy the item
@retrieve_shop_type
+!retrieve_shop_type(Shop, item(ItemName, Quantity)) : sells(Shop, Items) & .member(ItemName, Items) <-
    .print("The item ", ItemName, " can be bought to the ", Shop).

// Joins the queue of the shop.
@join_queue
+!joinQueue(Shop, ShopArtifactId) <-
    .my_name(Me);
    joinQueue(Me)[artifact_id(ArtifactId)].

// Signal of the shop: it is the agent's turn.
@your_turn_event
+your_turn(true) : true <-
    .print("It's finally my turn ");
    +can_proceed.


{ include("$jacamo/templates/common-cartago.asl") }
{ include("$jacamo/templates/common-moise.asl") }

// uncomment the include below to have an agent compliant with its organisation
//{ include("$moise/asl/org-obedient.asl") }
