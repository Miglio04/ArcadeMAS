using Newtonsoft.Json;
using System;
using UnityEngine;


[Serializable]
/// <summary>
/// Message from a body to the mind of an agent: {sender, receiver, type, data}. VesnaAgent reads type (sight,
/// movement, door, arts_info, ...) and data.
/// </summary>
public class BrainMessage {

    [JsonProperty("sender")]
    public string Sender { get; set; }
    [JsonProperty("receiver")]
    public string Receiver { get; set; }
    [JsonProperty("type")]
    public string Type { get; set; }
    [JsonProperty("data")]
    public object Data { get; set; }
    
    public BrainMessage( string sender, string receiver, string type, object data )
    {
        Sender = sender;
        Receiver = receiver;
        Type = type;
        Data = data;
    }


}
