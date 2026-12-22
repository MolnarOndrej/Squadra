using UnityEngine;

namespace Squadra
{
    /// <summary>
    /// How practice ends once the Dart's shield is gone, in the drill's own time so it holds still under the pause
    /// menu: a moment of quiet as the shield blows away, the order to abort, spoken and shown on screen, and the Dart
    /// flying away before anything can harm it. The order is one of several, a different one each time. A player who quits
    /// sees only the Dart flying away, at once (<see cref="LeaveNow"/>). It is told when to begin and moved on every frame,
    /// and says when the Dart is gone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DodgeEnding : MonoBehaviour
    {
        [Tooltip("Seconds of quiet after the shield breaks, before the order comes.")]
        [SerializeField] float pauseSeconds = 1f;
        [Tooltip("The orders to abort. Each ending takes another one, and none comes again before all have been heard.")]
        [SerializeField] SpokenLine[] orders = System.Array.Empty<SpokenLine>();
        [Tooltip("Seconds the order stays up when it has no recording to follow.")]
        [SerializeField] float silentOrderSeconds = 2.5f;
        [Tooltip("Seconds from the order's last word to the Dart leaving.")]
        [SerializeField] float answerSeconds = 0.15f;
        [Tooltip("Seconds the Dart is watched flying away.")]
        [SerializeField] float leavingSeconds = 1.9f;

        DodgeStage stage;
        DodgeHud hud;
        DodgeSounds sounds;
        float age;
        float leaveAt;
        bool ordered;
        bool left;
        AudioClip spoken;

        /// <summary>True from the moment the shield broke, or the player quit.</summary>
        public bool Begun { get; private set; }

        /// <summary>True once the Dart is gone.</summary>
        public bool Finished { get; private set; }

        /// <summary>The shield has broken: the ending begins, on the given stage, display and sounds.</summary>
        public void Begin(DodgeStage shownOn, DodgeHud display, DodgeSounds heardThrough)
        {
            if (Begun) return;

            stage = shownOn;
            hud = display;
            sounds = heardThrough;
            Begun = true;
        }

        /// <summary>
        /// The player quits: the Dart flies away at once, without the quiet and the order, or with what was left of them
        /// broken off. Returns how many seconds it is still watched.
        /// </summary>
        public float LeaveNow(DodgeStage shownOn, DodgeHud display, DodgeSounds heardThrough)
        {
            Begin(shownOn, display, heardThrough);
            if (!left)
            {
                ordered = true;
                sounds.StopSaying(spoken);
                Leave();
            }

            return Mathf.Max(0f, leaveAt + leavingSeconds - age);
        }

        void Leave()
        {
            left = true;
            leaveAt = age;
            stage.Leave();
            sounds.Leaving();
            hud.HideOrder();
        }

        /// <summary>Moves the ending on by <paramref name="deltaTime"/> of the drill's time.</summary>
        public void Advance(float deltaTime)
        {
            if (!Begun || Finished) return;

            age += deltaTime;
            if (!ordered && age >= pauseSeconds)
            {
                ordered = true;
                float lasts = 0f;
                if (DodgeSession.TryTakeOrder(orders, out SpokenLine order))
                {
                    spoken = order.Recording;
                    lasts = sounds.Say(spoken);
                    hud.ShowOrder(order.Words);
                }

                leaveAt = age + (lasts > 0f ? lasts : silentOrderSeconds) + answerSeconds;
            }

            if (ordered && !left && age >= leaveAt) Leave();
            if (left && age >= leaveAt + leavingSeconds) Finished = true;
        }
    }
}
