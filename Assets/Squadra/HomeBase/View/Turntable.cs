using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The turntable in the Hangar: it slowly shows the commander's Dart from another side and turns back, and sets off at
    /// once when its place is highlighted. <see cref="BaseSquadrons"/> puts it on the object of that name in the place's
    /// model, and the Dart on it. Runs on real time.
    /// </summary>
    sealed class Turntable : MonoBehaviour
    {
        // The object in a place's model, its origin on the axis it turns about.
        public const string Mark = "Turntable";

        const float Degrees = 70f;
        const float TurnSeconds = 14f;
        const float RestSeconds = 12f;
        // It first turns when the base has woken.
        const float Rested = 7f;

        readonly TurntableRound round = new TurntableRound(Degrees, TurnSeconds, RestSeconds, Rested);
        PlaceSite site;
        Quaternion stands;
        bool highlighted;

        void Start()
        {
            site = GetComponentInParent<PlaceSite>();
            stands = transform.localRotation;
        }

        void Update()
        {
            bool lit = site != null && site.Highlighted;
            if (lit && !highlighted) round.SetOff();
            highlighted = lit;
            round.Advance(Time.unscaledDeltaTime);
            transform.localRotation = Quaternion.AngleAxis(round.Angle, Vector3.up) * stands;
        }
    }
}
