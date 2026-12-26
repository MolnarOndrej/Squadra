using UnityEngine;
using UnityEngine.InputSystem;

namespace Squadra
{
    /// <summary>
    /// The base's camera. It stands at one wide view that shows every place, swaying a little with the pointer, and
    /// flies to a place's close view and back. The wide view's middle 16:9 is always in the picture: a wider window
    /// shows more space at the sides, a narrower one more above and below. Runs on real time, whatever the game speed.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class HomeBaseCamera : MonoBehaviour
    {
        const float FittedAspect = 16f / 9f;

        [Header("The wide view")]
        [Tooltip("The point of the base in the middle of the picture.")]
        [SerializeField] Vector3 lookAt = new Vector3(-0.1f, 0.8f, 0f);
        [Tooltip("Degrees the camera looks down.")]
        [Range(0f, 80f)]
        [SerializeField] float pitch = 20f;
        [Min(1f)]
        [SerializeField] float distance = 26.5f;
        [Tooltip("The height of the view in degrees, in a 16:9 window.")]
        [Range(10f, 90f)]
        [SerializeField] float fieldOfView = 34f;

        [Header("The way in from the main menu")]
        [Tooltip("How far away the camera starts.")]
        [Min(1f)]
        [SerializeField] float arrivalDistance = 28.3f;
        [Min(0.05f)]
        [SerializeField] float arrivalSeconds = 2.6f;

        [Header("The sway with the pointer")]
        [Tooltip("Degrees the camera goes round the base with the pointer at the screen's edge: sideways, and up or down.")]
        [SerializeField] Vector2 sway = new Vector2(1.6f, 0.8f);
        [Min(0.01f)]
        [SerializeField] float swaySeconds = 0.7f;

        [Header("The flight to a place and back")]
        [Min(0.05f)]
        [SerializeField] float flightSeconds = 0.9f;
        [Min(0.05f)]
        [SerializeField] float returnSeconds = 1f;
        [Tooltip("Degrees the view narrows on the way to a place, for a sense of speed.")]
        [SerializeField] float flightZoom = 4f;

        Camera view;
        Vector2 swayed;
        Vector2 swaySpeed;
        Vector3 placeFrom;
        Vector3 placeAt;
        Vector3 startFrom;
        Quaternion startTurn;
        float startHeight;
        float height;
        float flown;
        float arriving;
        bool toPlace;
        bool turnedBack;

        public Camera View => view != null ? view : view = GetComponent<Camera>();

        /// <summary>How far the camera is on the way from the wide view (0) to a place (1).</summary>
        public float Flown => flown;

        /// <summary>True once a flight to a place has got there.</summary>
        public bool AtPlace => toPlace && flown >= 1f;

        /// <summary>
        /// Starts a little further out and draws in to the wide view. A flight to a place may set off meanwhile: it leaves
        /// from the wide view as it is then, which goes on drawing in underneath, so nothing jumps.
        /// </summary>
        public void DrawIn()
        {
            arriving = 1f;
        }

        /// <summary>Flies from where the camera is to a close view, both points in the scene.</summary>
        public void FlyTo(Vector3 from, Vector3 at)
        {
            // Still on its way out of another place: it goes on from there, not from the wide view.
            turnedBack = flown > 0f;
            if (turnedBack)
            {
                startFrom = transform.position;
                startTurn = transform.rotation;
                startHeight = height;
                flown = 0f;
            }

            placeFrom = from;
            placeAt = at;
            toPlace = true;
        }

        /// <summary>Stands at a close view at once, as if it had flown there.</summary>
        public void StandAt(Vector3 from, Vector3 at)
        {
            placeFrom = from;
            placeAt = at;
            toPlace = true;
            turnedBack = false;
            flown = 1f;
        }

        /// <summary>Flies back to the wide view.</summary>
        public void FlyBack()
        {
            toPlace = false;
            turnedBack = false;
        }

        /// <summary>
        /// Where a point of the scene lies in the wide view at rest, whatever the camera is doing now: 0 to 1 across the
        /// picture and up it.
        /// </summary>
        public Vector2 InWideView(Vector3 point)
        {
            Quaternion turn = Quaternion.Euler(pitch, 0f, 0f);
            Vector3 seen = Quaternion.Inverse(turn) * (point - lookAt) + Vector3.forward * distance;
            float half = Mathf.Tan(Fitted(fieldOfView, View.aspect) * 0.5f * Mathf.Deg2Rad) * seen.z;
            return new Vector2(0.5f + 0.5f * seen.x / (half * View.aspect), 0.5f + 0.5f * seen.y / half);
        }

        /// <summary>Call once a frame.</summary>
        public void Advance(float deltaTime)
        {
            arriving = Mathf.Max(0f, arriving - deltaTime / arrivalSeconds);
            flown = Mathf.Clamp01(flown + (toPlace ? deltaTime / flightSeconds : -deltaTime / returnSeconds));
            Vector2 target = Vector2.Scale(PointerFromMiddle(), sway);
            swayed = Vector2.SmoothDamp(swayed, target, ref swaySpeed, swaySeconds, Mathf.Infinity, Mathf.Max(deltaTime, 1e-5f));
            Place();
        }

        // -1 to 1 across the screen and up it; the middle without a pointer, and never past the screen's edge.
        static Vector2 PointerFromMiddle()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || Screen.width == 0 || Screen.height == 0) return Vector2.zero;

            Vector2 at = mouse.position.ReadValue();
            return new Vector2(Mathf.Clamp(at.x / Screen.width * 2f - 1f, -1f, 1f), Mathf.Clamp(at.y / Screen.height * 2f - 1f, -1f, 1f));
        }

        void Place()
        {
            // The camera goes the other way than the pointer, so the base seems to turn toward it.
            Quaternion turn = Quaternion.Euler(pitch - swayed.y, -swayed.x, 0f);
            // Squared, it is on the move already as the picture comes up, and settles at the end.
            float away = Mathf.Lerp(distance, arrivalDistance, arriving * arriving);
            Vector3 position = lookAt - turn * Vector3.forward * away;
            height = fieldOfView;
            if (turnedBack)
            {
                position = startFrom;
                turn = startTurn;
                height = Mathf.Lerp(startHeight, fieldOfView, flown);
            }

            if (flown > 0f)
            {
                // Sets off gently, whichever way it flies.
                float t = Mathf.SmoothStep(0f, 1f, toPlace ? flown : flown * flown);
                Quaternion close = Quaternion.LookRotation(placeAt - placeFrom, Vector3.up);
                position = Vector3.Lerp(position, placeFrom, t);
                turn = Quaternion.Slerp(turn, close, t);
                height -= flightZoom * Mathf.Sin(t * Mathf.PI * 0.5f);
            }

            transform.SetPositionAndRotation(position, turn);
            View.fieldOfView = Fitted(height, View.aspect);
        }

        // The view's height that keeps the width a 16:9 window shows, once the window is narrower than that.
        static float Fitted(float height, float aspect)
        {
            if (aspect >= FittedAspect || aspect <= 0f) return height;

            float half = Mathf.Tan(height * 0.5f * Mathf.Deg2Rad) * FittedAspect / aspect;
            return 2f * Mathf.Atan(half) * Mathf.Rad2Deg;
        }

#if UNITY_EDITOR
        // Shows the wide view in the editor as its values are tuned.
        void OnValidate()
        {
            if (!Application.isPlaying && isActiveAndEnabled) Place();
        }
#endif
    }
}
