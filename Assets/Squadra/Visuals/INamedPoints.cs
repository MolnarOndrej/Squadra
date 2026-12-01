using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The points a model names, such as a Dart's mount points and muzzle points, where they are now, and
    /// the direction of those that have one, such as the way a gun fires. They follow the model as it
    /// moves and banks.
    /// </summary>
    public interface INamedPoints
    {
        /// <summary>How many points the model names.</summary>
        int PointCount { get; }

        /// <summary>The name of the point at <paramref name="index"/>.</summary>
        string PointName(int index);

        /// <summary>Where the point at <paramref name="index"/> is now, in world space.</summary>
        Vector3 PointPosition(int index);

        /// <summary>
        /// The direction of the point at <paramref name="index"/> now, in world space and one unit long, or
        /// false for a point that has none.
        /// </summary>
        bool TryPointDirection(int index, out Vector3 direction);
    }
}
