using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Which place of the base a pointer is on. A place with an area of its own (<see cref="PlaceArea"/>) is meant
    /// anywhere inside it, even where a part of Command passes in front, unless the pointer is on another such place
    /// itself. A building's plan counts as the building, so nothing is pointed at through its frame. Command, whose horns
    /// and roads reach across the whole base, has no area: it is meant only where the pointer is on the citadel itself and
    /// on no other place.
    /// </summary>
    sealed class PlacePointing
    {
        const float Reach = 200f;

        readonly IReadOnlyList<PlaceSite> sites;
        readonly Dictionary<Collider, int> parts = new Dictionary<Collider, int>();

        public PlacePointing(IReadOnlyList<PlaceSite> sites)
        {
            this.sites = sites;
            for (int i = 0; i < sites.Count; i++)
            {
                foreach (MeshCollider solid in sites[i].Solids) parts[solid] = i;
                foreach (MeshCollider plan in sites[i].Plans) parts[plan] = i;
            }
        }

        /// <summary>The place's number in the list, or -1 where the pointer is on none.</summary>
        public int At(Ray ray)
        {
            int struck = Physics.Raycast(ray, out RaycastHit hit, Reach) && parts.TryGetValue(hit.collider, out int part) ? part : -1;
            if (struck >= 0 && sites[struck].Area != null) return struck;

            int nearest = -1;
            float least = float.MaxValue;
            for (int i = 0; i < sites.Count; i++)
            {
                PlaceArea area = sites[i].Area;
                if (area == null || !area.Meets(ray, Reach, out float distance) || distance >= least) continue;

                least = distance;
                nearest = i;
            }

            return nearest >= 0 ? nearest : struck;
        }
    }
}
