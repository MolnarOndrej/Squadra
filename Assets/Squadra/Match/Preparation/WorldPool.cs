using System;
using System.Collections.Generic;

namespace Squadra.Preparation
{
    /// <summary>
    /// The stable IDs of one world type's surface materials, sorted and without repeats. This keeps
    /// the deal independent of the order in which the materials were found.
    /// </summary>
    public sealed class WorldPool
    {
        /// <summary>A pool with nothing in it, for a type no world uses.</summary>
        public static WorldPool Empty => new WorldPool(Array.Empty<string>());

        public WorldPool(IEnumerable<string> variantIds)
        {
            VariantIds = Clean(variantIds);
        }

        /// <summary>Surface variant IDs, sorted ordinally.</summary>
        public IReadOnlyList<string> VariantIds { get; }

        public bool HasVariant(string variantId)
        {
            foreach (string id in VariantIds)
                if (string.Equals(id, variantId, StringComparison.Ordinal)) return true;
            return false;
        }

        static IReadOnlyList<string> Clean(IEnumerable<string> values)
        {
            var set = new SortedSet<string>(StringComparer.Ordinal);
            if (values != null)
            {
                foreach (string value in values)
                {
                    string trimmed = value?.Trim();
                    if (!string.IsNullOrEmpty(trimmed)) set.Add(trimmed);
                }
            }

            return new List<string>(set);
        }
    }
}
