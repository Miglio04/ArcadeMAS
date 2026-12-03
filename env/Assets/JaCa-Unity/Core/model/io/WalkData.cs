using Newtonsoft.Json;
using System;
using UnityEngine;

/// <summary>
/// Data of a walk command: type and target, a GameObject name or "random" for a random walk.
/// </summary>
public class WalkData {

    [JsonProperty("type")]
    public string Type { get; set; }
    [JsonProperty("target")]
    public string Target { get; set; } 

    public WalkData( string type, string target ) {
        Type = type;
        Target = target;
    }
}