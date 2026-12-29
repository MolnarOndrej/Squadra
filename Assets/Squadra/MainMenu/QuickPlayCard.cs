using System;
using Squadra.Campaign;
using Squadra.Preparation;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The main menu's quick-play card: the mission the campaign offers next (<see cref="CampaignRules.QuickPlayMission"/>),
    /// with its place in the campaign, its name and a small map of its worlds. Play mission starts it as choosing
    /// it on the mission map does; Mission map opens the map. The card is hidden while nothing is offered.
    /// </summary>
    public sealed class QuickPlayCard
    {
        const string HiddenClass = "hidden";

        readonly VisualElement card;
        readonly Label place;
        readonly Label missionName;
        readonly QuickPlayMap map;
        int offered = -1;

        /// <param name="onPlay">Gets the catalog index of the offered mission.</param>
        public QuickPlayCard(VisualElement screen, Action<int> onPlay, Action onOpenMap)
        {
            card = screen.Q("quickPlayCard");
            place = screen.Q<Label>("quickPlayPlace");
            missionName = screen.Q<Label>("quickPlayName");
            map = screen.Q<QuickPlayMap>("quickPlayMap");
            PlayButton = screen.Q<Button>("playMissionButton");
            MapButton = screen.Q<Button>("missionMapButton");

            PlayButton.clicked += () =>
            {
                if (offered >= 0) onPlay(offered);
            };
            MapButton.clicked += onOpenMap;
        }

        public Button PlayButton { get; }
        public Button MapButton { get; }

        /// <summary>The catalog index of the offered mission, or -1 while the card is hidden.</summary>
        public int Offered => offered;

        /// <summary>Asks the campaign what to offer and shows it, or hides the card when nothing is offered.</summary>
        public void Refresh(MissionCatalog catalog)
        {
            MissionSlot[] missions = catalog != null ? catalog.ToSlots() : Array.Empty<MissionSlot>();
            offered = CampaignRules.QuickPlayMission(missions, CampaignSession.Progress);
            PreparedMission mission = null;
            if (offered >= 0 && !MissionLibrary.TryGet(missions[offered].Id, out mission)) offered = -1;

            card.EnableInClassList(HiddenClass, offered < 0);
            if (offered < 0) return;

            place.text = "Campaign · " + CampaignRules.LabelFor(offered);
            missionName.text = mission.Name;
            map.Show(mission);
        }
    }
}
