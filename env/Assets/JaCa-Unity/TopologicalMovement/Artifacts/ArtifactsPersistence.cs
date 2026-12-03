using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// Saves the artifacts found during the exploration to graph_snapshots/[building]_artifacts.json,
/// next to the topological graph, with their type, room, position and port.
/// </summary>
public static class ArtifactsPersistence
{
    private const string SNAPSHOTS_FOLDER = "graph_snapshots";
    private const string FILE_SUFFIX      = "_artifacts.json";

    private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
    {
        Formatting        = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
    };

    // Folder of the snapshots: Application.persistentDataPath/graph_snapshots.
    public static string BaseDirectory =>
        Path.Combine(Application.persistentDataPath, SNAPSHOTS_FOLDER);

    public static string GetFilePath(string buildingId) =>
        Path.Combine(BaseDirectory, SanitizeName(buildingId) + FILE_SUFFIX);

    /// <summary>
    /// Writes the artifacts found during the exploration; called by ExplorationManager when all the floors
    /// have been explored. Returns false if there is nothing to save or the file cannot be written.
    /// </summary>
    public static bool Save(
        string buildingId,
        Dictionary<string, HashSet<string>> roomArtifacts,
        Dictionary<string, RoomObjectSnapshot> artifactData)
    {
        if (artifactData == null)
        {
            Debug.LogWarning("[ArtifactsPersistence] Dati artefatti null: file non salvato.");
            return false;
        }

        try
        {
            EnsureDirectoryExists();

            var artifactList = new List<ArtifactEntry>();
            foreach (var kv in artifactData)
            {
                var snap = kv.Value;
                artifactList.Add(new ArtifactEntry
                {
                    artifactId   = snap.artifactId,
                    artifactType = snap.artifactType,
                    roomId       = snap.roomId,
                    x            = snap.x,
                    y            = snap.y,
                    z            = snap.z,
                    wsPort       = snap.wsPort,
                });
            }

            var output = new ArtifactsSnapshot
            {
                buildingId = buildingId,
                capturedAt = System.DateTime.UtcNow.ToString("O"),
                artifacts  = artifactList,
            };

            string path = GetFilePath(buildingId);
            string json = JsonConvert.SerializeObject(output, SerializerSettings);
            File.WriteAllText(path, json);

            Debug.Log($"[ArtifactsPersistence] Salvati {artifactList.Count} artefatti → {path}");
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[ArtifactsPersistence] Errore durante il salvataggio: {ex}");
            return false;
        }
    }

    private static void EnsureDirectoryExists()
    {
        if (!Directory.Exists(BaseDirectory))
            Directory.CreateDirectory(BaseDirectory);
    }

    // Replaces the characters that are not allowed in file names.
    private static string SanitizeName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "unnamed";
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }

    // Structure of the JSON file.
    [System.Serializable]
    private class ArtifactsSnapshot
    {
        public string            buildingId;
        public string            capturedAt;
        public List<ArtifactEntry> artifacts;
    }

    [System.Serializable]
    // One artifact in the saved file.
    private class ArtifactEntry
    {
        public string artifactId;
        public string artifactType;
        public string roomId;
        public float  x, y, z;
        public int    wsPort;
    }
}
