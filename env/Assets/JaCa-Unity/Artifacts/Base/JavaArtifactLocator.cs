using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Finds the Java (CArtAgO) class of an artifact anywhere under mind/src/env and reads its package.
/// Used by the .jcm generator (UnityJacamoIntegrationUtil) and by the artifact Inspector.
/// </summary>
public static class JavaArtifactLocator
{
    // Classes used when the artifact type has no Java class of its own.
    public const string GrabbableArtifactClass = "jacaunity.artifacts.GrabbableArtifact";
    public const string GenericArtifactClass = "jacaunity.artifacts.GenericArtifact";

    private static readonly Regex PackageRegex = new Regex(@"^\s*package\s+([\w.]+)\s*;", RegexOptions.Multiline);

    // mind/src/env, found by walking up from the Unity project; null if the mind folder is missing.
    public static string JavaSourceRoot
    {
        get
        {
            var dir = new DirectoryInfo(Application.dataPath);
            while (dir != null)
            {
                var mindPath = Path.Combine(dir.FullName, "mind");
                if (Directory.Exists(mindPath))
                    return Path.Combine(mindPath, "src", "env");
                dir = dir.Parent;
            }
            return null;
        }
    }

    // Full path of <className>.java under mind/src/env, or null.
    public static string FindJavaFile(string className)
    {
        var root = JavaSourceRoot;
        if (root == null || !Directory.Exists(root)) return null;

        return Directory.GetFiles(root, className + ".java", SearchOption.AllDirectories).FirstOrDefault();
    }

    // Package and class of a Java file, e.g. "jacaunity.artifacts.DoorArtifact".
    public static string GetFullClassName(string javaFilePath)
    {
        var className = Path.GetFileNameWithoutExtension(javaFilePath);
        var match = PackageRegex.Match(File.ReadAllText(javaFilePath));
        return match.Success ? $"{match.Groups[1].Value}.{className}" : className;
    }

    // Package and class of <className>, or null if the class does not exist.
    public static string FindFullClassName(string className)
    {
        var file = FindJavaFile(className);
        return file != null ? GetFullClassName(file) : null;
    }
}
