
using Newtonsoft.Json;
using System;
using UnityEngine;

/// <summary>
/// Data of an arts_info message: names of the artifacts found and, when known, their rooms.
/// </summary>
public class ArtsData {

    [JsonProperty("names")]
    public string[] Names { get; set; }
    public string[] RoomNodes { get; set; }

    public ArtsData( string[] names ) {
        Names = names;
    }
    
    public ArtsData( string[] names, string[] roomNodes ) {
        Names = names;
        RoomNodes = roomNodes;
    }
}