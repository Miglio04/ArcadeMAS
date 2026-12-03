using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Finds the Java (CArtAgO) class of an artifact and reads its package. The artifacts are in
/// mind/src/jacaunity/env (library) and in mind/src/env (examples and case studies).
/// Used by the .jcm generator (UnityJacamoIntegrationUtil) and by the artifact Inspector.
/// </summary>
public static class JavaArtifactLocator
{
    // Classes used when the artifact type has no Java class of its own.
    public const string GrabbableArtifactClass = "jacaunity.env.artifacts.GrabbableArtifact";
    public const string GenericArtifactClass = "jacaunity.env.artifacts.GenericArtifact";

    private static readonly Regex PackageRegex = new Regex(@"^\s*package\s+([\w.]+)\s*;", RegexOptions.Multiline);

    // mind/src, found by walking up from the Unity project; null if the mind folder is missing.
    public static string JavaSourceRoot
    {
        get
        {
            var dir = new DirectoryInfo(Application.dataPath);
            while (dir != null)
            {
                var mindPath = Path.Combine(dir.FullName, "mind");
                if (Directory.Exists(mindPath))
                    return Path.Combine(mindPath, "src");
                dir = dir.Parent;
            }
            return null;
        }
    }

    // Folders with the Java artifacts, library first: mind/src/jacaunity/env and mind/src/env.
    public static string[] ArtifactSourceFolders
    {
        get
        {
            var root = JavaSourceRoot;
            if (root == null) return new string[0];
            return new[] { Path.Combine(root, "jacaunity", "env"), Path.Combine(root, "env") };
        }
    }

    // Full path of <className>.java in the artifact folders, or null.
    public static string FindJavaFile(string className)
    {
        return ArtifactSourceFolders
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.GetFiles(folder, className + ".java", SearchOption.AllDirectories))
            .FirstOrDefault();
    }

    // Package and class of a Java file, e.g. "jacaunity.env.artifacts.DoorArtifact".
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
