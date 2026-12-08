using System;
using JaCa_Unity.Core.Types;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace script.environment
{
    
    /// <summary>
    /// Point where agents and the user can put down a grabbed object (Java SnapPointArtifact).
    /// Checking Snap To Surface moves it onto the surface below.
    /// </summary>
    [ExecuteInEditMode]
    public class SnapPointArtifact : Artifact
    {
        [SerializeField]
        public bool snapToSurface;

        // The type is always SnapPoint.
        protected override void Awake()
        {
            artifactType = string.IsNullOrEmpty(ArtifactType) ? ArtifactTypes.SnapPoint : ArtifactType;
            base.Awake();
        }

        public SnapPointArtifact(bool snapToSurface)
        {
            this.snapToSurface = snapToSurface;
        }
        
        // When Snap To Surface is checked, moves the point onto the surface below once and clears the flag.
        private void Update()
        {
            if (!snapToSurface) return;
            
            SnapToSurface();
            snapToSurface = false;
        }
        
        // Casts a ray downwards (layer Default, RayDistance metres) and moves the point to the hit.
        private void SnapToSurface()
        {
            var     transformPosition = transform.position;
            var     rayDirection = Vector3.down;
            var     layerMask = LayerMask.GetMask("Default");
            
            if (Physics.Raycast(transformPosition, rayDirection.normalized, out var hit, RayDistance, layerMask))
                transform.position = hit.point;
        }

        private const float RayDistance = 10f;
    }
}
