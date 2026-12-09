using System;
using UnityEngine;

namespace JaCa_Unity.Core.Types
{
        [AttributeUsage(AttributeTargets.Class)]
        public sealed class ConstantProviderAttribute : Attribute
        {
            public readonly string Category;
            public ConstantProviderAttribute(string category) => Category = category;
        }

        [AttributeUsage(AttributeTargets.Field)]
        public sealed class ConstantIdAttribute : PropertyAttribute
        {
            public readonly string Category;
            public ConstantIdAttribute(string category) => Category = category;
        }
}