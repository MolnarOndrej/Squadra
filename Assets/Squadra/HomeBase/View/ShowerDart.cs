using Squadra.Visuals;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The Dart practicing at the edge of the meteor shower. It coasts with its engine dark and slips from one side of
    /// the lane to the other, banking into each move; while the Evasion Field is highlighted it dodges again and again.
    /// A stand-in for the flight the base's Darts get with the battlefield Dart.
    /// </summary>
    public sealed class ShowerDart : MonoBehaviour, IPlaceLoop
    {
        [Tooltip("The Dart's close-up model: front along +X, top along -Z.")]
        [SerializeField] GameObject dartModel;
        [Tooltip("How far to each side it slips.")]
        [SerializeField] float reach = 0.8f;
        [Tooltip("Seconds between two moves, at rest and highlighted.")]
        [Min(0.2f)]
        [SerializeField] float pause = 4.5f;
        [Min(0.2f)]
        [SerializeField] float pauseHighlighted = 1.1f;
        [Tooltip("Seconds a move takes.")]
        [Min(0.1f)]
        [SerializeField] float moveSeconds = 0.9f;
        [Tooltip("Degrees it banks at most.")]
        [SerializeField] float bank = 42f;

        Transform dart;
        float side;
        float speed;
        float target;
        float sinceMove;
        float roll;
        float level;

        public void SetHighlight(float highlight)
        {
            level = highlight;
        }

        void Start()
        {
            if (dartModel == null) return;

            dart = new GameObject("Dart").transform;
            dart.SetParent(transform, false);
            GameObject model = Instantiate(dartModel, dart);
            // From the battlefield's plane, front along +X and top toward the camera, to front ahead and top up.
            model.transform.localRotation = Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            IEngineControl engine = model.GetComponentInChildren<IEngineControl>();
            if (engine != null) engine.Engine = EngineState.HoldingStill;
            target = side = -reach;
        }

        void Update()
        {
            if (dart == null) return;

            float step = Time.unscaledDeltaTime;
            sinceMove += step;
            if (sinceMove >= Mathf.Lerp(pause, pauseHighlighted, level))
            {
                sinceMove = 0f;
                target = -target;
            }

            side = Mathf.SmoothDamp(side, target, ref speed, moveSeconds * 0.4f, Mathf.Infinity, Mathf.Max(step, 1e-5f));
            float leaning = Mathf.Clamp(speed / (2f * reach / moveSeconds), -1f, 1f) * -bank;
            roll = Mathf.Lerp(roll, leaning, 1f - Mathf.Exp(-8f * step));
            dart.SetLocalPositionAndRotation(new Vector3(side, 0f, 0f), Quaternion.Euler(0f, 0f, roll));
        }
    }
}
