using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// A model painted in its owner's color, such as a Dart: the paint follows at once, applied at runtime
    /// without changing the shared material. A scene that shows the model sets it, from the palette or any
    /// other color.
    /// </summary>
    public interface IPaintControl
    {
        /// <summary>The color the owner's paint is shown in.</summary>
        Color Paint { get; set; }
    }
}
