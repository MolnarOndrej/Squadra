using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// Shows a control's tooltip beside the pointer once it has rested on the control for a moment, and
    /// hides it when the pointer leaves or presses. UI Toolkit draws tooltips only in the editor's own
    /// windows, so the game draws its own. It reads the control's tooltip when
    /// it shows, so a tooltip that changes with the state is shown as it is then.
    /// </summary>
    public sealed class MenuTooltip
    {
        const long DelayMilliseconds = 450;
        const float Gap = 18f;

        readonly VisualElement root;
        readonly VisualElement inputRoot;
        readonly Label label;
        VisualElement owner;
        Vector2 pointer;
        IVisualElementScheduledItem pending;

        /// <summary>
        /// Draws the popup in <paramref name="root"/> and listens on <paramref name="inputRoot"/>,
        /// which can be a shared ancestor when several documents use one runtime panel.
        /// </summary>
        public MenuTooltip(VisualElement root, VisualElement inputRoot = null)
        {
            this.root = root;
            this.inputRoot = inputRoot ?? root;
            label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList("menu-tooltip");
            label.style.display = DisplayStyle.None;
            root.Add(label);

            this.inputRoot.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            this.inputRoot.RegisterCallback<PointerLeaveEvent>(OnLeave, TrickleDown.TrickleDown);
            this.inputRoot.RegisterCallback<PointerDownEvent>(OnPress, TrickleDown.TrickleDown);
        }

        /// <summary>Removes the popup and stops listening on the panel.</summary>
        public void Release()
        {
            Dismiss();
            inputRoot.UnregisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            inputRoot.UnregisterCallback<PointerLeaveEvent>(OnLeave, TrickleDown.TrickleDown);
            inputRoot.UnregisterCallback<PointerDownEvent>(OnPress, TrickleDown.TrickleDown);
            label.RemoveFromHierarchy();
        }

        /// <summary>Hides the tooltip and cancels any pending hover when its controls become unavailable.</summary>
        public void Dismiss()
        {
            Hide();
            owner = null;
        }

        void OnMove(PointerMoveEvent e)
        {
            pointer = root.WorldToLocal(e.position);
            VisualElement over = WithTooltip(e.target as VisualElement);
            if (over == owner) return;

            Hide();
            owner = over;
            if (owner != null) pending = root.schedule.Execute(Show).StartingIn(DelayMilliseconds);
        }

        // A leave targets the control itself only after the pointer has left its children too.
        void OnLeave(PointerLeaveEvent e)
        {
            if (e.target == owner) Dismiss();
        }

        void OnPress(PointerDownEvent e)
        {
            Hide();
        }

        // The control itself or the nearest one around it that has a tooltip.
        static VisualElement WithTooltip(VisualElement element)
        {
            for (VisualElement at = element; at != null; at = at.parent)
            {
                if (!string.IsNullOrEmpty(at.tooltip)) return at;
            }

            return null;
        }

        void Show()
        {
            pending = null;
            if (owner == null || owner.panel == null || string.IsNullOrEmpty(owner.tooltip)) return;

            // Under the pointer, and to its left on the right half of the screen, where the controls are.
            bool leftOfPointer = pointer.x > root.layout.width * 0.5f;
            label.text = owner.tooltip;
            label.style.left = pointer.x + (leftOfPointer ? -Gap * 0.5f : Gap * 0.5f);
            label.style.top = pointer.y + Gap;
            label.style.translate = new Translate(Length.Percent(leftOfPointer ? -100f : 0f), 0f);
            label.style.display = DisplayStyle.Flex;
            label.BringToFront();
        }

        void Hide()
        {
            pending?.Pause();
            pending = null;
            label.style.display = DisplayStyle.None;
        }
    }
}
