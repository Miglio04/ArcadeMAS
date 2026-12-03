using Newtonsoft.Json;
using System;
using UnityEngine;

/// <summary>
/// Data of a say command: the message, and optionally the recipient, the performative and the emotion to
/// show.
/// </summary>
public class SaysData {

    [JsonProperty("msg")]
    public string Msg { get; set; }
    [JsonProperty("recipient")]
    public string? Recipient { get; set; } 
    [JsonProperty("performative")]
    public string? Performative { get; set; } 
    [JsonProperty("emotion")]
    public string? Emotion { get; set; }

    public SaysData() {}
    
    public SaysData( string msg ) {
        Msg = msg;
    }

    public SaysData( string to, string msg ) {
        Recipient = to;
        Msg = msg;
    }

    public SaysData( string to, string msg, string emotion) {
        Recipient = to;
        Msg = msg;
        Emotion = emotion;
    }

    public SaysData( string perf, string to, string msg, string emotion){
        Performative = perf;
        Recipient = to;
        Msg = msg;
        Emotion = emotion;
    } 

}