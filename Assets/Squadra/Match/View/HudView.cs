using Squadra.Simulation;
using TMPro;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The heads-up display, drawn as world-space text pinned to the edges of the camera view:
    /// title, fleet totals, match clock and a contextual hint. When the match ends it fades the
    /// battlefield behind a scrim; the results panel is drawn over that by <see cref="ResultsScreen"/>.
    /// The results scrim is suspended while the shared pause menu covers the battlefield.
    /// </summary>
    [ExecuteAlways]
    public sealed class HudView : MonoBehaviour
    {
        static readonly int TintId = Shader.PropertyToID("_Tint");

        const float ResultDimOpacity = 0.72f;
        const float ResultFadeSeconds = 0.6f;

        // The view height the HUD's sizes are given for. A larger map shows more of the world, and the
        // HUD grows with the view so that it keeps its size on screen.
        const float ReferenceViewHeight = 10f;

        [SerializeField] CameraRig rig;
        [SerializeField] float margin = 0.45f;

        [Header("Top bar")]
        [SerializeField] TextMeshPro title;
        [SerializeField] TextMeshPro subtitle;
        [SerializeField] TextMeshPro blueTally;
        [SerializeField] TextMeshPro redTally;
        [SerializeField] TextMeshPro versus;
        [SerializeField] TextMeshPro clock;
        [SerializeField] TextMeshPro clockCaption;

        [Header("Bottom")]
        [SerializeField] TextMeshPro hint;

        [Header("Result")]
        [SerializeField] GameObject resultRoot;
        [SerializeField] MeshRenderer scrim;

        MaterialPropertyBlock scrimBlock;
        string shownHint;
        int shownBlue = -1;
        int shownRed = -1;
        int shownSeconds = -1;
        float resultAge = -1f;
        bool resultBackdropSuspended;

        /// <summary>True once the battlefield has started to fade behind the results.</summary>
        public bool ResultVisible => resultAge >= 0f;

        /// <summary>The current opacity at the centre of the results scrim.</summary>
        public float ScrimOpacity => resultBackdropSuspended ? 0f : ResultDimOpacity * ResultCover();

        /// <summary>The line under the title: which mission this is.</summary>
        public void SetSubtitle(string text)
        {
            if (subtitle != null) subtitle.text = text;
        }

        public void SetHint(string text)
        {
            if (hint == null || text == shownHint) return;
            shownHint = text;
            hint.text = text;
        }

        public void SetStatus(Match match)
        {
            int blue = match.TotalDarts(Faction.Blue);
            if (blue != shownBlue && blueTally != null)
            {
                shownBlue = blue;
                blueTally.text = blue + "\n<size=34%><cspace=0.12em>BLUE FLEET</cspace></size>";
            }

            int red = match.TotalDarts(Faction.Red);
            if (red != shownRed && redTally != null)
            {
                shownRed = red;
                redTally.text = red + "\n<size=34%><cspace=0.12em>RED FLEET</cspace></size>";
            }

            int seconds = (int)MatchClock.WholeSeconds(match.Elapsed);
            if (seconds != shownSeconds && clock != null)
            {
                shownSeconds = seconds;
                clock.text = MatchClock.Format(seconds);
            }
        }

        /// <summary>Fades the battlefield for the results panel and clears the gameplay hint.</summary>
        public void ShowResult()
        {
            if (resultRoot == null || ResultVisible) return;

            resultAge = 0f;
            resultRoot.SetActive(!resultBackdropSuspended);
            SetHint(string.Empty);
            ApplyScrim();
        }

        /// <summary>Hides the results backdrop while the pause menu supplies its own cover.</summary>
        public void SetResultBackdropSuspended(bool suspended)
        {
            resultBackdropSuspended = suspended;
            if (resultRoot == null || !ResultVisible) return;

            resultRoot.SetActive(!suspended);
            ApplyScrim();
        }

        void OnEnable()
        {
            LateUpdate();
        }

        void LateUpdate()
        {
            if (rig == null) return;

            Rect view = rig.View;
            float scale = Mathf.Max(0.01f, view.height / ReferenceViewHeight);
            float left = view.xMin + margin * scale;
            float right = view.xMax - margin * scale;
            float top = view.yMax - margin * scale;
            float bottom = view.yMin + margin * scale;
            float centerX = view.center.x;

            Place(title, left, top, scale);
            Place(subtitle, left, top - 0.72f * scale, scale);
            Place(blueTally, centerX - 0.55f * scale, top + 0.05f * scale, scale);
            Place(redTally, centerX + 0.55f * scale, top + 0.05f * scale, scale);
            Place(versus, centerX, top - 0.3f * scale, scale);
            // Keep the clock below the Pause Menu button in the top-right corner.
            float clockTop = top - 0.3f * scale;
            Place(clock, right, clockTop, scale);
            Place(clockCaption, right, clockTop - 0.62f * scale, scale);
            Place(hint, centerX, bottom, scale);

            if (Application.isPlaying && ResultVisible) resultAge += Time.unscaledDeltaTime;

            if (resultRoot != null && resultRoot.activeSelf)
            {
                Vector2 center = view.center;
                scrim.transform.position = new Vector3(center.x, center.y, DartPlanes.LabelDepth);
                scrim.transform.localScale = new Vector3(view.width + 3f, view.height + 3f, 1f);

                if (Application.isPlaying && ResultVisible) ApplyScrim();
            }
        }

        float ResultCover()
        {
            if (!ResultVisible) return 0f;

            float t = Mathf.Clamp01(resultAge / ResultFadeSeconds);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        void ApplyScrim()
        {
            if (scrimBlock == null) scrimBlock = new MaterialPropertyBlock();
            Color cover = Palette.Void.linear;
            scrimBlock.SetVector(TintId, new Vector4(cover.r, cover.g, cover.b, ScrimOpacity));
            scrim.SetPropertyBlock(scrimBlock);
        }

        static void Place(TextMeshPro text, float x, float y, float scale)
        {
            if (text == null) return;

            text.transform.position = new Vector3(x, y, DartPlanes.LabelDepth);
            text.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
