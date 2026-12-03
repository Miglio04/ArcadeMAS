using Newtonsoft.Json;
using System;
using UnityEngine;

/// <summary>
/// Data of a door message: true when the door is open.
/// </summary>
public class DoorData {

    [JsonProperty("status")]
    public bool Status { get; set; }

    public DoorData( bool status ) {
        Status = status;
    }
}
