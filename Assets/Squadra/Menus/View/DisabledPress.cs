using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// Shows a press on a disabled control, as the menu design does: while the pointer is held down on it, the
    /// control carries <see cref="PressedClass"/>, which its style sheet draws like a press, and nothing else
    /// happens. UI Toolkit gives a disabled control no <c>:active</c> state, so the press is noticed on the
    /// enabled element this is added to, which still sees it pass on its way to the control.
    ///
    /// Only a control disabled by itself shows it, such as Multi Player or a locked mission; the controls of a
    /// disabled container, such as a screen behind an open dialog, do not. A style sheet matches the class
    /// together with <c>:disabled</c>, so a control enabled while it is held goes back to its own look.
    /// </summary>
    public sealed class DisabledPress : Manipulator
    {
        /// <summary>The style class of the disabled control being pressed.</summary>
        public const string PressedClass = "disabled-press";

        VisualElement pressed;

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCancelEvent>(OnPointerCancel, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCancelEvent>(OnPointerCancel, TrickleDown.TrickleDown);
            Release();
        }

        void OnPointerDown(PointerDownEvent down)
        {
            // A release lost outside the window would leave the last control pressed; the next press clears it.
            Release();
            if (down.button != 0) return;

            pressed = DisabledControl(down.target as VisualElement);
            pressed?.AddToClassList(PressedClass);
        }

        void OnPointerUp(PointerUpEvent up) => Release();

        void OnPointerCancel(PointerCancelEvent cancel) => Release();

        void Release()
        {
            pressed?.RemoveFromClassList(PressedClass);
            pressed = null;
        }

        // From the element pressed outward, the first one disabled by itself: the pressed control, if it is one
        // that could take the focus and what holds it is enabled.
        static VisualElement DisabledControl(VisualElement element)
        {
            while (element != null && element.enabledSelf) element = element.parent;
            if (element == null || !element.focusable) return null;

            return element.parent == null || element.parent.enabledInHierarchy ? element : null;
        }
    }
}
