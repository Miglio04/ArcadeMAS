using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using UnityEngine;


[Serializable]
/// <summary>
/// Command from the mind of an agent to its body: {sender, receiver, type, data}. type is walk, stop, rotate,
/// say, grab or release (see MessageTypes); data is read with the matching *Data class.
/// </summary>
public class WsMessage {

    [JsonProperty("sender")]
    public string Sender { get; set; }
    [JsonProperty("receiver")]
    public string Receiver { get; set; }
    [JsonProperty("type")]
    public string Type { get; set; }
    [JsonProperty("data")]
    public JObject Data { get; set; }
    
    // public WsMessage( string sender, string receiver, string type, object data )
    // {
    //     Sender = sender;
    //     Receiver = receiver;
    //     Type = type;
    //     Data = data;
    // }


}
