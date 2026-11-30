using Squadra.Viewpoint;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// Keeps the whole map on one screen at any aspect ratio, clear of the edges the scene's UI covers, and
    /// adds a short shake on impacts. The shake runs on game time, so it holds still while the mission is
    /// paused. A mission sets the area to show once its worlds are built.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        [Tooltip("World-space rectangle that must always be fully visible.")]
        [SerializeField] Rect content = new Rect(-8.9f, -5f, 17.8f, 10f);
        [Tooltip("The area the battlefield was designed to show, a 16:9 view. A smaller map is shown at this "
            + "scale rather than blown up.")]
        [SerializeField] Vector2 startingArea = new Vector2(17.8f, 10f);
        [SerializeField] float shakeDecay = 5f;
        [SerializeField] float maxShake = 0.3f;

        Camera cam;
        CoveredEdges covered = CoveredEdges.None;
        float shake;

        public Camera Camera
        {
            get
            {
                if (cam == null) cam = GetComponent<Camera>();
                return cam;
            }
        }

        /// <summary>The world-space rectangle the camera shows, ignoring shake.</summary>
        public Rect View
        {
            get
            {
                MapArea view = ViewFit.Fit(new MapArea(content.x, content.y, content.width, content.height), covered,
                    Camera.aspect, startingArea.x, startingArea.y);
                return new Rect((float)view.XMin, (float)view.YMin, (float)view.Width, (float)view.Height);
            }
        }

        /// <summary>
        /// Shows <paramref name="area"/> from now on, fitted to the part of the window that
        /// <paramref name="coveredEdges"/> leaves free, at whatever aspect ratio the window has or is resized
        /// to. Nothing in the scene moves.
        /// </summary>
        public void Frame(Rect area, CoveredEdges coveredEdges)
        {
            content = area;
            covered = coveredEdges;
            LateUpdate();
        }

        public void Shake(float amplitude)
        {
            shake = Mathf.Min(maxShake, Mathf.Max(shake, amplitude));
        }

        void OnEnable()
        {
            LateUpdate();
        }

        void LateUpdate()
        {
            Camera camera = Camera;
            Rect view = View;
            camera.orthographic = true;
            camera.orthographicSize = view.height * 0.5f;

            Vector2 center = view.center;
            Vector2 offset = Vector2.zero;
            if (Application.isPlaying && shake > 0.0005f)
            {
                float t = Time.time * 38f;
                offset = new Vector2(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f) * (2f * shake);
                shake = Mathf.MoveTowards(shake, 0f, shakeDecay * shake * Time.deltaTime + 0.02f * Time.deltaTime);
            }

            transform.position = new Vector3(center.x + offset.x, center.y + offset.y, -10f);
        }
    }
}
