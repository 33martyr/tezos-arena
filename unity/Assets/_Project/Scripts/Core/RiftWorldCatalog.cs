using System.Collections.Generic;
using UnityEngine;

namespace TezosArena.Core
{
    /// <summary>
    /// Ordered catalog of destination worlds selectable through the Rift Gate.
    /// </summary>
    [CreateAssetMenu(fileName = "RiftWorldCatalog", menuName = "TezosArena/Rift Gate/World Catalog")]
    public sealed class RiftWorldCatalog : ScriptableObject
    {
        public List<RiftWorldDefinition> worlds = new List<RiftWorldDefinition>();

        public int Count => worlds != null ? worlds.Count : 0;

        public RiftWorldDefinition GetWorld(int index)
        {
            if (worlds == null || worlds.Count == 0) return null;
            int wrapped = ((index % worlds.Count) + worlds.Count) % worlds.Count;
            return worlds[wrapped];
        }
    }
}
