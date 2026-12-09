#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu VESNA: replaces spaces and dashes with underscores in the names of doors and artifacts, so they are
/// valid Jason terms.
/// </summary>
public static class VesnaNameSanitizer
{
    [MenuItem("VESNA/Sanitize door names")]
    static void Sanitize()
    {
        int n = 0;
        foreach (var d in Object.FindObjectsOfType<DoorVarcoScript>(true))
        {
            if (Clean(d)) n++;
        }
        Debug.Log($"[Sanitizer] Renamed {n} doors/openings.");
    }

    [MenuItem("VESNA/Sanitize object names")]
    static void SanitizeObjects()
    {
        int n = 0;
        foreach (var a in Object.FindObjectsOfType<Artifact>(true))
        {
            if (Clean(a)) n++;
        }
        Debug.Log($"[Sanitizer] Renamed {n} objects/artifacts.");
    }

    // Renames the GameObject (with Undo); true if the name changed.
    static bool Clean(MonoBehaviour a)
    {
        string clean = a.gameObject.name.Replace(' ', '_').Replace('-', '_');
        if (clean != a.gameObject.name)
        {
            Undo.RecordObject(a.gameObject, "Sanitize object name");
            a.gameObject.name = clean;
            return true;
        }

        return false;
    }
}
#endif