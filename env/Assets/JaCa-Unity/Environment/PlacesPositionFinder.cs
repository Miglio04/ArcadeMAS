using System.Collections;
using UnityEngine;

namespace script.environment
{
    /// <summary>
    /// Position of a place by name, for the movement models (on envManager). NodesPositionFinder is the
    /// version for the topological graph.
    /// </summary>
    public abstract class PlacesPositionFinder: MonoBehaviour
    {
        public abstract bool HasPlace(string placeName);

        public abstract bool TryGetPlacePosition(string placeName, out Vector3 position);
    }
}