using Newtonsoft.Json;

namespace script.core.model.io
{
    /// <summary>
    /// Data of a grab command: the name of the object to grab.
    /// </summary>
    public class GrabData
    {
        
        [JsonProperty("name")]
        public string Name { get; set; }
        
        
        public GrabData(string name)
        {
            Name = name;
        }
    }
}