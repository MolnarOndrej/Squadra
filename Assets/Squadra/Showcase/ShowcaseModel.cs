using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// One model the Showcase can show, an entry of its <see cref="ShowcaseModels"/> list: the name the
    /// picker gives it, the model, and the closest the game ever shows it, where the Showcase starts.
    /// </summary>
    [Serializable]
    public sealed class ShowcaseModel
    {
        [Tooltip("Its name in the Showcase's model picker.")]
        [SerializeField] string name = "Model";

        [Tooltip("The model, laid in the middle of the scene as the game lays it: flat in the battlefield's plane, "
            + "front along +X and top toward the camera. The controls it offers decide the Showcase's sections.")]
        [SerializeField] GameObject model;

        [Tooltip("Its closest view: the height of the view at the model, in the model's lengths, when the game "
            + "shows it largest. The presets show it from there. The Dart's is the training still size.")]
        [Min(0.05f)]
        [SerializeField] float closestView = 2f;

        public string Name => name;

        public GameObject Model => model;

        /// <summary>The height of the view at the model when the game shows it largest, in the model's lengths.</summary>
        public float ClosestView => closestView;
    }
}
