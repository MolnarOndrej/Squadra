using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The frame of a side panel on the right of the screen, as the Sandbox and the Showcase show theirs:
    /// the panel, its arrow on the left edge that slides it away to the right and back, and the
    /// scroll view its sections go in, laid out by <c>Menus/UI/SidePanel.uxml</c> and styled by
    /// <c>Menus/UI/SidePanel.uss</c>. What goes in it is the scene's own.
    ///
    /// The pointer over the panel and the keys while one of its controls has the keyboard are the panel's,
    /// never the scene's: the scene asks <see cref="IsPointerOver"/> and <see cref="HasFocus"/> before it
    /// reads input, and an open dropdown list counts as the panel. The arrow keys and WASD never give the
    /// keyboard to the panel, as UI Toolkit would; Tab does. Sliding the panel away takes the keyboard back,
    /// a value being typed applied first.
    /// </summary>
    public sealed class SidePanel
    {
        /// <summary>
        /// The part of the screen's width the panel covers on the right. A scene frames what it shows beside
        /// it, and its camera stays put while the panel slides away and back.
        /// </summary>
        public const double ScreenShare = 0.23;

        const string CollapsedClass = "side-panel--collapsed";

        // The popup list of a dropdown is laid over the whole screen, outside the panel; it is the panel's too.
        const string DropdownClass = "unity-base-dropdown";
        const string StyleSheetName = "SidePanel";

        readonly VisualElement panelElement;
        readonly VisualElement alsoTheirs;
        readonly Button toggleButton;
        readonly PanelIcon toggleIcon;
        VisualElement sharedTree;
        StyleSheet sharedSheet;
        VisualElement navigationTree;
        bool expanded = true;
        bool held;

        /// <summary>
        /// Takes on the side panel in <paramref name="root"/>, a layout that instances <c>SidePanel.uxml</c>
        /// and includes <c>SidePanel.uss</c>. The pointer and keyboard over <paramref name="alsoTheirs"/>,
        /// such as controls beside the panel, count as the panel's too.
        /// </summary>
        public SidePanel(VisualElement root, VisualElement alsoTheirs = null)
        {
            this.alsoTheirs = alsoTheirs;
            panelElement = root.Q("sidePanel");
            toggleButton = root.Q<Button>("panelToggleButton");
            toggleIcon = new PanelIcon(PanelIconShape.Collapse);
            toggleButton.Add(toggleIcon);
            MenuIconButton.ClearHighlightOnPress(toggleButton);
            toggleButton.clicked += () => SetExpanded(!expanded);

            ShareStyleWithDropdowns(root);
            navigationTree = root.panel?.visualTree;
            navigationTree?.RegisterCallback<NavigationMoveEvent>(KeepArrowsForCamera, TrickleDown.TrickleDown);
        }

        /// <summary>True while the panel is slid out.</summary>
        public bool Expanded => expanded;

        /// <summary>
        /// Lets go of the panel's root: every menu shares it, and a sheet left hung there would give the main
        /// menu's dropdown lists the side panel's sizes. Called when the scene's panel goes.
        /// </summary>
        public void Release()
        {
            if (sharedTree != null) sharedTree.styleSheets.Remove(sharedSheet);
            sharedTree = null;
            navigationTree?.UnregisterCallback<NavigationMoveEvent>(KeepArrowsForCamera, TrickleDown.TrickleDown);
            navigationTree = null;
        }

        // The list a dropdown opens is laid over the whole panel, outside this document, so it only takes
        // the side panel's look from the panel's style sheet hung on the panel's root as well. Its rules
        // name the side panel's own classes and the dropdown list's, so nothing else on the panel changes.
        void ShareStyleWithDropdowns(VisualElement root)
        {
            VisualElement tree = root.panel?.visualTree;
            if (tree == null) return;

            for (int i = 0; i < root.styleSheets.count; i++)
            {
                if (root.styleSheets[i].name != StyleSheetName) continue;
                sharedSheet = root.styleSheets[i];
                sharedTree = tree;
                tree.styleSheets.Add(sharedSheet);
                return;
            }
        }

        // ------------------------------------------------------------------ input

        /// <summary>True while the pointer is over the panel: its clicks are the panel's.</summary>
        public bool IsPointerOver()
        {
            if (panelElement == null || panelElement.panel == null) return false;
            Pointer pointer = Pointer.current;
            if (pointer == null) return false;

            Vector2 screen = pointer.position.ReadValue();
            Vector2 local = RuntimePanelUtils.ScreenToPanel(panelElement.panel,
                new Vector2(screen.x, Screen.height - screen.y));
            return IsOurs(panelElement.panel.Pick(local));
        }

        /// <summary>True while one of the panel's controls has the keyboard.</summary>
        public bool HasFocus => IsOurs(panelElement?.panel?.focusController?.focusedElement as VisualElement);

        bool IsOurs(VisualElement element)
        {
            if (element == null) return false;
            if (element == panelElement || panelElement.Contains(element)) return true;
            if (alsoTheirs != null && (element == alsoTheirs || alsoTheirs.Contains(element))) return true;

            for (VisualElement at = element; at != null; at = at.parent)
            {
                if (at.ClassListContains(DropdownClass)) return true;
            }

            return false;
        }

        // The arrow keys and WASD move the camera. While nothing on the panel has the keyboard, they do not
        // give it to the first of the panel's controls, as UI Toolkit would; Tab still does. Held under a
        // menu, the menu's own navigation is left alone.
        void KeepArrowsForCamera(NavigationMoveEvent move)
        {
            if (held) return;
            if (move.direction == NavigationMoveEvent.Direction.Next
                || move.direction == NavigationMoveEvent.Direction.Previous) return;

            FocusController focus = navigationTree.focusController;
            if (focus == null || focus.focusedElement != null) return;

            move.StopPropagation();
            focus.IgnoreEvent(move);
        }

        /// <summary>Slides the panel out, or away to the right so that only its arrow shows.</summary>
        public void SetExpanded(bool value)
        {
            if (expanded == value) return;
            expanded = value;
            if (!value) Blur();
            panelElement.EnableInClassList(CollapsedClass, !value);
            toggleIcon.Shape = value ? PanelIconShape.Collapse : PanelIconShape.Expand;
            toggleButton.tooltip = value ? "Collapse Side Panel" : "Expand Side Panel";
        }

        /// <summary>
        /// Holds the panel under a menu that shares its UI panel, such as the pause menu, or lets it go. Held,
        /// the panel lets go of the keyboard (a value being typed is applied first), leaves the keyboard's
        /// arrows to the menu, and takes its sheet off the panel's root so that the menu's dropdown lists keep
        /// their own sizes; no list of the side panel is open then.
        /// </summary>
        public void SetHeld(bool value)
        {
            held = value;
            if (value) Blur();
            if (sharedTree == null) return;

            if (value) sharedTree.styleSheets.Remove(sharedSheet);
            else if (!sharedTree.styleSheets.Contains(sharedSheet)) sharedTree.styleSheets.Add(sharedSheet);
        }

        /// <summary>Takes the keyboard away from the panel. A value being typed is applied first.</summary>
        public void Blur()
        {
            panelElement?.panel?.focusController?.focusedElement?.Blur();
        }
    }
}
