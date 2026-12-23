using System.Collections.Generic;
using Squadra.Campaign;
using Squadra.DodgePractice;
using Squadra.HomeBase;
using Squadra.Preparation;

namespace Squadra
{
    /// <summary>
    /// Asks the rest of the game what each place of the base has to say: the campaign for the place that leads to the
    /// missions, a training's session for a training's place. Reads only; changes nothing in either.
    /// </summary>
    public sealed class PlaceReports
    {
        readonly MissionCatalog missions;
        readonly DodgePracticeTuning dodging;

        public PlaceReports(MissionCatalog missions, DodgePracticeTuning dodging)
        {
            this.missions = missions;
            this.dodging = dodging;
        }

        /// <summary>The whole seconds a place stays closed, or 0. Cheap enough to ask every frame.</summary>
        public int WaitSeconds(HomePlace place)
        {
            return place.Training == PlaceTraining.DodgePractice ? DodgeSession.Grounding.SecondsLeft(TrainingClock.Now) : 0;
        }

        /// <summary>All a place has to say. Makes new texts, so ask only when something may have changed.</summary>
        public PlaceReport For(HomePlace place)
        {
            if (place.LeadsTo == PlaceDestination.MissionMap && missions != null) return Missions();
            if (place.Training == PlaceTraining.DodgePractice && dodging != null)
                return PlaceReport.ForTraining(DodgeSession.ProgressWith(dodging.ToRules().XpPerLevel).Level, WaitSeconds(place));
            return default;
        }

        /// <summary>How every mission of the campaign stands, in their order.</summary>
        public IReadOnlyList<MissionState> Campaign()
        {
            MissionSlot[] slots = missions != null ? missions.ToSlots() : System.Array.Empty<MissionSlot>();
            var states = new MissionState[slots.Length];
            for (int i = 0; i < states.Length; i++) states[i] = CampaignRules.StateOf(slots, CampaignSession.Progress, i);
            return states;
        }

        PlaceReport Missions()
        {
            MissionSlot[] slots = missions.ToSlots();
            int next = CampaignRules.NextMission(slots, CampaignSession.Progress);
            string name = null;
            if (next >= 0 && MissionLibrary.TryGet(slots[next].Id, out PreparedMission mission)) name = mission.Name;
            return PlaceReport.ForMissions(name, CampaignRules.FirstPendingReveal(slots, CampaignSession.Progress) >= 0);
        }
    }
}
