using System;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// One place of the base of operations, an entry of its <see cref="HomePlaces"/> list, with everything the base
    /// needs to know about it. Points and views are measured from the place's dock, the middle of its platform:
    /// X to the right, Y up, Z away from the camera.
    /// </summary>
    [Serializable]
    public sealed class HomePlace
    {
        [Tooltip("Stable id. Never change or reuse it once shipped.")]
        [SerializeField] string id = "";
        [SerializeField] string name = "";
        [Tooltip("The color of its title, its outline and its light. Never red, which is the enemy's.")]
        [ColorUsage(false)]
        [SerializeField] Color color = Color.white;
        [Tooltip("The sign beside its name.")]
        [SerializeField] PlaceSignKind emblem;
        [Tooltip("What it is for, in a few words, shown on the card.")]
        [SerializeField] string purpose = "";
        [Tooltip("One sentence about it, shown on the card.")]
        [TextArea]
        [SerializeField] string sentence = "";

        [Header("Where it stands")]
        [Tooltip("The dock of the wheel its platform is on: the part of the name after \"Dock.\".")]
        [SerializeField] string dock = "";
        [Tooltip("The point its title stands on.")]
        [SerializeField] Vector3 titlePoint = new Vector3(0f, 1.5f, 0f);
        [Tooltip("The shade behind its title: a dark tone of what lies behind it, so that it looks like a part of the picture. "
            + "Its alpha says how dense it is; over a bright cloud the words need more of it than over dark space.")]
        [SerializeField] Color titleShade = new Color(0.1f, 0.07f, 0.06f, 0.8f);
        [Tooltip("How far that shade fades out to the sides and above the title, in units of the panel. Over the planet it is wide "
            + "like a band of cloud, and right under a bright horizon it is low: over the glow it would look like a spot of dirt.")]
        [SerializeField] Vector2 titleShadeReach = new Vector2(96f, 44f);
        [Tooltip("Where its light hangs.")]
        [SerializeField] Vector3 lightPoint = new Vector3(0f, 1.6f, -0.4f);
        [Min(0.1f)]
        [SerializeField] float lightRange = 5f;

        [Tooltip("How far round the place pointing still counts as pointing at it, also where Command reaches behind or before "
            + "it. 0: only the place itself, as for Command, which reaches across the whole base.")]
        [Min(0f)]
        [SerializeField] float pointMargin = 0.35f;

        [Header("The camera's view of it as the player enters")]
        [SerializeField] Vector3 viewFrom = new Vector3(0f, 2.2f, -5f);
        [SerializeField] Vector3 viewAt = new Vector3(0f, 0.6f, 0f);

        [Header("How it looks")]
        [Tooltip("Shown once the place is built.")]
        [SerializeField] GameObject finishedModel;
        [Tooltip("Shown while the place is under construction.")]
        [SerializeField] GameObject siteModel;
        [Tooltip("The light that runs through the plan on its building site while it is highlighted.")]
        [SerializeField] PlacePulse pulse = new PlacePulse();

        [Header("What it leads to")]
        [Tooltip("Off while the place is under construction.")]
        [SerializeField] bool built;
        [SerializeField] PlaceDestination leadsTo;
        [Tooltip("The scene's path, for a place that leads to a scene.")]
        [SerializeField] string scenePath = "";
        [Tooltip("The training whose level and wait the place shows.")]
        [SerializeField] PlaceTraining training;

        public string Id => id;
        public string Name => name;
        public Color Color => color;
        public PlaceSignKind Emblem => emblem;
        public string Purpose => purpose;
        public string Sentence => sentence;
        public string Dock => dock;
        public Vector3 TitlePoint => titlePoint;
        public Color TitleShade => titleShade;
        public Vector2 TitleShadeReach => titleShadeReach;
        public Vector3 LightPoint => lightPoint;
        public float LightRange => lightRange;
        public float PointMargin => pointMargin;
        public Vector3 ViewFrom => viewFrom;
        public Vector3 ViewAt => viewAt;
        public PlacePulse Pulse => pulse;
        public bool Built => built;
        public PlaceDestination LeadsTo => leadsTo;
        public string ScenePath => scenePath;
        public PlaceTraining Training => training;

        /// <summary>The model for the state the place is in.</summary>
        public GameObject Model => built ? finishedModel : siteModel;

        /// <summary>True when what it leads to is there to be opened.</summary>
        public bool LeadsSomewhere =>
            leadsTo == PlaceDestination.MissionMap || (leadsTo == PlaceDestination.Scene && PlaceScenes.IsThere(scenePath));
    }
}
