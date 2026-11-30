using System.Collections.Generic;
using Squadra.Viewpoint;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The one camera of every scene that shows the battlefield or the menu scenery. A scene tells it what
    /// it must show and which edges of the screen its UI covers; the camera's <see cref="Lens"/> works out
    /// the view, fitted to the window at any aspect ratio. A mission or a Sandbox run opens at the starting
    /// view and can then be zoomed and moved through the scene's <see cref="CameraControls"/>; a scene
    /// without controls, such as the main menu or the Sandbox in Edit Mode, shows its whole area and
    /// nothing moves it.
    ///
    /// It also adds a short shake on impacts near what the player is looking at. Its strength is in map
    /// units, so the closer the camera, the harder an impact shakes the screen; an impact off screen shakes
    /// it less the further away it is, and not at all beyond the shake's reach. The shake runs on game time,
    /// so it holds still while the mission is paused.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        [Tooltip("World-space rectangle shown whole until the scene hands the camera its battlefield, such as "
            + "the menu's scenery.")]
        [SerializeField] Rect content = new Rect(-8.9f, -5f, 17.8f, 10f);

        [Header("Zoom and movement")]
        [Tooltip("The area every mission and Sandbox run opens on, fitted to the window: the 16:9 view the "
            + "battlefield was designed for. The whole-map view is never smaller, so a smaller map is shown at "
            + "this scale rather than blown up.")]
        [SerializeField] Vector2 startingArea = new Vector2(17.8f, 10f);
        [Tooltip("The height of the map shown when zoomed in as close as the camera goes, in map units.")]
        [Min(0.1f)]
        [SerializeField] float closestHeight = 3.5f;
        [Tooltip("How far past the outermost worlds, with their orbits and names, the view can be moved, in map units.")]
        [Min(0f)]
        [SerializeField] float border = 1.5f;
        [Tooltip("How much one wheel notch or one press of + or - zooms, as a factor on the height of the map shown.")]
        [Min(1.01f)]
        [SerializeField] float zoomStep = 1.25f;
        [Tooltip("Seconds a zoom, or Home's way to the whole map, takes to reach its target.")]
        [Min(0f)]
        [SerializeField] float zoomEaseSeconds = 0.15f;
        [Tooltip("How fast the keys and the screen edges move the view, in screen heights per second. It looks "
            + "the same at every zoom.")]
        [Min(0f)]
        [SerializeField] float moveSpeed = 1f;
        [Tooltip("Seconds that keyboard and edge movement take to reach full speed. They stop at once.")]
        [Min(0f)]
        [SerializeField] float moveEaseSeconds = 0.15f;
        [Tooltip("Seconds the view takes to ease back to the whole map when a mission ends.")]
        [Min(0f)]
        [SerializeField] float wholeMapEaseSeconds = 1f;

        [Header("Shake")]
        [SerializeField] float shakeDecay = 5f;
        [Tooltip("The strongest shake, in map units: a view zoomed in shows it larger on screen.")]
        [SerializeField] float maxShake = 0.3f;
        [Tooltip("How far outside the view an impact still shakes the screen, fading out, in heights of the "
            + "view. An impact in view shakes it fully.")]
        [Min(0f)]
        [SerializeField] float shakeReach = 0.5f;

        readonly CameraTuning tuning = new CameraTuning();
        Camera cam;
        CameraView lens;
        float shake;
        Vector2 shakeOffset;

        public Camera Camera
        {
            get
            {
                if (cam == null) cam = GetComponent<Camera>();
                return cam;
            }
        }

        /// <summary>
        /// The view and how it zooms and moves. Until a scene frames or opens its battlefield, it shows the
        /// content rectangle whole.
        /// </summary>
        public CameraView Lens
        {
            get
            {
                if (lens == null)
                {
                    Tune();
                    lens = new CameraView(tuning);
                    lens.Frame(ToArea(content), CoveredEdges.None, Camera.aspect);
                }

                lens.SetAspect(Camera.aspect);
                return lens;
            }
        }

        /// <summary>The world-space rectangle the camera shows, ignoring shake.</summary>
        public Rect View
        {
            get
            {
                MapArea view = Lens.Shown;
                return new Rect((float)view.XMin, (float)view.YMin, (float)view.Width, (float)view.Height);
            }
        }

        /// <summary>
        /// Shows <paramref name="area"/> whole from now on, fitted to the part of the window that
        /// <paramref name="coveredEdges"/> leaves free, at whatever aspect ratio the window has or is resized
        /// to. Nothing in the scene moves.
        /// </summary>
        public void Frame(Rect area, CoveredEdges coveredEdges)
        {
            content = area;
            Lens.Frame(ToArea(area), coveredEdges, Camera.aspect);
            Apply();
        }

        /// <summary>
        /// Opens a mission or a Sandbox run on <paramref name="area"/>: at the starting view, centred on the
        /// one of <paramref name="startingWorlds"/> furthest from the middle of the map, ready to be zoomed
        /// and moved inside the part of the window <paramref name="coveredEdges"/> leaves free.
        /// </summary>
        public void Open(Rect area, CoveredEdges coveredEdges, IReadOnlyList<Vector2> startingWorlds)
        {
            content = area;
            var points = new MapPoint[startingWorlds.Count];
            for (int i = 0; i < points.Length; i++)
                points[i] = new MapPoint(startingWorlds[i].x, startingWorlds[i].y);

            Lens.Open(ToArea(area), coveredEdges, Camera.aspect, points);
            Apply();
        }

        /// <summary>
        /// Shakes the screen for an impact of <paramref name="amplitude"/> map units at
        /// <paramref name="at"/>: fully when it is in view, fading out to nothing at the shake's reach.
        /// </summary>
        public void Shake(float amplitude, Vector2 at)
        {
            MapArea view = Lens.Shown;
            double reach = shakeReach * view.Height;
            double distance = view.DistanceTo(new MapPoint(at.x, at.y));
            float share = reach > 0 ? Mathf.Clamp01(1f - (float)(distance / reach)) : distance > 0 ? 0f : 1f;
            shake = Mathf.Min(maxShake, Mathf.Max(shake, amplitude * share));
        }

        /// <summary>Puts the camera where the lens says, with the current shake. Called after the lens moved.</summary>
        public void Apply()
        {
            Camera camera = Camera;
            Rect view = View;
            camera.orthographic = true;
            camera.orthographicSize = view.height * 0.5f;

            Vector2 center = view.center + shakeOffset;
            transform.position = new Vector3(center.x, center.y, -10f);
        }

        // A scene may already have opened its battlefield in an Awake that ran first: the lens is kept.
        void OnEnable()
        {
            LateUpdate();
        }

        // An Inspector change is used at once, also while playing.
        void OnValidate()
        {
            Tune();
        }

        void LateUpdate()
        {
            shakeOffset = Vector2.zero;
            if (Application.isPlaying && shake > 0.0005f)
            {
                float t = Time.time * 38f;
                shakeOffset = new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * (2f * shake);
                shake = Mathf.MoveTowards(shake, 0f, shakeDecay * shake * Time.deltaTime + 0.02f * Time.deltaTime);
            }

            Apply();
        }

        void Tune()
        {
            tuning.StartingWidth = startingArea.x;
            tuning.StartingHeight = startingArea.y;
            tuning.ClosestHeight = closestHeight;
            tuning.Border = border;
            tuning.ZoomStep = zoomStep;
            tuning.ZoomEaseSeconds = zoomEaseSeconds;
            tuning.MoveSpeed = moveSpeed;
            tuning.MoveEaseSeconds = moveEaseSeconds;
            tuning.WholeMapEaseSeconds = wholeMapEaseSeconds;
        }

        static MapArea ToArea(Rect area)
        {
            return new MapArea(area.x, area.y, area.width, area.height);
        }
    }
}
