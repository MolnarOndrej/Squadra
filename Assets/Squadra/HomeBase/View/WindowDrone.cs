using Squadra.HomeBase;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A small drone that keeps the bridge's windows clean, pane by pane along the front and back (<see cref="WindowRound"/>),
    /// with a work light on the glass before it. Runs on real time.
    /// </summary>
    public sealed class WindowDrone : MonoBehaviour
    {
        // What a builder carries; this one doesn't.
        const string PartName = "Part";
        const float FullTurn = 360f;

        [Tooltip("The dock of the citadel, whose axis the bridge goes round.")]
        [SerializeField] Transform citadel;
        [Tooltip("The builder drone's model.")]
        [SerializeField] GameObject model;
        [Min(0.01f)]
        [SerializeField] float size = 0.3f;

        [Header("The glass, as the citadel's model has it")]
        [Tooltip("How many panes there are all the way round.")]
        [Min(3)]
        [SerializeField] int panesRound = 24;
        [Tooltip("The first it cleans, counted from the citadel's right.")]
        [SerializeField] int firstPane = 12;
        [Min(2)]
        [SerializeField] int panes = 12;
        [Tooltip("The drone's distance from the axis and its height, at the foot of a pane.")]
        [SerializeField] Vector2 foot = new Vector2(1.075f, 4.35f);
        [Tooltip("The same at its top, under the roof's edge.")]
        [SerializeField] Vector2 head = new Vector2(1.095f, 4.435f);

        [Header("Its work")]
        [Min(0.1f)]
        [SerializeField] float wipeSeconds = 9f;
        [Min(0.1f)]
        [SerializeField] float moveSeconds = 2.2f;
        [Tooltip("The pane it is at as the base opens.")]
        [SerializeField] int startsAt = 4;
        [ColorUsage(false)]
        [SerializeField] Color lightColor = new Color(1f, 0.9f, 0.74f);
        [Min(0f)]
        [SerializeField] float lightStrength = 0.25f;
        [Min(0.05f)]
        [SerializeField] float lightRange = 0.45f;

        WindowRound round;
        Transform drone;
        Light work;
        double clock;
        float before;
        float lean;
        float bright;

        void Start()
        {
            if (citadel == null || model == null)
            {
                Debug.LogError("Squadra: the bridge's window drone lacks the citadel or its model. Run Squadra > Build Base of Operations Scene.", this);
                enabled = false;
                return;
            }

            round = new WindowRound(panes, wipeSeconds, moveSeconds);
            clock = startsAt * (wipeSeconds + moveSeconds);
            drone = Instantiate(model, transform).transform;
            drone.localScale = size * Vector3.one;
            Transform part = drone.Find(PartName);
            if (part != null) part.gameObject.SetActive(false);

            work = new GameObject("Work Light").AddComponent<Light>();
            work.transform.SetParent(drone, false);
            // Between its arms, on the glass.
            work.transform.localPosition = new Vector3(0f, 0f, 0.2f);
            work.type = LightType.Point;
            work.color = lightColor;
            work.range = lightRange;
            work.shadows = LightShadows.None;
            round.At(clock, out before, out _);
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime;
            clock += step;
            bool wipes = round.At(clock, out float along, out float high);

            // It leans the way it goes, a moment late, as everything that hovers.
            float speed = step > 0f ? (along - before) / step : 0f;
            before = along;
            lean = Mathf.Lerp(lean, Mathf.Clamp(speed * -22f, -16f, 16f), 1f - Mathf.Exp(-5f * step));
            bright = Mathf.MoveTowards(bright, wipes ? 1f : 0.35f, step);
            work.intensity = lightStrength * bright;

            float angle = (firstPane + 0.5f + along) * FullTurn / panesRound * Mathf.Deg2Rad;
            Vector2 at = Vector2.Lerp(foot, head, high);
            var outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            drone.SetPositionAndRotation(citadel.TransformPoint(outward * at.x + Vector3.up * at.y),
                citadel.rotation * Quaternion.LookRotation(-outward) * Quaternion.Euler(0f, 0f, lean));
        }
    }
}
