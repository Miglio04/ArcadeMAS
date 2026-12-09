using Newtonsoft.Json.Converters;
using Newtonsoft.Json;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
/// <summary>
/// Coffee of the bar: name, price and quantity, sent as JSON.
/// </summary>
public class CoffeeInfo
{
    // annotation used to send the enum name and not the integer index
    [JsonConverter(typeof(StringEnumConverter))]
    public CoffeeEnum itemName;
    public double price;
    public int quantity;
}
