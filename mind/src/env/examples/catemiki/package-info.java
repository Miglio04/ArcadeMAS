/**
 * CateMiki example: shoppers that walk in a small town, talk to each other and buy at the bar,
 * the fruit shop and the dress shop.
 *
 * The shops (BarArtifact, FruitShopArtifact, DressShopArtifact) extend ShopAbstractMasElementArtifact,
 * which keeps a queue of the agents to serve (joinQueue, dequeue and the signal your_turn) and the list
 * of the items for sale (ItemInfoModel, ShopItemEnum).
 *
 * conversations.jcm is the .jcm file of the example: Unity rewrites it every time Play is pressed in
 * the CateMiki scene. The agents are in mind/src/agt/examples/catemiki, the Unity side of the example
 * is in env/Assets/JaCa-Unity/Examples/CateMiki.
 */
package examples.catemiki;
