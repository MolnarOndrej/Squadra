using UnityEditor;
using UnityEngine;

namespace Squadra.EditorTools
{
    /// <summary>
    /// Takes the colliders off the small parts of the base's models as they are imported. An object whose name ends in
    /// <c>.Detail</c> (<c>Art/HomeBase/kit.py</c>) is only seen: the large form it belongs to is what the player points
    /// at and what a highlight's outline goes round.
    /// </summary>
    sealed class HomeBaseModelImport : AssetPostprocessor
    {
        const string DetailSuffix = ".Detail";

        void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith(HomeBaseAssets.ModelFolder + "/", System.StringComparison.Ordinal)) return;

            foreach (MeshCollider collider in model.GetComponentsInChildren<MeshCollider>())
            {
                if (collider.name.EndsWith(DetailSuffix, System.StringComparison.Ordinal)) Object.DestroyImmediate(collider);
            }
        }
    }
}
