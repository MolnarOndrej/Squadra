using System.Collections.Generic;
using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// Runs the base of operations: stands the places of its list on their docks, gives each a title, keeps one of
    /// them highlighted, and takes the player into the one they choose: the mission map over the base itself, or a
    /// scene of its own. It puts the parts together and passes on what the player does; how the camera flies, how a
    /// place lights up and what a place has to say are each a part's own.
    ///
    /// The highlight is the title with the focus, as on every menu screen, and stays on the last place pointed at
    /// when the focus goes to Enter or the way back.
    ///
    /// Nothing the player does counts while they can't see what it would do: on the way into a place, and on the way back
    /// until the titles and the card are there again.
    /// </summary>
    public sealed class HomeBaseScreen : MonoBehaviour
    {
        const string HiddenClass = "hidden";
        const string ActiveScreenClass = "screen--active";
        const string FadeClass = "fade--on";
        const string AwayClass = "base-layer--away";
        const string DimmedClass = "base-dim--on";
        const string DockPrefix = "Dock.";
        const string PlatformPrefix = "Platform.";

        // The longest step a frame counts as. Opening the base takes a while, and the first frames would otherwise skip
        // most of the camera's way out of a place.
        const float LongestStep = 0.05f;

        // The picture starts to fade, or to dim for the mission map, this far into the flight: late enough for the place's
        // answer and the flight to be seen, and it is dark as the camera gets there.
        const float FadeFrom = 0.45f;

        // On the way back the titles and the card come up once the camera is this near the wide view. Closer to the place
        // the titles of all the others crowd at the screen's edges, over each other and over the card.
        const float ClearFrom = 0.4f;

        // As the base wakes no title comes up before this many seconds: Command's stands on the galaxy (HoloGalaxy), and
        // would hang in the empty sky until its light is there.
        const float TitlesFrom = 0.95f;

        // Kept free between two titles one over the other, in units of the panel: they shift a little as the camera sways.
        const float TitleGap = 10f;

        [SerializeField] UIDocument document;
        [SerializeField] HomePlaces places;
        [Tooltip("The rings, spokes, platforms and docks the places stand on.")]
        [SerializeField] Transform wheel;
        [SerializeField] HomeBaseCamera view;
        [SerializeField] BaseWaking waking;
        [Tooltip("The squadrons near the base, whose pair on watch comes home soon after the player does.")]
        [SerializeField] BaseSquadrons squadrons;
        [SerializeField] MissionMap map;
        [SerializeField] MenuAudio sounds;
        [Tooltip("Dodge Practice's tuning, for the levels the Evasion Field shows.")]
        [SerializeField] DodgePracticeTuning dodging;
        [SerializeField] PlaceSiteStyle style = new PlaceSiteStyle();

        readonly List<PlaceSite> sites = new List<PlaceSite>();
        readonly List<PlaceTitle> titles = new List<PlaceTitle>();
        readonly List<PlaceState> states = new List<PlaceState>();
        readonly List<int> waits = new List<int>();
        readonly List<System.Numerics.Vector2> standing = new List<System.Numerics.Vector2>();
        // The places' numbers, the nearest to the camera first, and the room their titles take in that order.
        readonly List<int> nearestFirst = new List<int>();
        readonly List<TitleBox> boxes = new List<TitleBox>();
        readonly CardAim aim = new CardAim();
        float[] lifts;
        TitleBox cardBox;
        Vector2 spreadOver;
        Vector2 pointer;
        PlacePointing pointing;
        PlaceReports reports;
        PlaceCard card;
        MenuNavigation navigation;
        VisualElement root;
        VisualElement baseLayer;
        VisualElement sky;
        VisualElement dim;
        VisualElement mapScreen;
        VisualElement fade;
        Label greeting;
        int highlighted = -1;
        int pressed = -1;
        int entering = -1;
        bool mapOpen;
        bool loading;
        bool drawingBack;
        bool spread;
        bool aiming;

        /// <summary>The highlighted place's number in the list, or -1 before the base has opened.</summary>
        public int Highlighted => highlighted;

        public bool MapOpen => mapOpen;

        /// <summary>True on the way into a place, while no input counts.</summary>
        public bool Entering => entering >= 0 || loading;

        /// <summary>False on the way into a place, and on the way back until the titles and the card can be seen.</summary>
        public bool TakesInput => !Entering && !drawingBack;

        // ------------------------------------------------------------------ what the player does

        /// <summary>Highlights a place by its number in the list and gives its title the focus, as pointing at it does.</summary>
        public void Highlight(int index)
        {
            if (index < 0 || index >= sites.Count) return;

            Light(index);
            if (root.focusController.focusedElement != titles[index].Button) titles[index].Button.Focus();
        }

        // The focus alone decides what is lit: a title that gets it calls this.
        void Light(int index)
        {
            if (index == highlighted) return;

            if (highlighted >= 0)
            {
                sites[highlighted].Highlighted = false;
                titles[highlighted].Light(false);
            }

            highlighted = index;
            sites[index].Highlighted = true;
            titles[index].Light(true);
            ShowCard();
        }

        /// <summary>
        /// Flies into a place and opens what it leads to. A place that can't be entered answers and stays shut, and nothing
        /// is taken in on the way.
        /// </summary>
        public void Enter(int index)
        {
            if (!TakesInput || mapOpen || index < 0 || index >= sites.Count) return;

            Light(index);
            sites[index].Answer(view.View.transform.position);
            if (!PlaceRules.CanEnter(states[index])) return;

            HomePlace place = sites[index].Place;
            entering = index;
            sounds.Select();
            Vector3 dock = sites[index].transform.position;
            view.FlyTo(dock + place.ViewFrom, dock + place.ViewAt);
            baseLayer.AddToClassList(AwayClass);
        }

        /// <summary>What Escape and the back buttons do: close the mission map, or else leave for the main menu.</summary>
        public void Back()
        {
            if (!TakesInput) return;

            sounds.Back();
            if (mapOpen) CloseMap();
            else Leave();
        }

        void Leave()
        {
            loading = true;
            fade.pickingMode = PickingMode.Position;
            fade.AddToClassList(FadeClass);
            root.schedule.Execute(MainMenu.Open).StartingIn(350);
        }

        void Launch(int mission)
        {
            if (Entering || !CampaignSession.TryBeginMission(map.Catalog, mission, out string scenePath)) return;

            loading = true;
            sounds.Select();
            fade.pickingMode = PickingMode.Position;
            fade.AddToClassList(FadeClass);
            root.schedule.Execute(() =>
            {
                if (PlaceScenes.Load(scenePath)) return;

                // The map is still there under the fade.
                CampaignSession.EndMission();
                StayHere(scenePath);
            }).StartingIn(350);
        }

        // A scene that can't be opened leaves the player at the base, not in the dark.
        void StayHere(string scenePath)
        {
            Debug.LogError("Squadra: the base can't open the scene \"" + scenePath + "\". Is it in the build?", this);
            loading = false;
            fade.pickingMode = PickingMode.Ignore;
            fade.RemoveFromClassList(FadeClass);
        }

        // ------------------------------------------------------------------ the mission map

        void OpenMap()
        {
            mapOpen = true;
            baseLayer.AddToClassList(HiddenClass);
            mapScreen.RemoveFromClassList(HiddenClass);
            map.Open();
            // The fade-in starts a frame later, once the screen has been laid out transparent.
            mapScreen.schedule.Execute(() =>
            {
                if (mapOpen) mapScreen.AddToClassList(ActiveScreenClass);
            }).StartingIn(20);
            MenuFocus.Soon(root, map.DefaultFocus() ?? root.Q<Button>("mapBackButton"));
        }

        void CloseMap()
        {
            mapOpen = false;
            map.Close();
            mapScreen.RemoveFromClassList(ActiveScreenClass);
            mapScreen.AddToClassList(HiddenClass);
            dim.RemoveFromClassList(DimmedClass);
            baseLayer.RemoveFromClassList(HiddenClass);
            // The map may have shown the reveal of an unlocked mission, which is no longer new then.
            for (int i = 0; i < sites.Count; i++) Report(i);
            Greet();
            ShowBase();
        }

        // Draws the camera away from a place, and brings the titles and the card back on the way. Until then they are there
        // unseen, and disabled: nothing on them can be pointed at, chosen or given the focus.
        void ShowBase()
        {
            drawingBack = true;
            baseLayer.SetEnabled(false);
            view.FlyBack();
        }

        void ShowControls()
        {
            drawingBack = false;
            baseLayer.SetEnabled(true);
            baseLayer.RemoveFromClassList(AwayClass);
            MenuFocus.Soon(root, titles[highlighted].Button);
        }

        // ------------------------------------------------------------------ opening

        void Awake()
        {
            BetweenMissions.Begin(map.Catalog);
        }

        void Start()
        {
            root = document.rootVisualElement;
            baseLayer = root.Q("baseLayer");
            sky = root.Q("baseView");
            dim = root.Q("baseDim");
            mapScreen = root.Q("mapScreen");
            fade = root.Q("fade");
            greeting = root.Q<Label>("baseGreeting");
            reports = new PlaceReports(map.Catalog, dodging);
            card = new PlaceCard(root.Q("placeCard"), () => Enter(highlighted));

            foreach (string problem in places.Problems())
                Debug.LogError("Squadra: the base's list of places: " + problem, places);

            // Before the navigation, which asks where the pointer is going as it reaches a title.
            root.RegisterCallback<PointerMoveEvent>(OnPointerMoved, TrickleDown.TrickleDown);
            navigation = new MenuNavigation(sounds) { Accepting = () => TakesInput && !HeadsForCard };
            navigation.Attach(root, root.Q("baseRoot"));
            navigation.SetKeyboard(false);
            var back = root.Q<Button>("baseBackButton");
            // Esc is the keyboard's way back, so Tab keeps to the places.
            back.tabIndex = -1;
            back.clicked += Back;
            root.Q<Button>("mapBackButton").clicked += Back;

            StandPlaces();
            Greet();
            map.Bind(mapScreen, sounds, navigation, Launch);
            sky.RegisterCallback<PointerMoveEvent>(OnPointed);
            sky.RegisterCallback<PointerDownEvent>(OnPressed);
            sky.RegisterCallback<PointerUpEvent>(OnReleased);
            sky.RegisterCallback<PointerLeaveEvent>(_ => Press(-1));

            baseLayer.RegisterCallback<NavigationMoveEvent>(OnMoved);

            if (titles.Count > 0) Arrive(BaseArrival.ConsumeReturn(), CampaignSession.ConsumeMapRequest());
            view.Advance(0f);
            root.schedule.Execute(() => fade.RemoveFromClassList(FadeClass)).StartingIn(50);
        }

        // From the main menu the base opens in its wide view, on its first place or with the mission map already up. Back
        // from a mission or a training, the camera starts at the place the player left from and draws away.
        void Arrive(string leftScene, bool onMap)
        {
            // Asked for on every way in, so that it isn't left over for a later one.
            bool saluted = CampaignSession.ConsumeSalute();
            int at = onMap || leftScene != null ? PlaceOf(leftScene) : -1;
            Light(Mathf.Max(at, 0));
            if (at < 0)
            {
                // Back from a mission or a training the lights are on already.
                waking.Begin();
                view.DrawIn();
                foreach (PlaceTitle title in titles) title.Wait();
                MenuFocus.Soon(root, titles[0].Button);
                return;
            }

            if (leftScene != null && sites[at].Place.LeadsTo == PlaceDestination.MissionMap)
            {
                squadrons.ComeHome(saluted);
                Greet(saluted);
            }

            Vector3 dock = sites[at].transform.position;
            view.StandAt(dock + sites[at].Place.ViewFrom, dock + sites[at].Place.ViewAt);
            baseLayer.AddToClassList(AwayClass);
            if (onMap)
            {
                dim.AddToClassList(DimmedClass);
                OpenMap();
                return;
            }

            ShowBase();
        }

        // The place that leads to a scene, or the one with the mission map for a mission's scene, which no place names.
        int PlaceOf(string scenePath)
        {
            int missions = -1;
            for (int i = 0; i < sites.Count; i++)
            {
                HomePlace place = sites[i].Place;
                if (place.LeadsTo == PlaceDestination.Scene && place.ScenePath == scenePath) return i;
                if (place.LeadsTo == PlaceDestination.MissionMap && missions < 0) missions = i;
            }

            return missions;
        }

        void StandPlaces()
        {
            VisualElement layer = root.Q("titles");
            foreach (HomePlace place in places.Places)
            {
                Transform dock = wheel.Find(DockPrefix + place.Dock);
                if (dock == null)
                {
                    Debug.LogError("Squadra: the base's place " + place.Id + " asks for the dock \"" + place.Dock
                        + "\", which the wheel does not have.", places);
                    continue;
                }

                int index = sites.Count;
                PlaceSite site = PlaceSite.Create(place, dock, wheel.Find(PlatformPrefix + place.Dock), style);
                sites.Add(site);
                titles.Add(new PlaceTitle(layer, place, index, () => Enter(index), () => Light(index), () => spread = false));
                nearestFirst.Add(index);
                states.Add(PlaceState.Open);
                waits.Add(0);
                Report(index);
            }

            lifts = new float[titles.Count];
            nearestFirst.Sort((a, b) => sites[a].transform.position.z.CompareTo(sites[b].transform.position.z));
            pointing = new PlacePointing(sites);
            var campaign = reports.Campaign(out int next);
            foreach (PlaceSite site in sites) site.ShowCampaign(campaign, next);
        }

        // ------------------------------------------------------------------ what the places say

        void Report(int index)
        {
            HomePlace place = sites[index].Place;
            PlaceReport report = reports.For(place);
            waits[index] = report.WaitSeconds;
            states[index] = PlaceRules.StateOf(place.Built, place.LeadsSomewhere, report);
            titles[index].Say(states[index], PlaceRules.LineFor(states[index], report));
            if (index == highlighted) ShowCard();
        }

        void ShowCard()
        {
            HomePlace place = sites[highlighted].Place;
            card.Show(place, states[highlighted], reports.For(place));
        }

        void Greet(bool saluted = false)
        {
            greeting.text = CommanderGreeting.For(reports.Standing(), saluted);
        }

        // ------------------------------------------------------------------ moving between the places with the keys

        // Taken over from the panel, whose own choice misses most of the places (PlaceMoves). It goes from the
        // highlighted place, also while the way back or Enter has the focus.
        void OnMoved(NavigationMoveEvent moved)
        {
            if (!TryWay(moved.direction, out System.Numerics.Vector2 way)) return;

            moved.StopPropagation();
            root.focusController.IgnoreEvent(moved);
            if (!TakesInput || highlighted < 0) return;

            standing.Clear();
            for (int i = 0; i < titles.Count; i++) standing.Add(new System.Numerics.Vector2(titles[i].Point.x, titles[i].Point.y));
            int next = PlaceMoves.Next(standing, highlighted, way);
            if (next != highlighted) sounds.Hover();
            titles[next].Button.Focus();
        }

        // In the panel's axes, whose y runs down. Tab and Shift+Tab arrive as moves too and are left to the panel.
        static bool TryWay(NavigationMoveEvent.Direction direction, out System.Numerics.Vector2 way)
        {
            switch (direction)
            {
                case NavigationMoveEvent.Direction.Left: way = new System.Numerics.Vector2(-1f, 0f); return true;
                case NavigationMoveEvent.Direction.Right: way = new System.Numerics.Vector2(1f, 0f); return true;
                case NavigationMoveEvent.Direction.Up: way = new System.Numerics.Vector2(0f, -1f); return true;
                case NavigationMoveEvent.Direction.Down: way = new System.Numerics.Vector2(0f, 1f); return true;
                default: way = default; return false;
            }
        }

        // ------------------------------------------------------------------ pointing at the base itself

        int PlaceAt(Vector2 panelPoint)
        {
            Rect panel = sky.layout;
            if (panel.width <= 0f || panel.height <= 0f) return -1;

            var point = new Vector3(panelPoint.x / panel.width, 1f - panelPoint.y / panel.height);
            return pointing.At(view.View.ViewportPointToRay(point));
        }

        // The panel also reports the pointer when the layout changes under it: in keyboard mode only a real move,
        // which has ended that mode by the time it arrives here, may move the highlight.
        void OnPointed(PointerMoveEvent moved)
        {
            if (!TakesInput || navigation.Keyboard) return;

            int index = PlaceAt(moved.localPosition);
            if (index != pressed) Press(-1);
            if (!HeadsForCard) PointAt(index);
        }

        void PointAt(int index)
        {
            if (index < 0) return;

            if (index != highlighted) sounds.Hover();
            Highlight(index);
        }

        void OnPressed(PointerDownEvent down)
        {
            if (!TakesInput || down.button != 0) return;

            Press(PlaceAt(down.localPosition));
        }

        void OnReleased(PointerUpEvent up)
        {
            int released = pressed;
            Press(-1);
            if (up.button == 0 && released >= 0 && PlaceAt(up.localPosition) == released) Enter(released);
        }

        void Press(int index)
        {
            if (index == pressed) return;

            if (pressed >= 0) titles[pressed].Press(false);
            pressed = index;
            if (pressed >= 0) titles[pressed].Press(true);
        }

        // ------------------------------------------------------------------ the pointer's way to the card

        // The way to the card leads over other places, which don't take the highlight meanwhile (CardAim).
        bool HeadsForCard => !mapOpen && !navigation.Keyboard && aim.HeadsFor(cardBox, Time.unscaledTimeAsDouble);

        void OnPointerMoved(PointerMoveEvent moved)
        {
            pointer = moved.position;
            aim.Moved(new System.Numerics.Vector2(pointer.x, pointer.y), Time.unscaledTimeAsDouble);
        }

        // Once it no longer heads there, it means what it has come to lie on.
        void NoticeAim()
        {
            bool before = aiming;
            aiming = HeadsForCard;
            if (!before || aiming || !TakesInput || mapOpen || navigation.Keyboard) return;

            VisualElement under = root.panel.Pick(pointer);
            if (under == sky)
            {
                PointAt(PlaceAt(pointer));
                return;
            }

            for (; under != null; under = under.parent)
            {
                if (!under.canGrabFocus) continue;

                if (under != root.focusController.focusedElement) sounds.Hover();
                under.Focus();
                return;
            }
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (root == null) return;

            navigation.NoticeKeys();
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Back();

            // A press beside every control can leave nothing with the focus; the arrow keys then need it back.
            if (TakesInput && !mapOpen && highlighted >= 0 && root.focusController.focusedElement == null)
                titles[highlighted].Button.Focus();
            NoticeAim();

            for (int i = 0; i < sites.Count; i++)
                if (reports.WaitSeconds(sites[i].Place) != waits[i]) Report(i);
        }

        void LateUpdate()
        {
            if (root == null) return;

            float step = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            view.Advance(step);
            for (int i = 0; i < sites.Count; i++) sites[i].Advance(step);
            ShowTitles();
            StandTitles();
            if (entering >= 0) FlyIn();
            if (drawingBack && view.Flown <= ClearFrom) ShowControls();
        }

        // Each title comes up with the lights of its place, so the eye follows the waking from Command outward. Without a
        // waking every place counts as lit.
        void ShowTitles()
        {
            if (BaseWaking.Seconds < TitlesFrom) return;

            for (int i = 0; i < titles.Count; i++)
                if (BaseWaking.LitAt(sites[i].transform.position) > 0f) titles[i].Appear();
        }

        void StandTitles()
        {
            Rect panel = sky.layout;
            if (mapOpen || float.IsNaN(panel.width) || panel.width <= 0f) return;

            if (spreadOver != panel.size)
            {
                spreadOver = panel.size;
                cardBox = default;
                spread = false;
            }

            if (card.Grown(ref cardBox)) spread = false;
            if (!spread) SpreadTitles(panel.size);
            for (int i = 0; i < sites.Count; i++)
            {
                Vector3 seen = view.View.WorldToViewportPoint(sites[i].transform.position + sites[i].Place.TitlePoint);
                titles[i].StandAt(new Vector2(seen.x * panel.width, (1f - seen.y) * panel.height), panel.size);
            }
        }

        // Lifts the titles off one another and off the card. Worked out for the wide view at rest, the only one they are seen
        // in, so that none jumps as the camera sways.
        void SpreadTitles(Vector2 panel)
        {
            boxes.Clear();
            foreach (int index in nearestFirst)
            {
                Vector2 seen = view.InWideView(sites[index].transform.position + sites[index].Place.TitlePoint);
                var point = new Vector2(seen.x * panel.x, (1f - seen.y) * panel.y);
                if (!titles[index].TryBox(point, panel, out TitleBox box)) return;

                boxes.Add(box);
            }

            TitleSpread.Lift(boxes, cardBox, TitleGap, lifts);
            for (int i = 0; i < lifts.Length; i++) titles[nearestFirst[i]].Lift(lifts[i]);
            spread = true;
        }

        void FlyIn()
        {
            HomePlace place = sites[entering].Place;
            bool scene = place.LeadsTo == PlaceDestination.Scene;
            if (view.Flown >= FadeFrom)
            {
                if (!scene)
                {
                    dim.AddToClassList(DimmedClass);
                }
                else if (fade.pickingMode != PickingMode.Position)
                {
                    fade.pickingMode = PickingMode.Position;
                    fade.AddToClassList(FadeClass);
                }
            }

            if (!view.AtPlace) return;

            entering = -1;
            if (!scene)
            {
                OpenMap();
                return;
            }

            loading = PlaceScenes.Load(place.ScenePath);
            if (loading) return;

            StayHere(place.ScenePath);
            ShowBase();
        }
    }
}
