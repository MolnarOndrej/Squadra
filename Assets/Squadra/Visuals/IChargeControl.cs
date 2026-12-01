namespace Squadra
{
    /// <summary>
    /// A model with guns that glow as they charge, such as a Dart: one value from none to full for every
    /// gun, applied at runtime without changing the shared material.
    /// </summary>
    public interface IChargeControl
    {
        /// <summary>How far the guns are charged, from 0, bare hardware, to 1, fully charged.</summary>
        float Charge { get; set; }
    }
}
