package examples.catemiki;

import lombok.*;

/**
 * Item for sale in a CateMiki shop: name, price and pieces left. Agents receive it as a literal.
 */
@Data
@NoArgsConstructor
@AllArgsConstructor
public class ItemInfoModel {

    private ShopItemEnum itemName;
    private double price;
    private int quantity;

}
