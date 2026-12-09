using Newtonsoft.Json;
using System;
using UnityEngine;

/// <summary>
/// Data of a signal message: type, status and reason. Not used at the moment.
/// </summary>
public class SignalData {

    [JsonProperty("type")]
    public string Type { get; set; }
    [JsonProperty("status")]
    public string Status { get; set; } 
    [JsonProperty("reason")]
    public string Reason { get; set; } 

    public SignalData( string type, string status, string reason ) {
        Type = type;
        Status = status;
        Reason = reason;
    }
}