using System;
using Squadra.HomeBase;
using UnityEngine;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// The card at the edge of the screen about the highlighted place: its emblem and name, what it is for, one sentence
    /// about it, its state, and the Enter button, locked while the place can't be entered. Its words and its emblem fade in
    /// as it turns to another place; its button changes at once, since the pointer may be on it.
    /// </summary>
    sealed class PlaceCard
    {
        const string HiddenClass = "hidden";
        const string TurningClass = "place-card--turning";
        const string NewClass = "place-card--new";

        // How much of the place's color the tile behind its emblem takes.
        const float TileTint = 0.13f;

        // The words have to be laid out faint once before they can ease in.
        const long TurnMilliseconds = 16;

        readonly VisualElement card;
        readonly VisualElement tile;
        readonly PlaceSign emblem;
        readonly VisualElement divider;
        readonly Label name;
        readonly Label purpose;
        readonly Label sentence;
        readonly Label line;
        readonly Button enter;
        readonly IVisualElementScheduledItem easeIn;
        HomePlace shown;

        public PlaceCard(VisualElement card, Action onEnter)
        {
            this.card = card;
            tile = card.Q("placeTile");
            emblem = card.Q<PlaceSign>("placeEmblem");
            divider = card.Q("placeDivider");
            name = card.Q<Label>("placeName");
            purpose = card.Q<Label>("placePurpose");
            sentence = card.Q<Label>("placeSentence");
            line = card.Q<Label>("placeLine");
            enter = card.Q<Button>("enterButton");
            // The keyboard enters a place from its title, so the arrow keys pass the button over.
            enter.tabIndex = -1;
            enter.clicked += onEnter;
            easeIn = card.schedule.Execute(() => card.RemoveFromClassList(TurningClass));
            easeIn.Pause();
        }

        /// <summary>
        /// Keeps the room the card takes, in units of the panel, at the largest it has had: its height follows its words, and
        /// what keeps clear of it is not to move with every place it is about. True when that has grown.
        /// </summary>
        public bool Grown(ref TitleBox room)
        {
            Rect now = card.layout;
            if (float.IsNaN(now.width) || now.width <= 0f) return false;
            if (room.Right > room.Left && now.xMin >= room.Left && now.yMin >= room.Top && now.xMax <= room.Right && now.yMax <= room.Bottom)
                return false;

            room = room.Right <= room.Left ? new TitleBox(now.xMin, now.yMin, now.xMax, now.yMax)
                : new TitleBox(Mathf.Min(room.Left, now.xMin), Mathf.Min(room.Top, now.yMin), Mathf.Max(room.Right, now.xMax), Mathf.Max(room.Bottom, now.yMax));
            return true;
        }

        public void Show(HomePlace place, PlaceState state, PlaceReport report)
        {
            // A wait counting down changes the line every second, which is no turn to another place.
            if (shown != null && shown != place)
            {
                card.AddToClassList(TurningClass);
                easeIn.ExecuteLater(TurnMilliseconds);
            }

            shown = place;
            tile.style.backgroundColor = new Color(place.Color.r, place.Color.g, place.Color.b, TileTint);
            tile.style.display = place.Emblem == PlaceSignKind.None ? DisplayStyle.None : DisplayStyle.Flex;
            emblem.Kind = place.Emblem;
            emblem.style.color = place.Color;
            divider.style.backgroundColor = place.Color;
            name.text = place.Name;
            purpose.text = PlaceCardWording.Purpose(place.Purpose, state);
            purpose.style.color = place.Color;
            sentence.text = place.Sentence;
            string text = PlaceCardWording.Line(state, report);
            line.text = text;
            line.EnableInClassList(HiddenClass, string.IsNullOrEmpty(text));
            card.EnableInClassList(NewClass, state == PlaceState.New);
            enter.text = PlaceCardWording.Button(state);
            enter.SetEnabled(PlaceRules.CanEnter(state));
        }
    }
}
