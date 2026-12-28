using System.Collections.Generic;
using Squadra.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Squadra
{
    /// <summary>
    /// The heads-up display, drawn as world-space text pinned to the edges of the camera view:
    /// title, fleet totals, match clock and a contextual hint. The human's total stands on the left of the
    /// "VS" and a single opponent's on the right in the same size; several opponents share that side in
    /// smaller columns, and one that is out of the match is dimmed. When the match ends it fades the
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

        // How far from the center the totals start, in the same units.
        const float TallyOffset = 0.55f;

        // Several opponents: how wide a column gets at most, the width from which four digits fit in full size,
        // the room between two columns, what the clock needs at the end of the row, how far the row is lowered
        // to stand level with the human's total, and the size of its text beside that one.
        const float WidestColumn = 1.3f;
        const float FullSizeColumn = 1.1f;
        const float ColumnGap = 0.1f;
        const float ClockRoom = 1.9f;
        const float ColumnDrop = 0.15f;
        const float ColumnTextSize = 0.68f;
        const float OutOpacity = 0.35f;

        [SerializeField] CameraRig rig;
        [SerializeField] float margin = 0.45f;

        [Header("Top bar")]
        [SerializeField] TextMeshPro title;
        [SerializeField] TextMeshPro subtitle;
        [SerializeField, FormerlySerializedAs("blueTally")] TextMeshPro humanTally;
        [Tooltip("The opponent's total. With several opponents it is copied, one column for each.")]
        [SerializeField, FormerlySerializedAs("redTally")] TextMeshPro opponentTally;
        [SerializeField] TextMeshPro versus;
        [SerializeField] TextMeshPro clock;
        [SerializeField] TextMeshPro clockCaption;

        [Header("Bottom")]
        [SerializeField] TextMeshPro hint;

        [Header("Result")]
        [SerializeField] GameObject resultRoot;
        [SerializeField] MeshRenderer scrim;

        /// <summary>One opponent's total on the HUD and what it shows now.</summary>
        sealed class Column
        {
            public Faction Faction;
            public TextMeshPro Text;
            public int Shown = -1;
            public bool Out;
        }

        readonly List<Column> opponents = new List<Column>();
        MaterialPropertyBlock scrimBlock;
        string shownHint;
        Faction human;
        int shownHuman = -1;
        float columnWidth;
        float tallySize;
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

        /// <summary>Gives every player of the match its total, in its own color. Called once, as the match is set up.</summary>
        public void ShowPlayers(Match match)
        {
            if (humanTally == null || opponentTally == null) return;

            human = match.Human;
            humanTally.color = TallyColor(human);
            foreach (MatchPlayer player in match.Players)
            {
                if (player.Faction == human) continue;

                TextMeshPro text = opponents.Count == 0
                    ? opponentTally
                    : Instantiate(opponentTally, opponentTally.transform.parent);
                text.color = TallyColor(player.Faction);
                opponents.Add(new Column { Faction = player.Faction, Text = text });
            }

            if (opponents.Count < 2) return;

            tallySize = opponentTally.fontSize;
            foreach (Column column in opponents) column.Text.enableAutoSizing = true;
        }

        static Color TallyColor(Faction faction) => Palette.Bright(Palette.Of(faction), 0.25f);

        public void SetHint(string text)
        {
            if (hint == null || text == shownHint) return;
            shownHint = text;
            hint.text = text;
        }

        public void SetStatus(Match match)
        {
            int darts = match.TotalDarts(human);
            if (darts != shownHuman && humanTally != null)
            {
                shownHuman = darts;
                humanTally.text = darts + "\n<size=34%><cspace=0.12em>" + Palette.NameOf(human) + " FLEET</cspace></size>";
            }

            foreach (Column opponent in opponents)
                Refresh(opponent, match);

            int seconds = (int)MatchClock.WholeSeconds(match.Elapsed);
            if (seconds != shownSeconds && clock != null)
            {
                shownSeconds = seconds;
                clock.text = MatchClock.Format(seconds);
            }
        }

        void Refresh(Column opponent, Match match)
        {
            bool several = opponents.Count > 1;
            int darts = match.TotalDarts(opponent.Faction);
            if (darts != opponent.Shown)
            {
                opponent.Shown = darts;
                opponent.Text.text = darts + (several ? "\n<size=46%><cspace=0.08em>" : "\n<size=34%><cspace=0.12em>")
                    + Palette.NameOf(opponent.Faction) + (several ? "</cspace></size>" : " FLEET</cspace></size>");
            }

            // Out of a match that goes on. A side without Darts that still owns a world stays bright.
            if (!several || opponent.Out || match.IsAlive(opponent.Faction)) return;

            opponent.Out = true;
            opponent.Text.alpha = OutOpacity;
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
            float tallyTop = top + 0.05f * scale;
            float opponentsLeft = centerX + TallyOffset * scale;
            Place(humanTally, centerX - TallyOffset * scale, tallyTop, scale);
            if (opponents.Count > 1) PlaceColumns(opponentsLeft, right - ClockRoom * scale, tallyTop - ColumnDrop * scale, scale);
            else Place(opponentTally, opponentsLeft, tallyTop, scale);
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

        void PlaceColumns(float left, float right, float y, float scale)
        {
            // Only a window of another shape changes the width; setting it lays the texts out again.
            float width = Mathf.Min(WidestColumn, (right - left) / scale / opponents.Count);
            if (Mathf.Abs(width - columnWidth) > 0.001f) SizeColumns(width);

            for (int i = 0; i < opponents.Count; i++)
                Place(opponents[i].Text, left + i * width * scale, y, scale);
        }

        // One size for all, smaller in a narrow window. Only a count of five digits or more that is still
        // too long for its column gets smaller on its own, rather than run into the next one.
        void SizeColumns(float width)
        {
            columnWidth = width;
            float size = tallySize * ColumnTextSize * Mathf.Min(1f, width / FullSizeColumn);
            foreach (Column column in opponents)
            {
                column.Text.fontSizeMin = size * 0.3f;
                column.Text.fontSizeMax = size;
                RectTransform area = column.Text.rectTransform;
                area.sizeDelta = new Vector2(width - ColumnGap, area.sizeDelta.y);
            }
        }

        static void Place(TextMeshPro text, float x, float y, float scale)
        {
            if (text == null) return;

            text.transform.position = new Vector3(x, y, DartPlanes.LabelDepth);
            text.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
