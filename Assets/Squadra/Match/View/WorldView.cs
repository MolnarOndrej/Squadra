using System.Globalization;
using Squadra.Simulation;
using Squadra.Visuals;
using TMPro;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// One planet, moon or asteroid in the scene. It is a copy of the scene's world template, given its
    /// place, size and surface when the mission's battlefield is built, and shows the world's live
    /// state: an aura in the owner's color, selection outline, fleet count and capture
    /// progress. While a battle is fought here it shows both sides' counts,
    /// and a capture that was running is shown held at the progress it had reached. The surface is the
    /// shared material of the world's look and is never changed by ownership. The orbit, rings and aura
    /// look as the shared <see cref="WorldStyle"/> says, read every frame, so an edit to it shows at once.
    /// </summary>
    [ExecuteAlways]
    public sealed class WorldView : MonoBehaviour
    {
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly int PowerId = Shader.PropertyToID("_Power");
        static readonly int RollId = Shader.PropertyToID("_Roll");
        static readonly int TiltId = Shader.PropertyToID("_Tilt");
        static readonly int RingOpacityId = Shader.PropertyToID("_RingOpacity");
        static readonly int RingOpeningId = Shader.PropertyToID("_RingOpening");
        static readonly int RingRollId = Shader.PropertyToID("_RingRoll");

        // Wide enough for the lanes of a large fleet to pass, and flat enough to read as an equator.
        const float OrbitOpening = 0.4f;

        // How the rings move: timing, not looks, so it stays here rather than in the style.
        const float SelectionRingSpin = 0.035f; // turns per second
        const float CapturePulseRate = 6f;     // radians per second
        const float SelectionPulseRate = 4.5f;

        [Header("Look")]
        [Tooltip("How the orbit, rings and aura look. Shared with every world of every mission.")]
        [SerializeField] WorldStyle style;
        [SerializeField] MeshRenderer surface;
        [SerializeField] MeshRenderer aura;
        [Tooltip("Not drawn until it gets a look that goes with the tilted orbits.")]
        [SerializeField] MeshRenderer ownerRing;
        [SerializeField] MeshRenderer captureRing;
        [SerializeField] MeshRenderer selectionRing;
        [SerializeField] TextMeshPro countLabel;

        // Given by Setup: the mission's or the sandbox's, never kept with the scene.
        float countClearance;
        float bodyRadius = 1f; // world units
        RingStyle capture;
        RingStyle selection;
        MaterialPropertyBlock auraBlock;

        // What the world shows outside a match: neutral, unless a sandbox sample says otherwise.
        WorldState preview;
        bool previewSelected;
        bool previewHovered;

        Color shownColor = Palette.Neutral;
        float auraShare = 1f;
        float ownedAmount;
        float selectAmount;
        float hoverAmount;
        float punch;
        float flash;
        long shownCountKey = long.MinValue;
        int shownPalette = -1;

        /// <summary>The Dart count as shown under the world. Both sides' counts during a battle.</summary>
        public string CountText => countLabel != null ? countLabel.GetParsedText() : string.Empty;

        public float BodyRadius => bodyRadius;

        /// <summary>Radius of the ring the stationed fleet orbits on.</summary>
        public float OrbitRadius => bodyRadius + (style != null ? style.OrbitGap : 0f);

        /// <summary>The plane the stationed fleet orbits in.</summary>
        internal WorldOrbit Orbit { get; private set; } = new WorldOrbit(1f, 0f);

        /// <summary>Radius of the round edge that hides what is behind the world. A rock has none: it is 0.</summary>
        internal float GlobeRadius { get; private set; }

        public float PickRadius => OrbitRadius + 0.3f;
        public Vector2 Position => transform.position;

        /// <summary>
        /// Makes this copy of the template one world of the mission. Call before the copy is first enabled.
        /// A sandbox world is set up again whenever its sample changes.
        /// </summary>
        public void Setup(Vector2 position, float radius, Material surfaceMaterial)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            bodyRadius = radius;
            if (surface != null) surface.sharedMaterial = surfaceMaterial;
            Layout();
        }

        // Along the planetary rings where a look shows them. Most looks carry the ring values unused, so their
        // opacity decides. Elsewhere the orbit leans with the surface, along its equator.
        static WorldOrbit OrbitOf(Material surface)
        {
            if (surface == null) return new WorldOrbit(OrbitOpening, 0f);
            if (surface.HasProperty(RingOpacityId) && surface.GetFloat(RingOpacityId) > 0f)
                return new WorldOrbit(surface.GetFloat(RingOpeningId), surface.GetFloat(RingRollId));
            if (surface.HasProperty(RollId)) return new WorldOrbit(OrbitOpening, surface.GetFloat(RollId));
            return new WorldOrbit(OrbitOpening, surface.HasProperty(TiltId) ? -surface.GetFloat(TiltId) : 0f);
        }

        /// <summary>Scale-pops the fleet count, e.g. when a Dart is built or a fleet arrives.</summary>
        public void Punch(float amount)
        {
            punch = Mathf.Max(punch, amount);
        }

        /// <summary>Briefly brightens the aura, e.g. when ownership changes.</summary>
        public void Flash(float amount)
        {
            flash = Mathf.Max(flash, amount);
        }

        public void Refresh(Node node, float deltaTime, bool selected, bool hovered, bool snapHover = false)
        {
            Render(WorldState.Of(node), deltaTime, selected, hovered, snapHover);
        }

        /// <summary>
        /// Shows a state no match has reached, for a sandbox sample: at once, with nothing blending in or
        /// counting down, and kept as it is until the next call. Outside Play Mode the world keeps showing
        /// it; in Play Mode the caller shows it every frame, as a match refreshes its worlds.
        /// </summary>
        public void ShowSample(WorldState state, bool selected, bool hovered)
        {
            preview = state;
            previewSelected = selected;
            previewHovered = hovered;
            Preview();
        }

        // ------------------------------------------------------------------ lifecycle

        void OnEnable()
        {
            EnsureHandles();
            Layout();
            if (!Application.isPlaying) Preview();
        }

        void Update()
        {
            // In the editor, show the template as a neutral world so the scene reads without pressing Play,
            // and a sandbox sample as the state it was given.
            if (!Application.isPlaying) Preview();
        }

        void Preview()
        {
            if (surface == null || captureRing == null || selectionRing == null || style == null) return;
            EnsureHandles();
            Layout();
            Render(preview, 1000f, previewSelected, previewHovered, false);
        }

        void EnsureHandles()
        {
            if (ownerRing != null && ownerRing.enabled) ownerRing.enabled = false;
            if (capture == null && captureRing != null) capture = new RingStyle(captureRing);
            if (selection == null && selectionRing != null) selection = new RingStyle(selectionRing);
            if (auraBlock == null) auraBlock = new MaterialPropertyBlock();
        }

        /// <summary>Sizes and places the child visuals and the fleet's orbit from <see cref="bodyRadius"/> and the surface.</summary>
        public void Layout()
        {
            if (surface != null)
            {
                float side = Shapes.BodyQuadSide(surface.sharedMaterial, bodyRadius);
                surface.transform.localScale = new Vector3(side, side, 1f);

                // Only Asteroid.shader draws a shape of its own; every other surface is a globe.
                bool rock = surface.sharedMaterial != null && surface.sharedMaterial.HasProperty(RollId);
                surface.sortingOrder = rock ? DartPlanes.RockOrder : DartPlanes.GlobeOrder;
                GlobeRadius = rock ? 0f : bodyRadius;
                Orbit = OrbitOf(surface.sharedMaterial);
            }

            if (aura != null && style != null)
            {
                float side = (OrbitRadius + style.AuraReach) * 2f;
                aura.transform.localScale = new Vector3(side, side, 1f);
                auraShare = Mathf.Min(1f, AuraAtEdge(1f) / AuraAtEdge(bodyRadius));
            }

            PlaceCount(countClearance);
        }

        // How bright the aura is where it leaves the world's edge. A small world covers less of the bright middle,
        // which would swallow the fleet in its own color, so it gets no more light there than a planet of radius 1.
        float AuraAtEdge(float radius)
        {
            float power = aura.sharedMaterial != null ? aura.sharedMaterial.GetFloat(PowerId) : 1f;
            return Mathf.Pow(1f - radius / (radius + style.OrbitGap + style.AuraReach), power);
        }

        // Keep counts in front of both opaque flight planes and below the formation.
        internal void PlaceCount(float clearance)
        {
            countClearance = clearance;
            if (countLabel != null)
                countLabel.transform.localPosition = new Vector3(0f, -Mathf.Max(OrbitRadius + 0.62f, clearance),
                    DartPlanes.LabelDepth);
        }

        // ------------------------------------------------------------------ rendering

        void Render(WorldState state, float deltaTime, bool selected, bool hovered, bool snapHover)
        {
            if (capture == null || selection == null || style == null) return;

            float blend = 1f - Mathf.Exp(-deltaTime * 6f);
            float fast = 1f - Mathf.Exp(-deltaTime * 14f);
            bool owned = state.Owner != Faction.Neutral;

            shownColor = Color.Lerp(shownColor, Palette.Of(state.Owner), blend);
            ownedAmount = Mathf.Lerp(ownedAmount, owned ? 1f : 0f, blend);
            selectAmount = Mathf.Lerp(selectAmount, selected ? 1f : 0f, fast);
            float hoverTarget = hovered ? 1f : 0f;
            hoverAmount = snapHover ? hoverTarget : Mathf.Lerp(hoverAmount, hoverTarget, fast);
            punch = Mathf.MoveTowards(punch, 0f, deltaTime * 2.2f);
            flash = Mathf.MoveTowards(flash, 0f, deltaTime * 1.6f);

            float time = Application.isPlaying ? Time.time : 0f;

            // Alone in showing the owner, also with no Darts here or with a captor's in orbit.
            if (aura != null)
            {
                float alpha = Mathf.Lerp(style.NeutralAuraOpacity, style.OwnedAuraOpacity * auraShare, ownedAmount)
                    + flash * style.FlashAuraOpacity + selectAmount * style.SelectedAuraOpacity;
                auraBlock.SetVector(TintId, Palette.Hdr(shownColor, style.AuraBrightness, alpha));
                aura.SetPropertyBlock(auraBlock);
            }

            // Capture: an arc in the captor's color filling clockwise over a faint full track. While the
            // captor is fighting, the arc stays where it had got to, broken into dashes and no longer
            // pulsing: held, not lost.
            bool capturing = state.Captor != Faction.Neutral;
            bool held = capturing && state.Fighting;
            capture.Visible = capturing;
            if (capturing)
            {
                RingTuning captureLook = held ? style.HeldCapture : style.RunningCapture;
                capture.Radius = OrbitRadius + style.CaptureOffset;
                capture.Shape(captureLook);
                capture.Arc = state.CaptureProgress;
                capture.Spin = 0f;
                float brightness = held
                    ? captureLook.Brightness
                    : captureLook.Brightness + style.CapturePulse * Mathf.Sin(time * CapturePulseRate);
                capture.Tint = Palette.Hdr(Palette.Of(state.Captor), brightness, captureLook.Opacity);
                capture.Apply();
            }

            // Selection outline: a rotating dashed ring in the selection color; fainter while only hovered.
            float outline = Mathf.Max(selectAmount * style.SelectedRing.Opacity, hoverAmount * style.HoveredRing.Opacity);
            selection.Visible = outline > 0.01f;
            if (selection.Visible)
            {
                RingTuning selectionLook = RingTuning.Lerp(style.HoveredRing, style.SelectedRing, selectAmount);
                float pulse = selectAmount * style.SelectionPulse * Mathf.Sin(time * SelectionPulseRate);
                float offset = capturing ? style.SelectionOffsetWhileCapturing : style.SelectionOffset;
                selection.Radius = OrbitRadius + offset + pulse;
                selection.Shape(selectionLook);
                selection.Spin = SelectionRingSpin;
                selection.Tint = Palette.Hdr(style.SelectionColor, selectionLook.Brightness, outline);
                selection.Apply();
            }

            RenderCount(state);
        }

        void RenderCount(WorldState state)
        {
            // A player shown in another color has its labels written again in it.
            if (shownPalette != Palette.Version)
            {
                shownPalette = Palette.Version;
                shownCountKey = long.MinValue;
            }

            if (countLabel != null)
            {
                bool show = state.Fighting || state.Occupant != Faction.Neutral;
                long key = state.Darts + 100000L * (int)state.Occupant;
                if (state.Fighting) key += 1000000L * (1 + (int)state.Arriving) + 10000000L * state.ArrivingDarts;
                if (key != shownCountKey)
                {
                    shownCountKey = key;
                    if (state.Fighting)
                    {
                        // Both sides, each in its own color: the stationed side first.
                        countLabel.color = Color.white;
                        countLabel.text = Colored(state.Occupant, state.Darts)
                            + "<size=38%><color=#" + ColorUtility.ToHtmlStringRGB(Palette.TextDim) + ">  VS  </color></size>"
                            + Colored(state.Arriving, state.ArrivingDarts);
                    }
                    else
                    {
                        if (show) countLabel.SetText("{0}", state.Darts);
                        else countLabel.SetText(string.Empty);
                        countLabel.color = Palette.Bright(Palette.Of(state.Occupant), 0.3f);
                    }
                }

                float scale = 1f + punch * 0.35f;
                countLabel.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        static string Colored(Faction faction, int darts)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(Palette.Bright(Palette.Of(faction), 0.3f)) + ">"
                + darts.ToString(CultureInfo.InvariantCulture) + "</color>";
        }
    }
}
