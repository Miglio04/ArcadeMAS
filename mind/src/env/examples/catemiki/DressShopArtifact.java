package examples.catemiki;

import jacaunity.utils.ObjectMapperUtils;
import com.fasterxml.jackson.core.type.TypeReference;
import java.util.List;

/**
 * Dress shop of CateMiki. Its Unity body has type DressShop (DressShopType).
 * The items for sale are in the observable property clothesList.
 */
public class DressShopArtifact extends ShopAbstractMasElementArtifact {

    // properties is the list of the items for sale, as JSON, written by Unity in the .jcm file.
    public void init(String artifactName, int webSocketPort, String properties) {
        super.init(artifactName, webSocketPort, "clothesList");
        List<ItemInfoModel> dressInfoModelList = ObjectMapperUtils.convertJsonStringToObject(properties,
                new TypeReference<>() {
                });
        writeLog("Properties: " + dressInfoModelList.toString());
        initializeProperty("clothesList", dressInfoModelList);
    }

}
