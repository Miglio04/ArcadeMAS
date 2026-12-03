package examples.catemiki;

import jacaunity.utils.ObjectMapperUtils;
import com.fasterxml.jackson.core.type.TypeReference;

import java.util.List;

/**
 * Bar of CateMiki, which sells coffee. Its Unity body has type Bar (BarType).
 * The items for sale are in the observable property coffeeList.
 */
public class BarArtifact extends ShopAbstractMasElementArtifact {

    // properties is the list of the items for sale, as JSON, written by Unity in the .jcm file.
    public void init(String artifactName, int webSocketPort, String properties) {
        // Initialize websocket connection and log
        super.init(artifactName, webSocketPort, "coffeeList");
        List<ItemInfoModel> coffeeList = ObjectMapperUtils.convertJsonStringToObject(properties,
                new TypeReference<>() {
                });
        writeLog("Properties: " + coffeeList.toString());
        initializeProperty("coffeeList", coffeeList);
    }
}
