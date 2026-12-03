package examples.catemiki;

import jacaunity.env.artifacts.base.AbstractMasElementArtifact;
import jacaunity.utils.AgentUtils;
import cartago.*;
import com.fasterxml.jackson.core.type.TypeReference;
import jason.asSyntax.*;
import lombok.Data;

import java.util.LinkedList;
import java.util.List;
import java.util.Queue;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.locks.Condition;

/**
 * Base class of the CateMiki shops (bar, fruit shop, dress shop).
 * It keeps the list of the items for sale in an observable property (coffeeList, fruitList,
 * clothesList: the name is chosen by the subclass) and a queue of the customers. The first agent of
 * the queue receives the signal your_turn(true); when it leaves with dequeue, the next one receives
 * it. When an item runs out, every focusing agent receives refill(<shop>, <item>).
 */
public abstract class ShopAbstractMasElementArtifact extends AbstractMasElementArtifact {

    protected List<ItemInfoModel> itemList;
    private final String inventory = "inventory";
    private Queue<String> agentQueue;
    private String currentAgentToServe = "";
    protected String propertyName = "";

    // Connects to the Unity body; propertyName is the observable property that holds the items for
    // sale.
    @OPERATION
    protected void init(String artifactName, int port, String propertyName){
        super.init(artifactName, port);
        // Initialize the queue
        agentQueue = new LinkedList<>();
        this.propertyName = propertyName;
    }

    // Adds the agent to the queue. If nobody is being served, the agent is served at once and
    // receives your_turn(true).
    @OPERATION
    public void joinQueue(String agentName){
        try {
            writeLog("Attempting to lock for agent: " + agentName);
            lock.lock();
            writeLog("Lock acquired for agent: " + agentName);
            if (!agentQueue.contains(agentName)) {
                agentQueue.add(agentName);
                writeLog("Agent " + agentName + " joined the queue. Queue size: " + agentQueue.size());
                // If this is the first agent and no one is being served, make them current
                if (agentQueue.size() == 1 && currentAgentToServe.equals("")) {
                    writeLog("Agent " + agentName + " is the first client. Set as currentAgent");
                    currentAgentToServe = agentName;
                    // Signal agent your_turn(true)
                    try {
                        // Signal agent your_turn(true)
                        execInternalOp("signalAgent", agentName, "your_turn", true);
                        writeLog("Signal sent successfully to next agent to be served " + agentName);
                    } catch (Exception e) {
                        writeLog("Failed to signal agent " + agentName + ": " + e.getMessage());
                    }
                }
            }
        } finally {
            lock.unlock();
            writeLog("Lock released for agent: " + agentName);
        }
    }

    // Removes the agent from the queue; the next agent, if any, receives your_turn(true).
    @OPERATION
    public void dequeue(String agentName){
        try {
            lock.lock();
            agentQueue.remove(agentName);
            writeLog("Agent " + agentName + " leaving the queue. Queue size: " + agentQueue.size());
            if (agentQueue.peek() == null) {
                setAgentToServe("");
                writeLog("Finished to serve all agents for now");
            } else { // Serve next agent
                setAgentToServe(agentQueue.peek());
                writeLog("Next agent to serve: " + agentQueue.peek());
                // Signal the next agent your_turn(true)
                execInternalOp("signalAgent", agentQueue.peek(), "your_turn", true);
                writeLog("Signal sent successfully to next agent to be served " + agentQueue.peek());
            }
        } finally {
            lock.unlock();
        }
    }

    // Agent being served, "" if nobody.
    @INTERNAL_OPERATION
    protected void setAgentToServe(String newAgent) {
        // Update the property value
        currentAgentToServe = newAgent;
    }

    // Answers request(<agent>, <item>) with the item as a literal (name, price, quantity). An item
    // that the shop does not sell is returned as novalue.
    @OPERATION
    protected void getItemInfo(String agentRequest, OpFeedbackParam<Literal> itemInfoResponse) {
        try {
            lock.lock();
            Literal literal = Literal.parseLiteral(agentRequest);
            String agentName = literal.getTerm(0).toString();
            String itemName = literal.getTerm(1).toString();
            writeLog("Agent " + agentName + " asked for: " + itemName);
            // Filter for the given item name
            ItemInfoModel itemInfoModel = retrieveItemByName(itemName);
            // Evaluate if item is available
            Literal literalResponse;
            if (itemInfoModel == null) {
                writeLog("Item " + itemName + " is not selled in this shop");
                literalResponse = AgentUtils.convertObjectToLiteral(new ItemInfoModel(ShopItemEnum.NoValue, 0, 0));
            } else if (itemInfoModel.getQuantity() > 0) {
                writeLog("Item " + itemName + " available. " + itemInfoModel);
                literalResponse = AgentUtils.convertObjectToLiteral(itemInfoModel);
            } else { // Item has finished. Shop need refill
                writeLog("Item " + itemName + " has finished.");
                literalResponse = AgentUtils.convertObjectToLiteral(itemInfoModel);
            }
            itemInfoResponse.set(literalResponse);
        } catch (Exception e) {
            logger.warning(e.getMessage());
        } finally {
            lock.unlock();
        }
    }

    // Sells buy(<agent>, <item>, <quantity>) after a short wait and updates the items property.
    // When an item runs out, all agents receive refill(<shop>, <item>).
    @OPERATION
    protected void buyItem(String agentRequest) {
        Condition condition = lock.newCondition();
        try {
            lock.lock();
            Literal literal = Literal.parseLiteral(agentRequest);
            String agentName = literal.getTerm(0).toString();
            String itemName = literal.getTerm(1).toString();
            int itemQuantity = Integer.parseInt(literal.getTerm(2).toString());
            writeLog("Agent " + agentName + " is going to buy " + itemName + " of quantity: " + itemQuantity);
            // Retrieve item list
            itemList = getProperty(propertyName, new TypeReference<>() {});
            // Simulate another 3-second wait
            condition.await(2, TimeUnit.SECONDS);
            itemList.forEach(item -> {
                if(itemName.equals(item.getItemName().toString())){
                    item.setQuantity(item.getQuantity() - itemQuantity);
                    writeLog("Agent " + agentName + " has bought " + itemQuantity + " of " + itemName + ". Remaining items: "
                            + item.getQuantity());
                    // Refill if needed
                    if(item.getQuantity() == 0) {
                        writeLog("Calling inventory to refill " + itemName);
                        execInternalOp("signalAllAgents", "refill", List.of(artifactName, itemName).toArray());
                    }
                }
            });
            // Update property
            setProperty(propertyName, itemList);
        } catch (Exception e) {
            logger.warning(e.getMessage());
        } finally {
            lock.unlock();
        }
    }

    // An operator brings refill(<agent>, "<item>"): the item goes back to 100 pieces.
    @OPERATION
    protected void refill(String request){
        try{
            lock.lock();
            Literal literal = Literal.parseLiteral(request);
            String agentName = literal.getTerm(0).toString();
            StringTermImpl stringTerm = (StringTermImpl) literal.getTerm(1);
            String itemName = stringTerm.getString();
            writeLog("Operator " + agentName + " arrived. Refill " + itemName);
            itemList = getProperty(propertyName, new TypeReference<>() {});
            itemList.forEach(item -> {
                if(itemName.equals(item.getItemName().toString())){
                    item.setQuantity(100);
                    writeLog("Agent " + agentName + " refilled the shop ");
                }
            });
            // Update property
            setProperty(propertyName, itemList);
            itemList = getProperty(propertyName, new TypeReference<>() {});
            writeLog("Artifact properties: " + itemList.toString());
        }finally {
            lock.unlock();
        }
    }

    // Item of the shop with the given display name, or null.
    protected ItemInfoModel retrieveItemByName(String itemName){
        // Retrieve property
        itemList = getProperty(propertyName, new TypeReference<>() {
        });

        return itemList.stream()
                .filter(item -> itemName.equals(item.getItemName().getDisplayName()))
                .findFirst()
                .orElse(null);
    }
}
