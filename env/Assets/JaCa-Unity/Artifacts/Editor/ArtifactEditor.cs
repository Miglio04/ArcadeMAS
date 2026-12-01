using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using script.core.util;
using UnityEngine;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using System.Text.RegularExpressions;

/// <summary>
/// Custom Inspector of Artifact and of its subclasses. Below the default fields it shows the observable
/// properties of the Java class (read by ArtifactResolver) and three menus to choose the operations
/// sent by ExecutePrimaryAction, ExecuteSecondaryAction and ExecuteTertiaryAction.
/// </summary>
[CustomEditor(typeof(Artifact), true)]
public class ArtifactEditor : Editor
{

    // UXML of the UI Toolkit version of the Inspector, currently unused.
    public VisualTreeAsset visualTree;
    private readonly string javaFolderPath = JavaArtifactLocator.JavaSourceRoot;
    private Artifact _artifactScript;
    private ArtifactTypeEnum _artifactType;
    private VisualElement _root;

    private PropertyField _property;
    private List<string> _propertyNames;

    private void OnEnable()
    {
        _artifactScript = (Artifact)target;
        _artifactType = _artifactScript.ArtifactType;        
    }
    
    // Returns null, so that Unity draws the Inspector with OnInspectorGUI.
    public override VisualElement CreateInspectorGUI()
    {
        return null;
    }

    /// <summary>
    /// Draws the default fields, an editable field for every Java property (lists element by element) and
    /// the action menus with the operations found in the Java class. Property changes are applied after
    /// the loop; any change marks the artifact as dirty.
    /// </summary>
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        var properties = _artifactScript.Properties;

        if (properties == null || properties.Count == 0)
        {
            EditorGUILayout.HelpBox("No properties found for this artifact type.", MessageType.Info);
            return;
        }
        
        EditorGUILayout.Space(10);
        var headerStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 20,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };
        EditorGUILayout.LabelField("Artifact Properties", headerStyle);
        EditorGUILayout.Space(6);

        var pendingChanges = new Dictionary<string, object>();

        foreach (var (key, propertyValue) in properties)
        {
            var propertyType = ResolvePropertyType(propertyValue);
            var propertyName = ToDisplayLabel(key);

            switch (propertyType)
            {
                case "boolean":
                    var newBool = EditorGUILayout.Toggle(propertyName, propertyValue is true);
                    if ((bool)propertyValue != newBool)
                        pendingChanges[key] = newBool;
                    break;
                case "int":
                    var newInt = EditorGUILayout.IntField(propertyName, propertyValue is int i ? i : 0);
                    if ((int)propertyValue != newInt)
                        pendingChanges[key] = newInt;
                    break;
                case "float":
                    var newFloat = EditorGUILayout.FloatField(propertyName, propertyValue is float f ? f : 0f);
                    if (!Mathf.Approximately((float)propertyValue, newFloat))
                        pendingChanges[key] = newFloat;
                    break;
                case "list":
                    if (propertyValue is IList list)
                    {
                        var foldout = EditorGUILayout.BeginFoldoutHeaderGroup(true, propertyName);
                        if (foldout)
                        {
                            EditorGUI.indentLevel++;
                            
                            for (var j = 0; j < list.Count; j++)
                            {
                                var element = list[j];
                                if (element == null)
                                {
                                    EditorGUILayout.LabelField($"[{j}] (null)");
                                    continue;
                                }

                                var elementType = element.GetType();
                                EditorGUILayout.LabelField($"[{j}] {elementType.Name}", EditorStyles.boldLabel);
                                EditorGUI.indentLevel++;

                                foreach (var field in elementType.GetFields(BindingFlags.Public | BindingFlags.Instance))
                                {
                                    var fieldValue = field.GetValue(element);
                                    var fieldType = field.FieldType;

                                    if (fieldType == typeof(string))
                                        field.SetValue(element, EditorGUILayout.TextField(ToDisplayLabel(field.Name), fieldValue as string));
                                    else if (fieldType == typeof(int))
                                        field.SetValue(element, EditorGUILayout.IntField(ToDisplayLabel(field.Name), (int)(fieldValue ?? 0)));
                                    else if (fieldType == typeof(float) || fieldType == typeof(double))
                                        field.SetValue(element, EditorGUILayout.FloatField(ToDisplayLabel(field.Name), Convert.ToSingle(fieldValue ?? 0f)));
                                    else if (fieldType == typeof(bool))
                                        field.SetValue(element, EditorGUILayout.Toggle(ToDisplayLabel(field.Name), (bool)(fieldValue ?? false)));
                                    else if (fieldType.IsEnum)
                                        field.SetValue(element, EditorGUILayout.EnumPopup(ToDisplayLabel(field.Name), (Enum)fieldValue));
                                    else
                                        EditorGUILayout.LabelField($"{field.Name}: {fieldValue}");
                                }

                                EditorGUI.indentLevel--;
                                EditorGUILayout.Space(4);

                                if (GUILayout.Button($"Remove {elementType.Name}"))
                                {
                                    list.RemoveAt(j);
                                    break;
                                }

                                EditorGUILayout.Space(6);
                            }

                            if (GUILayout.Button($"Add new {list.GetType().GetGenericArguments()[0].Name}"))
                            {
                                var elementType = list.GetType().GetGenericArguments()[0];
                                list.Add(Activator.CreateInstance(elementType));
                            }

                            EditorGUI.indentLevel--;
                        }

                        EditorGUILayout.EndFoldoutHeaderGroup();
                    }
                    break;
                default:
                    EditorGUILayout.TextField(propertyName, propertyValue?.ToString() ?? "");
                    break;
            }
        }

        foreach (var (key, value) in pendingChanges)
        {
            properties[key] = value;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("JaCaMo Dynamic Interaction", EditorStyles.boldLabel);

        var artifactTypeString = _artifactScript.GetArtifactTypeName();
        var javaClassName = artifactTypeString + "Artifact";
        var extractedActions = ExtractFunctionsFromJava(javaClassName);

        if (extractedActions.Length > 0)
        {
            var optionsList = new List<string> { "None" };
            optionsList.AddRange(extractedActions);
            var availableActions = optionsList.ToArray();

            EditorGUILayout.Space();

            var primaryIndex = Mathf.Max(0, Array.IndexOf(availableActions, _artifactScript.primaryActionToTrigger));
            primaryIndex = EditorGUILayout.Popup("Primary Action", primaryIndex, availableActions);
            _artifactScript.primaryActionToTrigger = availableActions[primaryIndex];

            var secondaryIndex = Mathf.Max(0, Array.IndexOf(availableActions, _artifactScript.secondaryActionToTrigger));
            secondaryIndex = EditorGUILayout.Popup("Secondary Action", secondaryIndex, availableActions);
            _artifactScript.secondaryActionToTrigger = availableActions[secondaryIndex];

            var tertiaryIndex = Mathf.Max(0, Array.IndexOf(availableActions, _artifactScript.tertiaryActionToTrigger));
            tertiaryIndex = EditorGUILayout.Popup("Tertiary Action", tertiaryIndex, availableActions);
            _artifactScript.tertiaryActionToTrigger = availableActions[tertiaryIndex];
        }
        else
        {
            EditorGUILayout.HelpBox($"Impossibile trovare funzioni. Controlla che il file {javaClassName}.java esista nel percorso: {javaFolderPath} e contenga metodi public/@OPERATION.", MessageType.Warning);
        }

        if (GUI.changed)
        {
            EditorUtility.SetDirty(_artifactScript);
        }
    }

    // Names of the "public void" operations (@OPERATION or @INTERNAL_OPERATION) of the Java class, init excluded.
    private string[] ExtractFunctionsFromJava(string javaClassName)
    {
        var fullPath = JavaArtifactLocator.FindJavaFile(javaClassName);

        if (fullPath == null)
        {
            return Array.Empty<string>();
        }

        var foundFunctions = new List<string>();
        var fileContent = File.ReadAllText(fullPath);
        var functionRegex = new Regex(@"@(?:INTERNAL_)?OPERATION\s+public\s+void\s+([a-zA-Z0-9_]+)\s*\(");
        var matches = functionRegex.Matches(fileContent);

        foreach (Match match in matches)
        {
            var functionName = match.Groups[1].Value;

            if (functionName != "init" && !foundFunctions.Contains(functionName))
            {
                foundFunctions.Add(functionName);
            }
        }

        return foundFunctions.ToArray();
    }

    // UI Toolkit version, currently unused: shows the <type>Properties field and hides the other fields.
    private void ShowAndHide(string propertyName)
    {
        _propertyNames = _artifactScript.PropertyNames;        
        if (_propertyNames == null) return;
        
        _property = _root.Q<PropertyField>(propertyName);
        if (_property != null)
        {
            Debug.Log("Showing " + propertyName);
            _property.style.display = DisplayStyle.Flex;
        }
        
        foreach(var propName in _propertyNames)
        {
            if (propName == propertyName) continue;
            
            if (propName == "snapToSurface") continue;
            
            var propField = _root.Q<PropertyField>(propName);
            if (propField == null) continue;
            
            if (_artifactType == ArtifactTypeEnum.SnapPoint && propName == "artifactType") continue;
            
            Debug.Log("Hiding " + propName);
            propField.style.display = DisplayStyle.None;
        }
    }
    
    // Name of the value type, used to choose the field to draw.
    private static string ResolvePropertyType(object propertyValue)
    {
        var propertyType = "string";
        if (propertyValue != null)
        {
            var type = propertyValue.GetType();
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                propertyType = "list";
            }
            else
            {
                propertyType = type.Name.ToLower();
            }
        }

        return propertyType;
    }
    
    // Turns a camelCase name into a label ("roomNode" becomes "Room Node").
    private static string ToDisplayLabel(string rawName)
    {
        if (string.IsNullOrEmpty(rawName)) return "";
        System.Text.StringBuilder sb = new();
        sb.Append(char.ToUpper(rawName[0]));

        for (var i = 1; i < rawName.Length; i++)
        {
            if (char.IsUpper(rawName[i]) && rawName[i - 1] != ' ')
                sb.Append(' ');
            sb.Append(rawName[i]);
        }

        return sb.ToString();
    }
}
