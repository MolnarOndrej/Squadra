using Squadra.Viewpoint;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Squadra
{
    /// <summary>
    /// Reads the mouse and the keyboard for the camera of a mission or of the Sandbox in Play Mode: the
    /// wheel zooms toward the cursor and the + and - keys toward the centre of the screen, Home shows the
    /// whole map, the arrow keys and WASD move the view, as does the cursor at the edge of the window, and
    /// dragging with the left mouse button pans the map. A scene without this component, such as the main
    /// menu, has a camera that nothing moves.
    ///
    /// The left button is shared with the scene's orders, and this decides which a press is: one that moves
    /// further than the drag threshold pans the map and gives no order; one that does not is a
    /// <see cref="Clicked"/> on release.
    ///
    /// The scene runs it once a frame, before anything reads the view, and says whether the camera takes
    /// input now (not under the pause menu, not after the mission ended), whether the pointer is over its
    /// UI (whose presses, wheel and edges are its own) and whether one of its controls has the keyboard.
    /// All of it runs on real time, so the camera moves as fast at every game speed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraControls : MonoBehaviour
    {
        [SerializeField] CameraRig rig;
        [Tooltip("How close to the edge of the window the cursor moves the view, as a share of the window's "
            + "height, so that it is as wide at every resolution.")]
        [Range(0.002f, 0.1f)]
        [SerializeField] float edgeStripShare = 0.02f;
        [Tooltip("How far the cursor must move with the left button held, as a share of the window's height, "
            + "before the press pans the map instead of being a click.")]
        [Range(0.001f, 0.05f)]
        [SerializeField] float dragThresholdShare = 0.01f;
        [Tooltip("Seconds between zoom steps while + or - is held.")]
        [Min(0.02f)]
        [SerializeField] float zoomRepeatSeconds = 0.1f;

        int heldZoom;
        float zoomRepeatIn;

        // The mouse reports the bottom-left corner until it first moves, which would scroll the view there on
        // its own: the edges count only once the mouse has moved since the window last had the focus.
        bool pointerMoved;

        // A left press on the battlefield, until it is released, and whether it has turned into a drag.
        bool pressing;
        bool dragging;
        Vector2 pressedAt;

        /// <summary>
        /// True on the frame the left button was released from a press on the battlefield that did not pan
        /// the map: a click for the scene's orders.
        /// </summary>
        public bool Clicked { get; private set; }

        /// <summary>
        /// Reads this frame's camera input and moves the camera on by this frame's real time. Without input
        /// the camera takes nothing new, movement stops and a zoom under way settles.
        /// </summary>
        public void Tick(bool takesInput, bool pointerOverUi, bool keysTaken)
        {
            Clicked = false;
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
                pressing = false;
                dragging = false;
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

                if (!pointerOverUi)
                {
                    // Toward the cursor; toward the centre while the cursor's place is not known yet.
                    float scroll = mouse.scroll.ReadValue().y;
                    if (scroll != 0f && inside) lens.ZoomAt(scroll, ToScreen(position));
                    else if (scroll != 0f) lens.Zoom(scroll);
                }

                if (inside && !pointerOverUi)
                {
                    float strip = edgeStripShare * Screen.height;
                    if (position.x < strip) x -= 1f;
                    else if (position.x >= Screen.width - strip) x += 1f;
                    if (position.y < strip) y -= 1f;
                    else if (position.y >= Screen.height - strip) y += 1f;
                }

                ReadLeftButton(mouse.leftButton, position, pointerOverUi, lens);
            }

            lens.Steer(new MapPoint(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f)));
        }

        // A press on the battlefield pans the map once it moves past the threshold, and is a click if it
        // never does. A press on the scene's UI is the UI's.
        void ReadLeftButton(ButtonControl button, Vector2 position, bool pointerOverUi, CameraView lens)
        {
            if (button.wasPressedThisFrame)
            {
                pressing = !pointerOverUi;
                dragging = false;
                pressedAt = position;
            }
            else if (pressing && button.isPressed)
            {
                if (!dragging && (position - pressedAt).magnitude >= dragThresholdShare * Screen.height)
                {
                    dragging = true;
                    lens.BeginDrag(ToScreen(pressedAt)); // the map catches up with the cursor from where it was pressed
                }

                if (dragging) lens.DragTo(ToScreen(position));
            }

            if (!button.isPressed)
            {
                if (button.wasReleasedThisFrame && pressing && !dragging) Clicked = true;
                pressing = false;
                dragging = false;
                lens.EndDrag();
            }
        }

        static MapPoint ToScreen(Vector2 position)
        {
            return new MapPoint(position.x / Mathf.Max(1, Screen.width), position.y / Mathf.Max(1, Screen.height));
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
