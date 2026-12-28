using Squadra.Viewpoint;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// How the camera feels, tuned in the Inspector: the starting view, how far and how fast it zooms and
    /// moves, how the mouse and keys drive it, and how impacts shake it. One asset is shared by every scene's
    /// camera, so a change is made once and holds in the main menu, every mission and the Sandbox; it is
    /// read every frame, so it can be tuned while playing. What it holds is the standard the player's
    /// sensitivities and screen shake in Settings start from. Dodge Practice's camera, tuned in its own scene,
    /// takes only <see cref="ShakeStrength"/> from it, so that the setting means the same everywhere.
    /// The scene builders create the asset with these defaults when it is missing and otherwise leave it as edited.
    /// </summary>
    [CreateAssetMenu(menuName = "Squadra/Camera Style", fileName = "CameraStyle")]
    public sealed class CameraStyle : ScriptableObject
    {
        [Header("Zoom and movement")]
        [Tooltip("The area every mission and Sandbox run opens on, fitted to the window: the 16:9 view the "
            + "battlefield was designed for. The whole-map view is never smaller, so a smaller map is shown at "
            + "this scale rather than blown up.")]
        [SerializeField] Vector2 startingArea = new Vector2(17.8f, 10f);
        [Tooltip("A map whose worlds need at most this many times the starting area's height, leaving out the "
            + "room for the HUD and the Sandbox panel, opens on the whole map instead of on the player's "
            + "starting world. 1 opens on the whole map only when the worlds fit the starting area.")]
        [Min(1f)]
        [SerializeField] float wholeMapOpeningLimit = 1.5f;
        [Tooltip("The height of the map shown when zoomed in as close as the camera goes, in map units.")]
        [Min(0.1f)]
        [SerializeField] float closestHeight = 3.5f;
        [Tooltip("How far past the outermost worlds, with their orbits and names, the view can be moved, in map units.")]
        [Min(0f)]
        [SerializeField] float border = 1.5f;
        [Tooltip("How much one wheel notch or one press of + or - zooms, as a factor on the height of the map shown.")]
        [Min(1.01f)]
        [SerializeField] float zoomStep = 1.25f;
        [Tooltip("Seconds a zoom, or Home's way to the whole map, takes to reach its target.")]
        [Min(0f)]
        [SerializeField] float zoomEaseSeconds = 0.15f;
        [Tooltip("How fast the keys and the screen edges move the view, in screen heights per second. It looks "
            + "the same at every zoom.")]
        [Min(0f)]
        [SerializeField] float moveSpeed = 1f;
        [Tooltip("Seconds that keyboard and edge movement take to reach full speed. They stop at once.")]
        [Min(0f)]
        [SerializeField] float moveEaseSeconds = 0.15f;
        [Tooltip("Seconds the view takes to ease back to the whole map when a mission ends.")]
        [Min(0f)]
        [SerializeField] float wholeMapEaseSeconds = 1f;

        [Header("Mouse and keys")]
        [Tooltip("How close to the edge of the window the cursor moves the view, as a share of the window's "
            + "height, so that it is as wide at every resolution.")]
        [Range(0.002f, 0.1f)]
        [SerializeField] float edgeStripShare = 0.03f;
        [Tooltip("How far the cursor must move with the left button held, as a share of the window's height, "
            + "before the press pans the map instead of being a click.")]
        [Range(0.001f, 0.05f)]
        [SerializeField] float dragThresholdShare = 0.01f;
        [Tooltip("How far the cursor may stray with the left button held, as a share of the window's height, "
            + "and still click where the map has no room to pan, as when all of it is shown.")]
        [Range(0.001f, 0.2f)]
        [SerializeField] float clickReachShare = 0.05f;
        [Tooltip("Seconds between zoom steps while + or - is held.")]
        [Min(0.02f)]
        [SerializeField] float zoomRepeatSeconds = 0.1f;

        [Header("Shake")]
        [SerializeField] float shakeDecay = 5f;
        [Tooltip("The strongest shake, in map units: a view zoomed in shows it larger on screen.")]
        [SerializeField] float maxShake = 0.3f;
        [Tooltip("How far outside the view an impact still shakes the screen, fading out, in heights of the "
            + "view. An impact in view shakes it fully.")]
        [Min(0f)]
        [SerializeField] float shakeReach = 0.5f;
        [Tooltip("How many times as far every camera shakes with Screen Shake at Immersive in Settings as at "
            + "Standard, which is the shake as tuned here and in Dodge Practice. Off never shakes.")]
        [Min(1f)]
        [SerializeField] float immersiveShake = 2f;

        public Vector2 StartingArea => startingArea;
        public float WholeMapOpeningLimit => wholeMapOpeningLimit;
        public float ClosestHeight => closestHeight;
        public float Border => border;
        public float ZoomStep => zoomStep;
        public float ZoomEaseSeconds => zoomEaseSeconds;
        public float MoveSpeed => moveSpeed;
        public float MoveEaseSeconds => moveEaseSeconds;
        public float WholeMapEaseSeconds => wholeMapEaseSeconds;
        public float EdgeStripShare => edgeStripShare;
        public float DragThresholdShare => dragThresholdShare;
        public float ClickReachShare => clickReachShare;
        public float ZoomRepeatSeconds => zoomRepeatSeconds;
        public float ShakeDecay => shakeDecay;
        public float MaxShake => maxShake;
        public float ShakeReach => shakeReach;

        /// <summary>The factor on every camera's shake at the player's choice: 0 at Off, 1 at Standard.</summary>
        public float ShakeStrength(ScreenShake shake)
        {
            return (float)CameraPreferences.ShakeStrength(shake, immersiveShake);
        }
    }
}
