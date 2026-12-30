using UnityEngine;

namespace Squadra
{
    /// <summary>Where a Dart is as it warps: its middle, how it lies, with its nose along +Z and its top along +Y, and its length.</summary>
    public readonly struct WarpPlace
    {
        // From the close-up model's space, front along +X and top along -Z, to this one.
        static readonly Quaternion ToModel = Quaternion.Inverse(Quaternion.LookRotation(Vector3.down, Vector3.left));

        public WarpPlace(Vector3 middle, Quaternion lies, float length)
        {
            Middle = middle;
            Lies = lies;
            Length = length;
        }

        public Vector3 Middle { get; }
        public Quaternion Lies { get; }
        public float Length { get; }

        /// <summary>That of a Dart's close-up model, which is one unit long.</summary>
        public static WarpPlace Of(Transform model) => new WarpPlace(model.position, model.rotation * ToModel, model.lossyScale.x);
    }
}
