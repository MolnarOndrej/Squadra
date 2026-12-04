namespace Squadra.Preparation
{
    /// <summary>
    /// The stable ID of the surface material assigned to a world.
    /// </summary>
    public sealed class WorldLook
    {
        public WorldLook(string variantId)
        {
            VariantId = variantId ?? "";
        }

        /// <summary>The surface material variant, by the stable ID its world pool gives it.</summary>
        public string VariantId { get; }

        public override string ToString() => VariantId;
    }
}
