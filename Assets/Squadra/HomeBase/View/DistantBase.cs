using System.Collections.Generic;
using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// The base in a scene set near it: every place stands on the wheel as the list has it, finished or under construction,
    /// and Command shows how far the campaign has got. It is there to be looked at only, so nothing on it lights up or says
    /// its name. Its work goes on in real time, as it does while the player is at the base.
    /// </summary>
    public sealed class DistantBase : MonoBehaviour
    {
        // The longest step a frame counts as, as at the base itself.
        const float LongestStep = 0.05f;

        [SerializeField] HomePlaces places;
        [Tooltip("The rings, spokes, platforms and docks the places stand on.")]
        [SerializeField] Transform wheel;
        [Tooltip("How the places are lit, as at the base itself.")]
        [SerializeField] PlaceSiteStyle style;
        [Tooltip("The campaign shown above Command.")]
        [SerializeField] MissionCatalog missions;

        readonly List<PlaceSite> sites = new List<PlaceSite>();

        void Start()
        {
            if (places == null || wheel == null || style == null || missions == null)
            {
                Debug.LogError("Squadra: the base in the distance lacks its list of places, its wheel, their style or the missions. "
                    + "Run the scene's builder.", this);
                enabled = false;
                return;
            }

            PlaceSite.StandAll(places, wheel, style, sites);
            var campaign = new PlaceReports(missions, null).Campaign(out int next);
            foreach (PlaceSite site in sites) site.ShowCampaign(campaign, next);
            // The Dart practicing at the Evasion Field is the player's own, which the scene flies.
            foreach (ShowerDart practicing in wheel.GetComponentsInChildren<ShowerDart>()) practicing.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
            for (int i = 0; i < sites.Count; i++) sites[i].Advance(step);
        }
    }
}
