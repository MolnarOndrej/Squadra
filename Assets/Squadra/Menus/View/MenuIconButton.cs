using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>A button whose icon or text highlights on hover or keyboard focus.</summary>
    [UxmlElement]
    public sealed partial class MenuIconButton : Button
    {
        const string PressedClass = "menu-icon-button--pressed";
        const string PointerFocusClass = "menu-icon-button--pointer-focus";

        PanelIcon icon;

        [UxmlAttribute]
        public PanelIconShape Icon
        {
            get => icon?.Shape ?? PanelIconShape.None;
            set
            {
                if (value == Icon) return;

                if (value == PanelIconShape.None)
                {
                    icon.RemoveFromHierarchy();
                    icon = null;
                }
                else if (icon == null)
                {
                    icon = new PanelIcon(value);
                    Add(icon);
                }
                else
                {
                    icon.Shape = value;
                }
            }
        }

        public MenuIconButton()
        {
            AddToClassList("menu-icon-button");
            RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            RegisterCallback<PointerLeaveEvent>(_ => RemoveFromClassList(PressedClass));
            RegisterCallback<FocusOutEvent>(_ => RemoveFromClassList(PointerFocusClass));
        }

        void OnPointerDown(PointerDownEvent e)
        {
            if (e.button != 0) return;

            // A pointer press clears the highlight until the next hover. Keyboard focus can still light it.
            AddToClassList(PressedClass);
            AddToClassList(PointerFocusClass);
        }
    }
}
