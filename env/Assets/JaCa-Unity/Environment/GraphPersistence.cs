using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;

/// <summary>
/// Reads and writes BuildingSnapshot files on disk, one file per building id
/// ({persistentDataPath}/graph_snapshots/&lt;buildingId&gt;.json), so several buildings can coexist. An
/// older schema is migrated on load (Migrate). It depends only on BuildingSnapshot, not on TopologicalGraph
/// or BeliefTransmitter. To extend it: a "slotName" parameter for several saves of one building, a copy of
/// the file before Save overwrites it, or a new case in Migrate with a higher SCHEMA_VERSION.
/// </summary>

public static class GraphPersistence
{
    // Configuration
    private const string SNAPSHOTS_FOLDER = "graph_snapshots";
    private const string FILE_EXTENSION   = ".json";

    private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
    {
        Formatting        = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
    };

    // Path helpers
    /// <summary>Folder where all the snapshots are saved.</summary>
    public static string BaseDirectory =>
        Path.Combine(Application.persistentDataPath, SNAPSHOTS_FOLDER);

    /// <summary>Full path of the file of a building.</summary>
    public static string GetFilePath(string buildingId) =>
        Path.Combine(BaseDirectory, SanitizeName(buildingId) + FILE_EXTENSION);

    // Public API
    /// <summary>
    /// Saves a snapshot to disk, overwriting the file if it exists.
    /// Returns true if the save succeeded.
    /// </summary>
    public static bool Save(BuildingSnapshot snapshot)
    {
        if (snapshot == null)
        {
            Debug.LogError("[GraphPersistence] Save: snapshot null.");
            return false;
        }

        try
        {
            EnsureDirectoryExists();
            string path = GetFilePath(snapshot.buildingId);
            string json = JsonConvert.SerializeObject(snapshot, SerializerSettings);
            File.WriteAllText(path, json);
            Debug.Log($"[GraphPersistence] Snapshot salvato: {path}");
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[GraphPersistence] Errore durante il salvataggio: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Loads the snapshot of a building from disk, migrating it if needed.
    /// Returns null if the file does not exist or is corrupted.
    /// </summary>
    public static BuildingSnapshot Load(string buildingId)
    {
        string path = GetFilePath(buildingId);

        if (!File.Exists(path))
        {
            Debug.Log($"[GraphPersistence] Nessun snapshot trovato per '{buildingId}'.");
            return null;
        }

        try
        {
            string           json     = File.ReadAllText(path);
            BuildingSnapshot snapshot = JsonConvert.DeserializeObject<BuildingSnapshot>(json);

            if (snapshot == null)
            {
                Debug.LogError($"[GraphPersistence] Deserializzazione fallita: {path}");
                return null;
            }

            snapshot = Migrate(snapshot);
            Debug.Log($"[GraphPersistence] Snapshot caricato: '{buildingId}' " +
                      $"(schema v{snapshot.schemaVersion}, {snapshot.floors.Count} piani)");
            return snapshot;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[GraphPersistence] Errore durante il caricamento: {ex}");
            return null;
        }
    }

    /// <summary>
    /// True if a snapshot of the building is saved.
    /// </summary>
    public static bool Exists(string buildingId) =>
        File.Exists(GetFilePath(buildingId));

    /// <summary>
    /// Deletes the snapshot of a building from disk.
    /// Useful to force a new exploration.
    /// </summary>
    public static bool Delete(string buildingId)
    {
        string path = GetFilePath(buildingId);
        if (!File.Exists(path)) return false;

        try
        {
            File.Delete(path);
            Debug.Log($"[GraphPersistence] Snapshot eliminato: {path}");
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[GraphPersistence] Errore durante l'eliminazione: {ex}");
            return false;
        }
    }

    /// <summary>
    /// IDs of all the buildings that have a snapshot.
    /// </summary>
    public static List<string> ListAll()
    {
        var result = new List<string>();

        if (!Directory.Exists(BaseDirectory)) return result;

        foreach (string file in Directory.GetFiles(BaseDirectory, "*" + FILE_EXTENSION))
        {
            // Reads each file to get its building id
            try
            {
                string           json     = File.ReadAllText(file);
                BuildingSnapshot snapshot = JsonConvert.DeserializeObject<BuildingSnapshot>(json);
                if (snapshot?.buildingId != null)
                    result.Add(snapshot.buildingId);
            }
            catch { /* corrupted file: ignored */ }
        }

        return result;
    }

    // Schema migration
    /// <summary>
    /// Brings a snapshot with an older schema to the current version.
    /// Add a case for each intermediate version.
    /// </summary>
    private static BuildingSnapshot Migrate(BuildingSnapshot snapshot)
    {
        // Only v1 exists for now: no migration needed.
        // Example for the future:
        //
        // if (snapshot.schemaVersion < 2)
        // {
        //     // Fills a field added in v2
        //     foreach (var floor in snapshot.floors)
        //         foreach (var node in floor.nodes)
        //             node.newFieldAddedInV2 = defaultValue;
        //
        //     snapshot.schemaVersion = 2;
        // }

        if (snapshot.schemaVersion != BuildingSnapshot.SCHEMA_VERSION)
        {
            Debug.LogWarning($"[GraphPersistence] Schema v{snapshot.schemaVersion} " +
                             $"→ v{BuildingSnapshot.SCHEMA_VERSION}: nessuna migrazione definita.");
        }

        return snapshot;
    }

    // Utilities: creates the snapshot folder if missing.
    private static void EnsureDirectoryExists()
    {
        if (!Directory.Exists(BaseDirectory))
            Directory.CreateDirectory(BaseDirectory);
    }

    /// <summary>Replaces the characters not valid in a file name.</summary>
    private static string SanitizeName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "unnamed";

        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');

        return name;
    }
}
