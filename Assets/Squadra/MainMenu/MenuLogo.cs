using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The main menu's logo: SQUADRA in Sora Bold with both A's drawn as Darts in the text color. Its letters are
    /// laid out in MainMenu.uss, where the gaps beside the Darts are set by eye, as type is kerned.
    /// </summary>
    [UxmlElement]
    public sealed partial class MenuLogo : VisualElement
    {
        public MenuLogo()
        {
            AddToClassList("logo");
            pickingMode = PickingMode.Ignore;

            Add(Letters("SQU"));
            Add(Slot("logo__slot--first"));
            Add(Letters("DR"));
            Add(Slot("logo__slot--last"));
        }

        static Label Letters(string text)
        {
            var letters = new Label(text) { pickingMode = PickingMode.Ignore };
            letters.AddToClassList("logo__letters");
            return letters;
        }

        // A slot holds a Dart's place among the letters, a capital letter's height, with the Dart standing in it.
        static VisualElement Slot(string slotClass)
        {
            var slot = new LogoDart();
            slot.AddToClassList("logo__slot");
            slot.AddToClassList(slotClass);
            return slot;
        }
    }
}
