using Newtonsoft.Json;
using System;
using UnityEngine;

/// <summary>
/// Data of a sight message: type (artifact or agent), model (the artifact type) and name of what was seen.
/// </summary>
public class SightData {

    [JsonProperty("type")]
    public string Type { get; set; }
    [JsonProperty("model")]
    public string Model { get; set; }
    [JsonProperty("name")]
    public string Name { get; set; }

    public SightData( string type, string model, string name ) {
        Type = type;
        Model = model;
        Name = name;
    }
}
