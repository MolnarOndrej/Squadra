using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The models the Showcase can show, in the order its picker lists them (<c>Showcase/Models.asset</c>).
    /// A model whose controls the Showcase already knows is added here and nowhere else. The first is the one
    /// the scene shows when it opens.
    /// </summary>
    public sealed class ShowcaseModels : ScriptableObject
    {
        [SerializeField] List<ShowcaseModel> models = new List<ShowcaseModel>();

        public IReadOnlyList<ShowcaseModel> Models => models;
    }
}
