using Newtonsoft.Json;
using System;
using UnityEngine;

/// <summary>
/// Data of a movement message: type (place, friend or error) and name of what was reached.
/// </summary>
public class MoveData {

    [JsonProperty("type")]
    public string Type { get; set; }
    [JsonProperty("name")]
    public string Name { get; set; }

    public MoveData( string type, string name ) {
        Type = type;
        Name = name;
    }
}
