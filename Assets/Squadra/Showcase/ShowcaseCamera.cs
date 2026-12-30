using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Squadra
{
    /// <summary>
    /// The Showcase's camera: it orbits one point, the middle of the scene, where the model lies. Dragging
    /// with the left mouse button over the view turns it around the battlefield's vertical axis and over and
    /// under the model, stopping just short of straight up and straight down so the view never flips; the
    /// wheel zooms between the limits it is given. It uses perspective, except at the top preset, which looks
    /// straight down without perspective, front to the right, as the game's camera does; the first drag away
    /// from it goes back to perspective at the same apparent size.
    ///
    /// Its zoom is the height of the view at the middle, so a preset and a switch between perspective and
    /// orthographic keep the model's size on screen. The middle is framed in the part of the screen beside
    /// the side panel, whether the panel is in or slid away, so sliding it never moves the camera. Unlike
    /// <see cref="CameraRig"/>, which fits a flat map from straight above with limits and shake, this turns
    /// around a point in 3D and has neither; they only look alike, so they are kept apart.
    ///
    /// It is drawn over the camera that draws the backdrop, and its edges are smoothed there: URP smooths a
    /// stack's picture with the base camera's anti-aliasing, and refuses temporal anti-aliasing for a stack.
    ///
    /// The scene runs it once a frame in Play Mode and says whether the pointer is over its UI, whose
    /// presses and wheel are the UI's. It runs on real time.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class ShowcaseCamera : MonoBehaviour
    {
        // The battlefield's up: toward the game's camera, which looks along +Z.
        static readonly Vector3 Up = Vector3.back;

        // How far short of straight up and straight down a drag stops, in degrees.
        const float MostPitch = 89f;

        [Tooltip("The camera that draws the backdrop, which this one is drawn over; its anti-aliasing smooths both.")]
        [SerializeField] Camera drawnOver;

        [Tooltip("The vertical field of view in perspective, in degrees.")]
        [Range(10f, 90f)]
        [SerializeField] float fieldOfView = 30f;

        [Tooltip("How far a drag across the whole height of the screen turns the camera, in degrees.")]
        [Min(1f)]
        [SerializeField] float degreesPerScreenHeight = 270f;

        [Tooltip("How much one notch of the wheel zooms in or out.")]
        [Min(1.01f)]
        [SerializeField] float zoomStep = 1.15f;

        Camera cam;
        float yaw;
        float pitch;
        float viewHeight = 2f;
        float closest = 0.3f;
        float farthest = 20f;
        float reach = 1f;
        float frameShift;
        bool orthographic;
        bool orbiting;
        Vector2 lastPointer;

        public Camera Camera
        {
            get
            {
                if (cam == null) cam = GetComponent<Camera>();
                return cam;
            }
        }

        /// <summary>The height of the view at the middle, in world units: the zoom.</summary>
        public float ViewHeight => viewHeight;

        /// <summary>
        /// How the view's edges are smoothed: none, FXAA or SMAA, set on the backdrop's camera for the whole
        /// picture. Not saved: the scene's own setting comes back when Play Mode ends.
        /// </summary>
        public AntialiasingMode Antialiasing
        {
            get => drawnOver != null ? drawnOver.GetUniversalAdditionalCameraData().antialiasing : AntialiasingMode.None;
            set
            {
                if (drawnOver != null) drawnOver.GetUniversalAdditionalCameraData().antialiasing = value;
            }
        }

        /// <summary>
        /// Sets what the camera frames: how far it may zoom in and out (heights of the view at the middle),
        /// how far from the middle there is anything to see, so that nothing in reach is clipped, and the share
        /// of the screen's width the side panel covers on the right.
        /// </summary>
        public void Frame(float closestHeight, float farthestHeight, float sceneReach, float panelShare)
        {
            closest = Mathf.Max(0.0001f, closestHeight);
            farthest = Mathf.Max(closest, farthestHeight);
            reach = Mathf.Max(0.0001f, sceneReach);
            frameShift = Mathf.Clamp01(panelShare);
            viewHeight = Mathf.Clamp(viewHeight, closest, farthest);
            Apply();
        }

        /// <summary>Zooms, from the same side, until the view is <paramref name="height"/> high at the middle.</summary>
        public void Zoom(float height)
        {
            viewHeight = Mathf.Clamp(height, closest, farthest);
            Apply();
        }

        /// <summary>
        /// Frames the middle beside a side panel covering <paramref name="panelShare"/> of the screen's width
        /// on the right, or in the middle of the screen at none, as a picture without the panel wants it.
        /// </summary>
        public void SetPanelShare(float panelShare)
        {
            frameShift = Mathf.Clamp01(panelShare);
            Apply();
        }

        /// <summary>Shows the middle from <paramref name="view"/>, with the view <paramref name="height"/> high there.</summary>
        public void Show(ShowcaseView view, float height)
        {
            orthographic = false;
            switch (view)
            {
                case ShowcaseView.Top:
                    yaw = -90f;
                    pitch = 90f;
                    orthographic = true;
                    break;
                case ShowcaseView.Side:
                    yaw = -90f;
                    pitch = 0f;
                    break;
                case ShowcaseView.Front:
                    yaw = 0f;
                    pitch = 0f;
                    break;
                case ShowcaseView.Rear:
                    yaw = 180f;
                    pitch = 0f;
                    break;
                case ShowcaseView.ThreeQuarter:
                    yaw = -135f;
                    pitch = 30f;
                    break;
            }

            orbiting = false;
            viewHeight = Mathf.Clamp(height, closest, farthest);
            Apply();
        }

        /// <summary>
        /// Reads this frame's drag and wheel and moves the camera. A press that starts over the UI, and the
        /// wheel over it, are the UI's.
        /// </summary>
        public void Tick(bool pointerOverUi)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pointer = mouse.position.ReadValue();
                if (mouse.leftButton.wasPressedThisFrame) orbiting = !pointerOverUi;
                else if (!mouse.leftButton.isPressed) orbiting = false;
                else if (orbiting) Turn(pointer - lastPointer);
                lastPointer = pointer;

                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f && !pointerOverUi)
                    viewHeight = Mathf.Clamp(viewHeight * Mathf.Pow(zoomStep, -scroll), closest, farthest);
            }

            Apply();
        }

        // A drag to the right turns the camera to the left around the model, as if the model were turned by
        // hand; a drag up lowers the camera. Leaving the top preset goes back to perspective.
        void Turn(Vector2 delta)
        {
            if (delta == Vector2.zero) return;

            float degrees = degreesPerScreenHeight / Mathf.Max(1f, Screen.height);
            orthographic = false;
            yaw -= delta.x * degrees;
            pitch = Mathf.Clamp(pitch - delta.y * degrees, -MostPitch, MostPitch);
        }

        void OnEnable()
        {
            Apply();
        }

        /// <summary>Puts the camera where its angles and zoom say, with its projection framed beside the panel.</summary>
        public void Apply()
        {
            Camera camera = Camera;
            float yawRadians = yaw * Mathf.Deg2Rad;
            float pitchRadians = pitch * Mathf.Deg2Rad;
            var level = new Vector3(Mathf.Cos(yawRadians), Mathf.Sin(yawRadians), 0f);

            // From the middle out to the camera, and the camera's up: straight down at the top, the
            // battlefield's up when level.
            Vector3 outward = Mathf.Cos(pitchRadians) * level + Mathf.Sin(pitchRadians) * Up;
            Vector3 up = -Mathf.Sin(pitchRadians) * level + Mathf.Cos(pitchRadians) * Up;

            float tan = Mathf.Tan(0.5f * fieldOfView * Mathf.Deg2Rad);
            float distance = 0.5f * viewHeight / tan;

            // Without perspective the camera stands back far enough for nothing in reach to be clipped.
            float standing = orthographic ? Mathf.Max(distance, 2f * reach) : distance;
            transform.SetPositionAndRotation(outward * standing, Quaternion.LookRotation(-outward, up));

            float near = orthographic ? standing - 2f * reach : Mathf.Max(0.001f, 0.01f * distance);
            float far = standing + 2f * reach;
            near = Mathf.Max(0.001f, near);

            camera.orthographic = orthographic;
            camera.orthographicSize = 0.5f * viewHeight;
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = near;
            camera.farClipPlane = far;

            float aspect = camera.aspect;
            Matrix4x4 projection = orthographic
                ? Matrix4x4.Ortho(-0.5f * viewHeight * aspect, 0.5f * viewHeight * aspect, -0.5f * viewHeight, 0.5f * viewHeight, near, far)
                : Matrix4x4.Perspective(fieldOfView, aspect, near, far);

            // The middle sits in the middle of the part of the screen left of the panel.
            Matrix4x4 shift = Matrix4x4.identity;
            shift.m03 = -frameShift;
            camera.projectionMatrix = shift * projection;
        }
    }
}
