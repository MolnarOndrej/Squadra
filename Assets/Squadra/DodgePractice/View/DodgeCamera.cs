using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Dodge Practice's chase camera, close behind the Dart and a little above it. It trails a little of the Dart's
    /// move, a moment late, and keeps its heading, holding its framing whatever the Dart does. Its view widens a touch
    /// as each move starts, more for a last-call dodge, and a little as the world's pace rises and through a rush; a
    /// hit shakes it, as hard as the player chose in Settings. Everything runs on the drill's time, and placing it
    /// allocates nothing.
    ///
    /// It sits on the stage (<see cref="DodgeStage"/>), in whose space it is placed, and moves the camera it is given.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeCamera : MonoBehaviour
    {
        [SerializeField] Camera view;
        [Tooltip("The style every scene's camera shares; it says how strong each Screen Shake choice in Settings is.")]
        [SerializeField] CameraStyle style;
        [Tooltip("Where the camera sits, from the Dart's middle: close behind it and a little above, so the Dart's "
            + "moves and its thrusters show up close, high enough to see the lanes from the sides and below.")]
        [SerializeField] Vector3 cameraOffset = new Vector3(0f, 0.85f, -2.1f);
        [Tooltip("The point the camera looks at, from the Dart's middle.")]
        [SerializeField] Vector3 lookAt = new Vector3(0f, -0.15f, 0.5f);
        [SerializeField, Range(20f, 90f)] float fieldOfView = 50f;
        [Tooltip("How much of the Dart's move the camera follows: 0 holds it still, 1 keeps the Dart in place.")]
        [SerializeField, Range(0f, 1f)] float follow = 0.2f;
        [Tooltip("Roughly how many seconds the camera takes to catch up with the Dart.")]
        [SerializeField] float followLag = 0.12f;
        [Tooltip("How far a bolt's hit shakes the camera at first; a wide ray's, harder, shakes it farther.")]
        [SerializeField] float shakeDistance = 0.05f;
        [Tooltip("Seconds a hit's shake takes to die away.")]
        [SerializeField] float shakeSeconds = 0.35f;
        [Tooltip("Degrees the view widens as a move starts.")]
        [SerializeField] float moveKick = 2.5f;
        [Tooltip("Degrees the view widens for a last-call dodge.")]
        [SerializeField] float lastCallKick = 6f;
        [Tooltip("Seconds the view takes to widen and come back.")]
        [SerializeField] float kickSeconds = 0.35f;
        [Tooltip("Degrees the view widens at twice the base pace, the world rushing past faster.")]
        [SerializeField] float paceWidening = 3f;
        [Tooltip("Degrees the view widens more through a rush.")]
        [SerializeField] float rushWidening = 3f;
        [Tooltip("How far the camera turns after the Dart as it flies away: 0 looks on ahead, 1 keeps it in the middle.")]
        [SerializeField, Range(0f, 1f)] float watchLeaving = 0.25f;

        Vector3 cameraFollow;
        double hitAt = double.NegativeInfinity;
        float hitWeight = 1f;
        double kickAt = double.NegativeInfinity;
        float kickSize;

        /// <summary>The camera the drill is seen through.</summary>
        public Camera View => view;

        /// <summary>Where the camera sits at rest, from the Dart's middle, in the stage's space.</summary>
        public Vector3 Offset => cameraOffset;

        void Awake()
        {
            if (style == null)
                Debug.LogError("Squadra: Dodge Practice's camera has no camera style and ignores the Screen Shake setting. "
                    + "Run Squadra > Build Dodge Practice Scene.", this);
        }

        /// <summary>A move starts at <paramref name="at"/>: the view widens a touch.</summary>
        public void StartMove(double at)
        {
            Kick(at, moveKick);
        }

        /// <summary>A last-call dodge at <paramref name="at"/>: the view widens more.</summary>
        public void StartLastCall(double at)
        {
            Kick(at, lastCallKick);
        }

        /// <summary>
        /// A hit at <paramref name="at"/> shakes the camera, <paramref name="weight"/> times as far as a bolt's does.
        /// </summary>
        public void StartHit(double at, float weight)
        {
            hitAt = at;
            hitWeight = weight;
        }

        /// <summary>
        /// Places the camera for the moment <paramref name="now"/>, with the Dart drawn at <paramref name="dart"/> in
        /// the stage's space, the world flying past at <paramref name="pace"/> and the drill <paramref name="rush"/> of
        /// the way into a rush's look. It keeps its heading: it trails a share of the Dart's move a moment late, and a
        /// hit shakes it. Only as the Dart leaves the drill, <paramref name="away"/> from its place in it, does the camera
        /// stay behind and turn after it.
        /// </summary>
        public void Place(double now, Vector3 dart, Vector3 away, float pace, float rush, float deltaTime)
        {
            if (view == null) return;

            Vector3 target = dart * follow;
            float step = followLag > 0f ? 1f - Mathf.Exp(-deltaTime / followLag) : 1f;
            cameraFollow = Vector3.Lerp(cameraFollow, target, step);

            Vector3 shake = Vector3.zero;
            float since = (float)(now - hitAt);
            if (since >= 0f && since < shakeSeconds)
            {
                float left = 1f - since / shakeSeconds;
                float strength = style != null ? style.ShakeStrength(GameSettings.ScreenShake) : 1f;
                shake = new Vector3(Mathf.Sin(since * 61f), Mathf.Sin(since * 47f + 1.3f), 0f)
                    * (shakeDistance * hitWeight * left * left * strength);
            }

            Vector3 ahead = lookAt - cameraOffset;
            if (away.sqrMagnitude > 0f)
            {
                // It takes its eyes off the drill gently: more as the Dart gets farther.
                float watch = watchLeaving * Mathf.SmoothStep(0f, 1f, away.magnitude / 9f);
                ahead = Vector3.Slerp(ahead.normalized, (dart + away - cameraOffset - cameraFollow).normalized, watch);
            }

            view.transform.SetPositionAndRotation(transform.TransformPoint(cameraOffset + cameraFollow + shake),
                Quaternion.LookRotation(transform.TransformDirection(ahead), transform.up));
            view.fieldOfView = fieldOfView + KickAt(now) + paceWidening * Mathf.Max(0f, pace - 1f) + rushWidening * rush;
        }

        void Kick(double at, float size)
        {
            // A kick still widening the view more than this one keeps going.
            if (KickAt(at) >= size) return;

            kickAt = at;
            kickSize = size;
        }

        // How many degrees the view is widened at a moment: quickly out, eased back.
        float KickAt(double at)
        {
            float t = (float)(at - kickAt);
            if (t < 0f || t >= kickSeconds || kickSize <= 0f) return 0f;

            const float Out = 0.05f;
            if (t < Out) return kickSize * t / Out;
            float back = 1f - (t - Out) / Mathf.Max(0.001f, kickSeconds - Out);
            return kickSize * back * back;
        }
    }
}
