using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace script.core.util
{
    
    // Observable property read from a Java source: name, inferred type and initial value.
    public class ArtifactProperty
    {
        public string Name;
        public string Type;
        public object Value;
    }
    
    /// <summary>
    /// Editor tool that reads the sources of the Java artifacts and extracts, for every class, its parent
    /// and the observable properties defined with defineObsProperty or initializeProperty.
    /// Artifact uses it to show the properties of its Java class in the Inspector.
    /// The folder of the sources is chosen with the menu item Artifacts/Set Artifact Source Path.
    /// </summary>
    public static class ArtifactResolver
    {
        // List types of the legacy shop scenarios, chosen by a keyword of the initial value.
        private static readonly Dictionary<string, System.Type> InfoTypeMap = new()
        {
            { "coffee", typeof(CoffeeInfo) },
            { "clothes", typeof(ClothesInfo) },
            { "fruit", typeof(FruitInfo) }
        };
        
        private static readonly string EditorPrefsKey = "ArtifactSourcePath";
        private static string ArtifactSourcePath => EditorPrefs.GetString(EditorPrefsKey, "");
        private static readonly Dictionary<string, string> ParentMap = new();
        private static readonly Dictionary<string, List<ArtifactProperty>> PropertyMap = new();

        // Menu: chooses the folder of the Java sources and stores it in EditorPrefs.
        [MenuItem("Artifacts/Set Artifact Source Path")]
        public static void SetArtifactSourcePath()
        {
            var path = EditorUtility.OpenFolderPanel("Select Artifact Source Folder", Application.dataPath, "");
            if (!string.IsNullOrEmpty(path))
            {
                EditorPrefs.SetString(EditorPrefsKey, path);
                DisplayOkDialog("Path Set", $"Artifact source path set to: {path}");
            }
            else
            {
                DisplayOkDialog("Path Not Set", "No path was selected.");
            }
        }
        
        // Menu: reads the Java sources and reports how many classes were found.
        [MenuItem("Artifacts/Scan Artifacts Folder")]
        public static void ScanArtifactsFolder()
        {
            if (!Directory.Exists(ArtifactSourcePath))
            {
                UnityEngine.Debug.LogError($"Artifact source path does not exist: {ArtifactSourcePath}");
                return;
            }
        
            ScanArtifactsInternal();
            
            var count = PropertyMap.Count;
            if (count == 0)
            {
                DisplayOkDialog("No Artifacts Found", $"No .java files found in {ArtifactSourcePath}");
                return;
            }
            
            DisplayOkDialog("Scan Complete", $"Scanned {count} artifact files in {ArtifactSourcePath}");
        }
        
        // Enables the scan menu only when a folder has been chosen.
        [MenuItem("Artifacts/Scan Artifacts Folder", true)]
        public static bool ValidateScanArtifacts()
        {
            return !string.IsNullOrEmpty(ArtifactSourcePath);
        }
        
        // Reads the sources again at every domain reload.
        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            if (!string.IsNullOrEmpty(ArtifactSourcePath) && Directory.Exists(ArtifactSourcePath))
            {
                ScanArtifactsInternal();
            }
        }
        
        /// <summary>
        /// Reads one Java file: class name, parent class and every property defined with defineObsProperty
        /// or initializeProperty, with the type inferred from its initial value.
        /// </summary>
        private static void ParseArtifact(string filePath)
        {
            var content = File.ReadAllText(filePath);

            var match = System.Text.RegularExpressions.Regex.Match(
                content,
                @"class\s+(\w+)(?:\s+extends\s+(\w+))?",
                System.Text.RegularExpressions.RegexOptions.Multiline
            );

            if (!match.Success)
            {
                Debug.LogWarning("Could not parse class declaration in file: " + filePath);
                return;
            }
            
            var className = match.Groups[1].Value;
            var parentName = match.Groups[2].Success ? match.Groups[2].Value : null;
            
            var propertyMatches = System.Text.RegularExpressions.Regex.Matches(
                content,
                @"(defineObsProperty|initializeProperty)\s*\(\s*""([^""]+)""\s*,\s*([^)]*)\)",
                System.Text.RegularExpressions.RegexOptions.Multiline
            );
            
            var properties = new List<ArtifactProperty>();
            foreach (System.Text.RegularExpressions.Match propMatch in propertyMatches)
            {
                var propName = propMatch.Groups[2].Value;
                var valueExpr = propMatch.Groups[3].Value;
                var inferredType = InferTypeFromValue(valueExpr);

                properties.Add(new ArtifactProperty {
                    Name = propName,
                    Type = inferredType,
                    Value = ConvertValueToType(valueExpr, inferredType)
                });
            }
            
            ParentMap[className] = parentName;
            PropertyMap[className] = properties;
        }
        
        /// <summary>
        /// Properties of a class, including those inherited from its parent classes, base class first.
        /// </summary>
        public static List<ArtifactProperty> GetAllProperties(string className)
        {
            var result = new List<ArtifactProperty>();
            var visited = new HashSet<string>();

            while (!string.IsNullOrEmpty(className) && !visited.Contains(className))
            {
                visited.Add(className);

                if (PropertyMap.TryGetValue(className, out var props))
                {
                    foreach (var prop in props.Where(p => !result.Contains(p)))
                    {
                        result.Add(prop);
                    }
                }

                if (!ParentMap.TryGetValue(className, out className))
                    break;
            }
            
            result.Reverse();

            return result;
        }
        
        private static void DisplayOkDialog(string title, string message)
        {
            EditorUtility.DisplayDialog(title, message, "OK");
        }

        // Converts the initial value written in Java to a C# value of the inferred type.
        private static object ConvertValueToType(string valueExpr, string typeName)
        {
            valueExpr = valueExpr.Trim();
    
            switch (typeName)
            {
                case "string":
                    var trimmed = valueExpr.Trim('"');
                    return trimmed == "null" ? "" : trimmed;
                case "bool":
                    return bool.Parse(valueExpr);
                case "float":
                    return float.Parse(valueExpr, System.Globalization.CultureInfo.InvariantCulture);
                case "list":
                    return InstantiateListByType(valueExpr);
                default:
                    return valueExpr;
            }
        }

        // Empty list of the info type that matches the expression; throws if none matches.
        private static object InstantiateListByType(string valueExpr)
        {
            var lowerPropName = valueExpr.ToLower();
                    
            foreach (var listType in from kvp in InfoTypeMap where lowerPropName.Contains(kvp.Key) select typeof(List<>).MakeGenericType(kvp.Value))
            {
                return System.Activator.CreateInstance(listType);
            }
                    
            throw new System.Exception($"Could not infer list type for property: {valueExpr}, please reference the documentation.");
        }

        // Type of a Java initial value: string, bool, float or list, "unknown" otherwise.
        private static string InferTypeFromValue(string valueExpr)
        {
            valueExpr = valueExpr.Trim();

            if (IsStringLiteral(valueExpr))
                return "string";

            if (IsBooleanLiteral(valueExpr))
                return "bool";

            if (IsFloatLiteral(valueExpr))
                return "float";

            return IsListExpression(valueExpr) ? "list" :
                "unknown";
        }
        
        private static bool IsStringLiteral(string valueExpr)
        {
            return valueExpr.StartsWith("\"") && valueExpr.EndsWith("\"");
        }

        private static bool IsBooleanLiteral(string valueExpr)
        {
            return valueExpr.Equals("true") || valueExpr.Equals("false");
        }

        private static bool IsFloatLiteral(string valueExpr)
        {
            return double.TryParse(valueExpr, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out _);
        }

        private static bool IsListExpression(string valueExpr)
        {
            return valueExpr.Contains("List") || valueExpr.StartsWith("[") || valueExpr.EndsWith("]");
        }
        
        // Parses every .java file under the source folder.
        private static void ScanArtifactsInternal()
        {
            var artifactFiles = Directory.GetFiles(ArtifactSourcePath, "*.java", SearchOption.AllDirectories);

            foreach (var file in artifactFiles)
            {
                ParseArtifact(file);
            }
        }

    }
}
