package examples.catemiki;

import jacaunity.utils.ObjectMapperUtils;
import com.fasterxml.jackson.core.type.TypeReference;
import java.util.List;

/**
 * Fruit shop of CateMiki. Its Unity body has type FruitShop (FruitShopType).
 * The items for sale are in the observable property fruitList.
 */
public class FruitShopArtifact extends ShopAbstractMasElementArtifact {

    // properties is the list of the items for sale, as JSON, written by Unity in the .jcm file.
    public void init(String artifactName, int webSocketPort, String properties) {
        // Initialize websocket connection and log
        super.init(artifactName, webSocketPort, "fruitList");
        List<ItemInfoModel> fruitInfoModelList = ObjectMapperUtils.convertJsonStringToObject(properties,
                new TypeReference<>() {
                });
        writeLog("Properties: " + fruitInfoModelList.toString());
        initializeProperty("fruitList", fruitInfoModelList);
    }
}
