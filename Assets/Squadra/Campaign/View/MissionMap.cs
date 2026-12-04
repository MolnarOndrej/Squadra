using System;
using System.Collections.Generic;
using Squadra.Campaign;
using Squadra.Menus;
using Squadra.Preparation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The campaign map: the catalog's missions as a row of cards, a page at a time, in the order they are
    /// played. Each card shows its mission's number and name and whether it is completed, available, locked
    /// or only a preview, and an available one launches its mission. When a mission has just been unlocked
    /// the map opens on its page and plays the unlock once. Below the cards a bar shows the whole campaign's
    /// progress, a step per mission, with how many are completed.
    /// </summary>
    public sealed class MissionMap : MonoBehaviour
    {
        const string UnlockingClass = "mission--unlocking";
        const string DenseClass = "mission-slots--dense";
        const string StepClass = "campaign-progress__step";

        // Above this many cards per page the cards get narrow, so their numbers and labels shrink.
        const int DenseFrom = 7;

        // The unlock reveal, in milliseconds. The wait that once lit the line from the mission before is
        // kept, so the reveal keeps its timing.
        const long RevealDelay = 450;
        const long LeadTime = 550;
        const long PulseTime = 500;

        static readonly string[] StateClasses =
        {
            "mission--preview", "mission--locked", "mission--available", "mission--completed", "mission--unavailable",
        };

        [SerializeField] MissionCatalog catalog;
        [Tooltip("How many missions one map page shows. More missions than this adds page arrows.")]
        [Range(MissionPages.MinPerPage, MissionPages.MaxPerPage)]
        [SerializeField] int missionsPerPage = MissionPages.DefaultPerPage;

        sealed class Slot
        {
            public Button Root;
            public Label Number;
            public MenuIcon Icon;
            public Label Name;
            public Label Status;
            public int Mission = -1;
        }

        readonly List<Slot> slots = new List<Slot>();
        readonly List<VisualElement> steps = new List<VisualElement>();
        readonly List<IVisualElementScheduledItem> reveals = new List<IVisualElementScheduledItem>();

        VisualElement slotRow;
        VisualElement progressBar;
        Label progressLabel;
        Button previousButton;
        Button nextButton;
        Button backButton;
        Button lastFocusedSlot;
        MenuAudio sounds;
        Action<int> launch;
        MissionSlot[] missions = Array.Empty<MissionSlot>();
        MissionPages pages;
        int page;
        bool open;

        public MissionCatalog Catalog => catalog;
        public int MissionsPerPage => missionsPerPage;
        public int Page => page;
        public int PageCount => pages.PageCount;

        /// <summary>
        /// Connects the map to its screen and declares its layout to the menu's navigation.
        /// <paramref name="onLaunch"/> gets the catalog index to play.
        /// </summary>
        public void Bind(VisualElement screen, MenuAudio audio, MenuNavigation navigation, Action<int> onLaunch)
        {
            sounds = audio;
            launch = onLaunch;
            slotRow = screen.Q("missionSlots");
            progressBar = screen.Q("campaignProgressBar");
            progressLabel = screen.Q<Label>("campaignProgressLabel");
            previousButton = screen.Q<Button>("previousPageButton");
            nextButton = screen.Q<Button>("nextPageButton");
            backButton = screen.Q<Button>("mapBackButton");
            previousButton.clicked += () => PreviousPage();
            nextButton.clicked += () => NextPage();

            DeclareLayout(navigation);
            slotRow.RegisterCallback<FocusInEvent>(focus =>
            {
                if (focus.target is Button slot && slot.ClassListContains("mission")) lastFocusedSlot = slot;
            });

            Refresh();
        }

        /// <summary>Replaces the catalog and page size at run time, for example to try a longer campaign.</summary>
        public void Configure(MissionCatalog newCatalog, int perPage)
        {
            catalog = newCatalog;
            missionsPerPage = Mathf.Clamp(perPage, MissionPages.MinPerPage, MissionPages.MaxPerPage);
            page = 0;
            if (slotRow != null) Refresh();
        }

        /// <summary>
        /// Call when the map screen appears. Shows the page of a newly unlocked mission and plays its
        /// reveal, or otherwise the page of the next mission to play.
        /// </summary>
        public void Open()
        {
            open = true;
            ReadCatalog();
            CampaignProgress progress = CampaignSession.Progress;
            int focus = CampaignRules.FirstPendingReveal(missions, progress);
            if (focus < 0) focus = CampaignRules.NextMission(missions, progress);
            page = focus < 0 ? 0 : pages.PageOf(focus);
            Render();
        }

        /// <summary>Call when the map screen is left. A reveal that was still playing stays pending.</summary>
        public void Close()
        {
            open = false;
            CancelReveals();
        }

        /// <summary>Same as clicking the previous-page arrow. Returns false when already on the first page.</summary>
        public bool PreviousPage() => TurnPage(-1);

        /// <summary>Same as clicking the next-page arrow. Returns false when already on the last page.</summary>
        public bool NextPage() => TurnPage(1);

        /// <summary>The element that should get keyboard focus when the map opens.</summary>
        public Focusable DefaultFocus()
        {
            Slot fallback = null;
            foreach (Slot slot in slots)
            {
                if (slot.Mission < 0 || !slot.Root.enabledSelf) continue;
                if (CampaignRules.StateOf(missions, CampaignSession.Progress, slot.Mission) == MissionState.Available)
                    return slot.Root;
                fallback ??= slot;
            }

            return fallback?.Root;
        }

        // ------------------------------------------------------------------ keyboard

        // Left and Right walk the row of the previous-page arrow, the missions and the next-page arrow,
        // wrapping around; hidden or disabled arrows and missions that cannot be played are passed over,
        // and a page turns only when an arrow is activated. Up and Down go from the row to Back above it,
        // and from Back to the mission that had the focus before, else the one to play next, else an arrow
        // that still leads somewhere. Left and Right do nothing on Back.
        void DeclareLayout(MenuNavigation navigation)
        {
            VisualElement row = previousButton.parent;
            navigation.AddLine(MenuAxis.Row, true, RowStops);
            navigation.AddLine(MenuAxis.Column, true, backButton, row);
            navigation.AddGroup(row, RowEntry);
        }

        List<VisualElement> RowStops()
        {
            var stops = new List<VisualElement> { previousButton };
            foreach (Slot slot in slots)
                stops.Add(slot.Root);
            stops.Add(nextButton);
            return stops;
        }

        VisualElement RowEntry()
        {
            if (lastFocusedSlot != null && lastFocusedSlot.canGrabFocus) return lastFocusedSlot;
            return DefaultFocus() as VisualElement ?? FirstUsable(nextButton, previousButton);
        }

        static Button FirstUsable(params Button[] buttons)
        {
            foreach (Button button in buttons)
                if (button.canGrabFocus) return button;
            return null;
        }

        // ------------------------------------------------------------------ pages

        bool TurnPage(int direction)
        {
            int target = page + direction;
            if (target < 0 || target >= pages.PageCount) return false;

            page = target;
            if (sounds != null) sounds.Select();
            Render();
            KeepFocus(direction);
            return true;
        }

        // A page turn can lock or empty the card that had the keyboard focus, or disable the arrow that
        // was just used at the last page. Focus then moves to a card that can be played, or failing that
        // to the arrow that still leads somewhere.
        void KeepFocus(int direction)
        {
            var focused = slotRow.focusController?.focusedElement as VisualElement;
            if (focused != null && focused.enabledInHierarchy && !focused.ClassListContains("mission")) return;

            Focusable target = DefaultFocus();
            if (target == null)
            {
                Button onward = direction > 0 ? nextButton : previousButton;
                target = onward.enabledSelf ? onward : direction > 0 ? previousButton : nextButton;
            }

            if (target.canGrabFocus) target.Focus();
        }

        void ReadCatalog()
        {
            missions = catalog != null ? catalog.ToSlots() : Array.Empty<MissionSlot>();
            pages = new MissionPages(missions.Length, missionsPerPage);
            page = pages.ClampPage(page);
        }

        void Refresh()
        {
            ReadCatalog();
            Render();
        }

        void Render()
        {
            CancelReveals();
            BuildSlots();

            CampaignProgress progress = CampaignSession.Progress;
            int first = pages.FirstOnPage(page);
            int count = pages.CountOnPage(page);
            for (int i = 0; i < slots.Count; i++)
            {
                Slot slot = slots[i];
                bool used = i < count;
                slot.Mission = used ? first + i : -1;
                slot.Root.EnableInClassList("mission--empty", !used);
                if (!used)
                {
                    slot.Root.SetEnabled(false);
                    slot.Number.text = string.Empty;
                    slot.Name.text = string.Empty;
                    slot.Status.text = string.Empty;
                    continue;
                }

                int index = first + i;
                bool pending = CampaignRules.NeedsReveal(missions, progress, index);
                Show(slot, index, pending ? MissionState.Locked : CampaignRules.StateOf(missions, progress, index));

                if (pending && open) Reveal(i);
            }

            ShowProgress(progress);

            bool arrows = pages.HasSeveralPages;
            previousButton.EnableInClassList("hidden", !arrows);
            nextButton.EnableInClassList("hidden", !arrows);
            previousButton.SetEnabled(pages.HasPrevious(page));
            nextButton.SetEnabled(pages.HasNext(page));
        }

        // ------------------------------------------------------------------ campaign progress

        // A step for every mission of the catalog, in order: filled when completed, half lit when it is the
        // one to play (once its card has shown the unlock), dark otherwise. The steps line up with the cards' outer edges, not with each card,
        // since the cards show one page and the bar the whole campaign.
        void ShowProgress(CampaignProgress campaign)
        {
            progressBar.parent.EnableInClassList("hidden", missions.Length == 0);
            while (steps.Count < missions.Length)
            {
                var step = new VisualElement { pickingMode = PickingMode.Ignore };
                step.AddToClassList(StepClass);
                progressBar.Add(step);
                steps.Add(step);
            }

            while (steps.Count > missions.Length)
            {
                steps[steps.Count - 1].RemoveFromHierarchy();
                steps.RemoveAt(steps.Count - 1);
            }

            for (int i = 0; i < steps.Count; i++)
            {
                MissionState state = CampaignRules.StateOf(missions, campaign, i);
                steps[i].EnableInClassList(StepClass + "--completed", state == MissionState.Completed);
                bool available = state == MissionState.Available && !CampaignRules.NeedsReveal(missions, campaign, i);
                steps[i].EnableInClassList(StepClass + "--available", available);
            }

            int completed = CampaignRules.CompletedMissions(missions, campaign);
            progressLabel.text = completed + " of " + missions.Length + (missions.Length == 1 ? " mission" : " missions")
                + " completed";
        }

        // ------------------------------------------------------------------ slots

        void BuildSlots()
        {
            if (slots.Count == pages.PerPage) return;

            slotRow.Clear();
            slots.Clear();
            slotRow.EnableInClassList(DenseClass, pages.PerPage >= DenseFrom);
            for (int i = 0; i < pages.PerPage; i++)
            {
                var slot = new Slot { Root = new Button() };
                slot.Root.AddToClassList("mission");

                // The number and the state tile along the top, the name and the status at the foot.
                var top = new VisualElement { pickingMode = PickingMode.Ignore };
                top.AddToClassList("mission__top");
                slot.Number = new Label { pickingMode = PickingMode.Ignore };
                slot.Number.AddToClassList("mission__number");
                top.Add(slot.Number);
                var tile = new VisualElement { pickingMode = PickingMode.Ignore };
                tile.AddToClassList("mission__tile");
                slot.Icon = new MenuIcon();
                slot.Icon.AddToClassList("mission__icon");
                tile.Add(slot.Icon);
                top.Add(tile);
                slot.Root.Add(top);

                var foot = new VisualElement { pickingMode = PickingMode.Ignore };
                foot.AddToClassList("mission__foot");
                slot.Name = new Label { pickingMode = PickingMode.Ignore };
                slot.Name.AddToClassList("mission__name");
                foot.Add(slot.Name);
                slot.Status = new Label { pickingMode = PickingMode.Ignore };
                slot.Status.AddToClassList("mission__status");
                foot.Add(slot.Status);
                slot.Root.Add(foot);

                slot.Root.clicked += () => Activate(slot);
                slotRow.Add(slot.Root);
                slots.Add(slot);
            }
        }

        void Show(Slot slot, int index, MissionState state)
        {
            for (int i = 0; i < StateClasses.Length; i++)
                slot.Root.EnableInClassList(StateClasses[i], i == (int)state);
            slot.Root.RemoveFromClassList(UnlockingClass);
            slot.Root.SetEnabled(state == MissionState.Available || state == MissionState.Completed);

            slot.Number.text = (index + 1).ToString("00");
            slot.Name.text = NameOf(index, state);
            slot.Icon.Kind = state == MissionState.Completed ? MenuIconKind.Check
                : state == MissionState.Available ? MenuIconKind.Play
                : MenuIconKind.Lock;
            slot.Root.tooltip = state == MissionState.Unavailable ? missions[index].Problem : string.Empty;
            switch (state)
            {
                case MissionState.Completed:
                    slot.Status.text = "Completed";
                    break;
                case MissionState.Available:
                    slot.Status.text = string.Empty; // its outline and play icon say it; only the other states are labeled
                    break;
                case MissionState.Locked:
                    slot.Status.text = "Complete " + MissionCatalog.LabelFor(index - 1);
                    break;
                case MissionState.Unavailable:
                    // The full reason is in the log, written when the mission was prepared.
                    slot.Status.text = "Could not be loaded";
                    break;
                default:
                    slot.Status.text = string.Empty; // its name says it: "Coming soon"
                    break;
            }
        }

        // The name the mission's file gives it; a preview has no file yet, and a mission that could not be
        // loaded has no name to show.
        string NameOf(int index, MissionState state)
        {
            if (state == MissionState.Preview) return "Coming soon";
            return MissionLibrary.TryGet(missions[index].Id, out PreparedMission mission)
                ? mission.Name
                : MissionCatalog.LabelFor(index);
        }

        void Activate(Slot slot)
        {
            if (slot.Mission < 0 || !CampaignRules.CanLaunch(missions, CampaignSession.Progress, slot.Mission)) return;
            launch?.Invoke(slot.Mission);
        }

        // ------------------------------------------------------------------ unlock reveal

        // The card starts out locked, then the lock gives way to the play icon with a pulse of its tile, a moment
        // later when the mission before it is on this page too. Only then is the reveal acknowledged.
        void Reveal(int slotIndex)
        {
            Slot slot = slots[slotIndex];
            int mission = slot.Mission;
            long unlockAt = RevealDelay;
            if (slotIndex > 0) unlockAt += LeadTime;

            Schedule(slot, unlockAt, () =>
            {
                Show(slot, mission, MissionState.Available);
                slot.Root.AddToClassList(UnlockingClass);
            });
            Schedule(slot, unlockAt + PulseTime, () =>
            {
                slot.Root.RemoveFromClassList(UnlockingClass);
                CampaignSession.Progress.MarkRevealed(missions[mission].Id);
                ShowProgress(CampaignSession.Progress);
                slot.Root.Focus();
            });
        }

        void Schedule(Slot slot, long delay, Action action)
        {
            reveals.Add(slot.Root.schedule.Execute(action).StartingIn(delay));
        }

        void CancelReveals()
        {
            foreach (IVisualElementScheduledItem reveal in reveals)
                reveal.Pause();
            reveals.Clear();
        }

#if UNITY_EDITOR
        // Lets the page size be tuned in the Inspector while the game runs.
        void OnValidate()
        {
            missionsPerPage = Mathf.Clamp(missionsPerPage, MissionPages.MinPerPage, MissionPages.MaxPerPage);
            if (Application.isPlaying && slotRow != null) Refresh();
        }
#endif
    }
}
