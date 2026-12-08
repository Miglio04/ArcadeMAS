using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using JaCa_Unity.Core.Types;
using UnityEditor;
using UnityEngine;

namespace JaCa_Unity.Editor
{
    [CustomPropertyDrawer(typeof(ConstantIdAttribute))]
    public class ConstantTypeIdDrawer : PropertyDrawer
    {
        private static readonly Dictionary<string, string[]> Cache = new();

        private static string[] GetTypes(string category)
        {
            if (Cache.TryGetValue(category, out var cached)) return cached;

            var types = TypeCache.GetTypesWithAttribute<ConstantProviderAttribute>()
                .Where(t => t.GetCustomAttributes<ConstantProviderAttribute>()
                    .Any(a => a.Category == category))
                .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue())
                .Distinct()
                .OrderBy(id => id)
                .ToArray();

            Cache[category] = types;
            return types;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.LabelField(position, label.text, "Use AgentTypeId on a string field");
                return;
            }
            
            var category = ((ConstantIdAttribute)attribute).Category;
            var types = GetTypes(category);
            var labels = types;
            var index = Array.IndexOf(types, property.stringValue);

            if (index < 0)
            {
                types = types.Append(property.stringValue).ToArray();
                labels = types.Select((type, i) => i == types.Length - 1 ? $"{type}" : type).ToArray();
                index = types.Length - 1;
            }
            
            EditorGUI.BeginProperty(position, label, property);
            EditorGUI.BeginChangeCheck();
            var chosen = EditorGUI.Popup(position, label.text, index, labels);
            if (EditorGUI.EndChangeCheck())
                property.stringValue = types[chosen];
            EditorGUI.EndProperty();
        }
    }
}