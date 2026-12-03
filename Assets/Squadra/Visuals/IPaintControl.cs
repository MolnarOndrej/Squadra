using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A model painted in its owner's color, such as a Dart: the paint follows at once, applied at runtime
    /// without changing the shared material. A scene that shows the model sets it, from the palette or any
    /// other color. The model's look may paint a deeper shade of it, as the Dart does on its hull.
    /// </summary>
    public interface IPaintControl
    {
        /// <summary>The owner's color, as the palette or a picker gives it.</summary>
        Color Paint { get; set; }
    }
}
