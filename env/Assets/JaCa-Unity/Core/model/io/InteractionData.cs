using Newtonsoft.Json;
using System;
using UnityEngine;

/// <summary>
/// Data of a user_interaction message: who interacted with the agent (e.g. "user").
/// </summary>
public class InteractionData {

    [JsonProperty("sender")]
    public string Sender { get; set; }

    public InteractionData( string sender ) {
        Sender = sender;
    }
}