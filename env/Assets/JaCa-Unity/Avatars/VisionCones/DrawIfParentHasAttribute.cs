using System;
using UnityEngine;

namespace JaCa_Unity.Avatars.VisionCones
{
    [AttributeUsage(AttributeTargets.Field)]
    public class DrawIfParentHasAttribute : PropertyAttribute
    {
        public readonly Type ComponentType;
    
        public DrawIfParentHasAttribute(Type componentType, bool includeAncestors = false)
        {
            ComponentType = componentType;
        }
    }
}