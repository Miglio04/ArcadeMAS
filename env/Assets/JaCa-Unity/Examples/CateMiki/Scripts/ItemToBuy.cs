using System.Collections;
using UnityEngine;

[System.Serializable]
/// <summary>
/// One item of the shopping list: what and how many.
/// </summary>
public class ItemToBuy
{
    public ShopItemEnum item;
    public int quantity;

    public int Quantity
    {
        get { return quantity; }
        set { quantity = value; }
    }

    public ShopItemEnum Item
    {
        get { return item; }
        set { item = value; }
    }


    // The item as a literal for JaCaMo, e.g. item(apple, 5)
    public string GetItemAsLiteral()
    {        
        return $"item({item.ToString().ToLowerInvariant()}, {quantity})";        
    }
}
