using JaCa_Unity.Avatars.VisionCones;
using UnityEditor;
using UnityEngine;

namespace JaCa_Unity.Editor
{
    [CustomPropertyDrawer(typeof(DrawIfParentHasAttribute))]
    public class DrawIfParentHasDrawer : PropertyDrawer
    {
        private bool ShouldDraw(SerializedProperty property)
        {
            var attr = (DrawIfParentHasAttribute)attribute;

            var component = property.serializedObject.targetObject as Component;
            if (!component) return false;

            var parent = component.transform.parent;
            if (!parent) return false;

            return parent.GetComponent(attr.ComponentType);
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            if (!ShouldDraw(property))
                return - EditorGUIUtility.standardVerticalSpacing;

            return EditorGUI.GetPropertyHeight(property, label);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (!ShouldDraw(property)) return;
            
            EditorGUI.PropertyField(position, property, label);
        }
    }
}