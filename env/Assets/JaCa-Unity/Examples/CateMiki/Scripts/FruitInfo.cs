using Newtonsoft.Json.Converters;
using Newtonsoft.Json;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
/// <summary>
/// Fruit of the fruit shop: name, price and quantity, sent as JSON.
/// </summary>
public class FruitInfo
{
    // annotation used to send the enum name and not the integer index
    [JsonConverter(typeof(StringEnumConverter))]
    public FruitEnum itemName;
    public double price;
    public int quantity;
}