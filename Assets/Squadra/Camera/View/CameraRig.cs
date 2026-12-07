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

        [Tooltip("How the camera zooms, moves and shakes, shared by every scene's camera.")]
        [SerializeField] CameraStyle style;

        readonly CameraTuning tuning = new CameraTuning();
        CameraStyle defaultStyle;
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

        /// <summary>How the camera zooms, moves and shakes; the defaults when the scene gives it no style.</summary>
        public CameraStyle Style
        {
            get
            {
                if (style != null) return style;
                if (defaultStyle == null)
                {
                    defaultStyle = ScriptableObject.CreateInstance<CameraStyle>();
                    defaultStyle.hideFlags = HideFlags.DontSave;
                }

                return defaultStyle;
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
        /// one of <paramref name="startingWorlds"/> furthest from the middle of the map, or on the whole map
        /// when it is within the style's whole-map opening limit, ready to be zoomed and moved inside the part
        /// of the window <paramref name="coveredEdges"/> leaves free.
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
            double reach = Style.ShakeReach * view.Height;
            double distance = view.DistanceTo(new MapPoint(at.x, at.y));
            float share = reach > 0 ? Mathf.Clamp01(1f - (float)(distance / reach)) : distance > 0 ? 0f : 1f;
            shake = Mathf.Min(Style.MaxShake, Mathf.Max(shake, amplitude * share));
        }

        /// <summary>
        /// A steady shift of the camera off its view, in map units, that a scene sets and the view ignores, so the
        /// backdrop, drawn where it lies in the world, slides by it: Dodge Practice's parallax. The backdrop's quad
        /// follows it, so it still covers what the camera shows. Zero, and so nothing, everywhere else.
        /// </summary>
        public Vector2 Drift { get; set; }

        /// <summary>
        /// How much more than its view the camera shows, around the view's middle, that a scene sets and the view
        /// ignores: Dodge Practice widens its backdrop with its own view's kicks. The backdrop's quad grows with it,
        /// so it still covers what the camera shows. 1, and so nothing, everywhere else.
        /// </summary>
        public float Zoom { get; set; } = 1f;

        /// <summary>Puts the camera where the lens says, with the current shake, drift and zoom. Called after the lens moved.</summary>
        public void Apply()
        {
            Camera camera = Camera;
            Rect view = View;
            camera.orthographic = true;
            camera.orthographicSize = view.height * 0.5f * Zoom;

            Vector2 center = view.center + shakeOffset + Drift;
            transform.position = new Vector3(center.x, center.y, -10f);
        }

        // A scene may already have opened its battlefield in an Awake that ran first: the lens is kept.
        void OnEnable()
        {
            if (style == null)
                Debug.LogError("Squadra: the camera has no camera style and uses the defaults. Run the scene's builder.", this);
            LateUpdate();
        }

        void OnDestroy()
        {
            if (defaultStyle == null) return;
            if (Application.isPlaying) Destroy(defaultStyle);
            else DestroyImmediate(defaultStyle);
        }

        // The style is read again every frame, so that a change to it in the Inspector is used at once,
        // also while playing.
        void LateUpdate()
        {
            Tune();
            shakeOffset = Vector2.zero;
            if (Application.isPlaying && shake > 0.0005f)
            {
                float t = Time.time * 38f;
                shakeOffset = new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * (2f * shake);
                shake = Mathf.MoveTowards(shake, 0f, Style.ShakeDecay * shake * Time.deltaTime + 0.02f * Time.deltaTime);
            }

            Apply();
        }

        void Tune()
        {
            CameraStyle current = Style;
            tuning.StartingWidth = current.StartingArea.x;
            tuning.StartingHeight = current.StartingArea.y;
            tuning.WholeMapOpeningLimit = current.WholeMapOpeningLimit;
            tuning.ClosestHeight = current.ClosestHeight;
            tuning.Border = current.Border;
            tuning.ZoomStep = current.ZoomStep;
            tuning.ZoomEaseSeconds = current.ZoomEaseSeconds;
            tuning.MoveSpeed = current.MoveSpeed;
            tuning.MoveEaseSeconds = current.MoveEaseSeconds;
            tuning.WholeMapEaseSeconds = current.WholeMapEaseSeconds;
        }

        static MapArea ToArea(Rect area)
        {
            return new MapArea(area.x, area.y, area.width, area.height);
        }
    }
}
