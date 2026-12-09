using Newtonsoft.Json;

namespace script.core.model.io
{
    /// <summary>
    /// Data of a release command: the object to put down and the snap point where it goes.
    /// </summary>
    public class ReleaseData
    {
        
        [JsonProperty("name")]
        public string ArtifactName { get; set; }
        
        [JsonProperty("snap_name")]
        public string SnapPointName { get; set; }
        
        public ReleaseData(string artifactName, string snapPointName)
        {
            ArtifactName = artifactName;
            SnapPointName = snapPointName;
        }
    }
}