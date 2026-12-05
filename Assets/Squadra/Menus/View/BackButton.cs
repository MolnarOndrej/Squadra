using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The way back from a screen of the menus: a round button with a chevron pointing left, at the top left
    /// of the screen beside its title (Menu.uss). Every screen that leads back uses this one, so none has a
    /// button with the word Back.
    /// </summary>
    [UxmlElement]
    public sealed partial class BackButton : Button
    {
        public BackButton()
        {
            AddToClassList("back-button");

            var icon = new MenuIcon { Kind = MenuIconKind.Previous };
            icon.AddToClassList("back-button__icon");
            Add(icon);
        }
    }
}
