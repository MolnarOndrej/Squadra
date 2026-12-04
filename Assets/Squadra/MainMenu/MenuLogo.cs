using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The main menu's logo: SQUADRA in Sora Bold with both A's drawn as Darts. The first Dart is in the text
    /// color; the last is in the accent color with its engine glow and a dotted trail. Its letters are laid out
    /// in MainMenu.uss, where the gaps beside the Darts are set by eye, as type is kerned.
    /// </summary>
    [UxmlElement]
    public sealed partial class MenuLogo : VisualElement
    {
        readonly LogoDart flier;

        public MenuLogo()
        {
            AddToClassList("logo");
            pickingMode = PickingMode.Ignore;

            Add(Letters("SQU"));
            Add(Slot(new LogoDart(false), "logo__slot--first", "logo__dart--first"));
            Add(Letters("DR"));
            flier = new LogoDart(true);
            Add(Slot(flier, "logo__slot--last", "logo__dart--last"));
        }

        /// <summary>The last Dart, the one with an engine.</summary>
        public LogoDart Flier => flier;

        static Label Letters(string text)
        {
            var letters = new Label(text) { pickingMode = PickingMode.Ignore };
            letters.AddToClassList("logo__letters");
            return letters;
        }

        // A slot holds a Dart's place among the letters, a capital letter's height; the Dart stands on its foot
        // and may leave it.
        static VisualElement Slot(LogoDart dart, string slotClass, string dartClass)
        {
            var slot = new VisualElement { pickingMode = PickingMode.Ignore };
            slot.AddToClassList("logo__slot");
            slot.AddToClassList(slotClass);
            dart.AddToClassList("logo__dart");
            dart.AddToClassList(dartClass);
            slot.Add(dart);
            return slot;
        }
    }
}
