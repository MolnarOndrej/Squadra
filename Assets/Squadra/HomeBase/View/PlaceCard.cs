using System;
using Squadra.HomeBase;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The card at the edge of the screen about the highlighted place: its name, what it is for, one sentence about it,
    /// its state, and the Enter button, locked while the place can't be entered.
    /// </summary>
    sealed class PlaceCard
    {
        const string HiddenClass = "hidden";

        readonly VisualElement stripe;
        readonly Label name;
        readonly Label purpose;
        readonly Label sentence;
        readonly Label line;
        readonly Button enter;

        public PlaceCard(VisualElement card, Action onEnter)
        {
            stripe = card.Q("placeStripe");
            name = card.Q<Label>("placeName");
            purpose = card.Q<Label>("placePurpose");
            sentence = card.Q<Label>("placeSentence");
            line = card.Q<Label>("placeLine");
            enter = card.Q<Button>("enterButton");
            // The keyboard enters a place from its title, so the arrow keys pass the button over.
            enter.tabIndex = -1;
            enter.clicked += onEnter;
        }

        public void Show(HomePlace place, PlaceState state, string text)
        {
            stripe.style.backgroundColor = place.Color;
            name.text = place.Name;
            purpose.text = place.Purpose;
            purpose.style.color = place.Color;
            sentence.text = place.Sentence;
            line.text = text;
            line.EnableInClassList(HiddenClass, string.IsNullOrEmpty(text));
            enter.SetEnabled(PlaceRules.CanEnter(state));
        }
    }
}
