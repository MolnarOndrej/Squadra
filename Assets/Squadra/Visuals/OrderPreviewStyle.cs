using UnityEngine;

namespace Squadra
{
    /// <summary>The shared appearance of the order preview in missions and the Sandbox.</summary>
    [CreateAssetMenu(menuName = "Squadra/Order Preview Style", fileName = "OrderPreviewStyle")]
    public sealed class OrderPreviewStyle : ScriptableObject
    {
        [Header("Order preview")]
        [SerializeField] Color previewColor = Palette.Accent;
        [SerializeField]
        LineTuning preview = new LineTuning(
            brightness: 1.55f, opacity: 0.95f, width: 0.16f, dash: 0.26f, gap: 0.16f, endFade: 0.05f);

        public Color PreviewColor => previewColor;
        public LineTuning Preview => preview;
    }
}
