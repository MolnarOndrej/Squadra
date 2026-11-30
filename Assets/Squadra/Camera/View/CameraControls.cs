using Squadra.Viewpoint;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Squadra
{
    /// <summary>
    /// Reads the mouse and the keyboard for the camera of a mission or of the Sandbox in Play Mode: the
    /// wheel and the + and - keys zoom, Home shows the whole map, the arrow keys and WASD move the view, as
    /// does the cursor at the edge of the window, and the middle mouse button drags the map. A scene
    /// without this component, such as the main menu, has a camera that nothing moves.
    ///
    /// The scene runs it once a frame, before anything reads the view, and says whether the camera takes
    /// input now (not under the pause menu, not after the mission ended), whether the pointer is over its
    /// UI (whose wheel and edges are its own) and whether one of its controls has the keyboard. All of it
    /// runs on real time, so the camera moves as fast at every game speed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraControls : MonoBehaviour
    {
        [SerializeField] CameraRig rig;
        [Tooltip("How close to the edge of the window, in pixels, the cursor moves the view.")]
        [Min(1f)]
        [SerializeField] float edgeStrip = 10f;
        [Tooltip("Seconds between zoom steps while + or - is held.")]
        [Min(0.02f)]
        [SerializeField] float zoomRepeatSeconds = 0.1f;

        int heldZoom;
        float zoomRepeatIn;

        // The mouse reports the bottom-left corner until it first moves, which would scroll the view there on
        // its own: the edges count only once the mouse has moved since the window last had the focus.
        bool pointerMoved;

        /// <summary>
        /// Reads this frame's camera input and moves the camera on by this frame's real time. Without input
        /// the camera takes nothing new, and a zoom or a move under way settles.
        /// </summary>
        public void Tick(bool takesInput, bool pointerOverUi, bool keysTaken)
        {
            if (rig == null) return;

            CameraView lens = rig.Lens;
            lens.SetHeld(!takesInput);
            if (takesInput)
            {
                Read(lens, pointerOverUi, keysTaken);
            }
            else
            {
                heldZoom = 0;
                lens.Steer(default);
            }

            lens.Advance(Time.unscaledDeltaTime);
            rig.Apply();
        }

        void Read(CameraView lens, bool pointerOverUi, bool keysTaken)
        {
            float x = 0f, y = 0f;

            Keyboard keys = Keyboard.current;
            if (keys != null && !keysTaken)
            {
                if (keys.homeKey.wasPressedThisFrame) lens.ShowWholeMap();
                ReadZoomKeys(keys, lens);
                if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) x -= 1f;
                if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) x += 1f;
                if (keys.downArrowKey.isPressed || keys.sKey.isPressed) y -= 1f;
                if (keys.upArrowKey.isPressed || keys.wKey.isPressed) y += 1f;
            }
            else
            {
                heldZoom = 0;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (!Application.isFocused) pointerMoved = false;
                else if (mouse.delta.ReadValue() != Vector2.zero) pointerMoved = true;

                Vector2 position = mouse.position.ReadValue();
                bool inside = pointerMoved && position.x >= 0f && position.y >= 0f
                    && position.x < Screen.width && position.y < Screen.height;
                var screen = new MapPoint(position.x / Mathf.Max(1, Screen.width), position.y / Mathf.Max(1, Screen.height));

                if (!pointerOverUi)
                {
                    float scroll = mouse.scroll.ReadValue().y;
                    if (scroll != 0f) lens.Zoom(scroll);
                }

                if (inside && !pointerOverUi)
                {
                    if (position.x < edgeStrip) x -= 1f;
                    else if (position.x >= Screen.width - edgeStrip) x += 1f;
                    if (position.y < edgeStrip) y -= 1f;
                    else if (position.y >= Screen.height - edgeStrip) y += 1f;
                }

                // The middle button only ever moves the map: the clicks that select and send are the others.
                if (mouse.middleButton.wasPressedThisFrame)
                {
                    if (inside && !pointerOverUi) lens.BeginDrag(screen);
                }
                else if (mouse.middleButton.isPressed)
                {
                    lens.DragTo(screen);
                }
                else
                {
                    lens.EndDrag();
                }
            }

            lens.Steer(new MapPoint(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f)));
        }

        // One step per press, then steady steps while the key is held.
        void ReadZoomKeys(Keyboard keys, CameraView lens)
        {
            bool zoomIn = keys.equalsKey.isPressed || keys.numpadPlusKey.isPressed;
            bool zoomOut = keys.minusKey.isPressed || keys.numpadMinusKey.isPressed;
            int wanted = (zoomIn ? 1 : 0) - (zoomOut ? 1 : 0);

            if (wanted != heldZoom)
            {
                heldZoom = wanted;
                zoomRepeatIn = zoomRepeatSeconds;
                if (wanted != 0) lens.Zoom(wanted);
                return;
            }

            if (wanted == 0) return;

            zoomRepeatIn -= Time.unscaledDeltaTime;
            while (zoomRepeatIn <= 0f)
            {
                lens.Zoom(wanted);
                zoomRepeatIn += zoomRepeatSeconds;
            }
        }
    }
}
