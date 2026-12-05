using Unity.Scripting.LifecycleManagement;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The picture behind the menus' screens: one of the wallpapers in <c>Visuals/Textures/Wallpapers</c>, filling
    /// the element. On a screen of another shape it is cropped from the left first, the side the menu covers
    /// (MenuWallpaper.uss). Each time the main menu opens it shows another wallpaper, chosen at random; the pause
    /// menu shows the one last chosen behind its pages, so a page looks the same from either menu.
    /// </summary>
    [UxmlElement]
    [AutoStaticsCleanup]
    public sealed partial class MenuWallpaper : VisualElement
    {
        // Each wallpaper is a class of MenuWallpaper.uss, which names its image.
        static readonly string[] Wallpapers =
        {
            "commander", "fleet", "orbital-station", "lunar-base", "hangar", "war-room",
        };

        const string ClassPrefix = "menu-wallpaper--";

        // The wallpaper last chosen, kept for the game session; none until the first menu is built.
        static int? chosen;

        int shown = -1;

        public MenuWallpaper()
        {
            AddToClassList("menu-wallpaper");
            pickingMode = PickingMode.Ignore;
            chosen ??= UnityEngine.Random.Range(0, Wallpapers.Length);
            Show(chosen.Value);
        }

        /// <summary>Shows a wallpaper other than the last one, chosen at random, and keeps it for the menus.</summary>
        public void ShowNext()
        {
            int next = UnityEngine.Random.Range(0, Wallpapers.Length - 1);
            if (next >= shown) next++;
            chosen = next;
            Show(next);
        }

        void Show(int index)
        {
            if (index == shown) return;

            if (shown >= 0) RemoveFromClassList(ClassPrefix + Wallpapers[shown]);
            shown = index;
            AddToClassList(ClassPrefix + Wallpapers[index]);
        }
    }
}
