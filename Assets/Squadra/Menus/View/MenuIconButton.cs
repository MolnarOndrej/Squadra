using UnityEngine.UIElements;

namespace Squadra
{
    public static class MenuIconButton
    {
        const string PressedClass = "menu-icon-button--pressed";
        const string PointerFocusClass = "menu-icon-button--pointer-focus";

        public static void ClearHighlightOnPress(Button button)
        {
            button.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;

                // A pointer press clears the highlight until the next hover. Keyboard focus can still light it.
                button.AddToClassList(PressedClass);
                button.AddToClassList(PointerFocusClass);
            }, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerLeaveEvent>(_ => button.RemoveFromClassList(PressedClass));
            button.RegisterCallback<FocusOutEvent>(_ => button.RemoveFromClassList(PointerFocusClass));
        }
    }
}
