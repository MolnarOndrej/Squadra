using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// A row of the main menu or the pause menu: the action's icon in a tile, its name, a tag such as "Soon"
    /// when it has one, and the arrow that shows at its right while it has the focus. Its color comes from an
    /// <c>action--</c> class on it (Menu.uss and MenuLook.uss).
    /// </summary>
    [UxmlElement]
    public sealed partial class MenuButton : Button
    {
        readonly MenuIcon icon;
        readonly Label label;
        Label tag;

        public MenuButton()
        {
            AddToClassList("menu-button");

            var tile = new VisualElement { pickingMode = PickingMode.Ignore };
            tile.AddToClassList("menu-button__tile");
            icon = new MenuIcon();
            icon.AddToClassList("menu-button__icon");
            tile.Add(icon);
            Add(tile);

            label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList("menu-button__label");
            Add(label);

            var arrow = new MenuIcon { Kind = MenuIconKind.Next };
            arrow.AddToClassList("menu-button__arrow");
            Add(arrow);
        }

        [UxmlAttribute]
        public MenuIconKind Icon
        {
            get => icon.Kind;
            set => icon.Kind = value;
        }

        /// <summary>The action's name. The button's own text stays empty: the name is laid out beside the icon.</summary>
        [UxmlAttribute]
        public string Caption
        {
            get => label.text;
            set => label.text = value;
        }

        /// <summary>A short note at the right, such as "Soon" on a control that is not there yet. Empty: none.</summary>
        [UxmlAttribute]
        public string Tag
        {
            get => tag?.text ?? string.Empty;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    tag?.RemoveFromHierarchy();
                    tag = null;
                    return;
                }

                if (tag == null)
                {
                    tag = new Label { pickingMode = PickingMode.Ignore };
                    tag.AddToClassList("menu-button__tag");
                    Add(tag);
                }

                tag.text = value;
            }
        }
    }
}
