using System;
using Squadra.Menus;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Squadra
{
    /// <summary>
    /// Repeats slider navigation on real time. Unity's built-in input repeat uses game time, which
    /// stops in a paused run. Each step still goes through the slider's ordinary navigation handler.
    /// </summary>
    sealed class SliderKeyNavigation
    {
        readonly Slider slider;
        readonly Action repeatEnded;
        readonly InputAction navigate;
        readonly SliderKeyRepeat repeat = new SliderKeyRepeat();
        readonly IVisualElementScheduledItem scheduled;
        Keyboard keyboard;
        NavigationMoveEvent replayedMove;

        public SliderKeyNavigation(Slider slider, Action repeatEnded)
        {
            this.slider = slider;
            this.repeatEnded = repeatEnded;
            navigate = InputSystem.actions?.FindAction("UI/Navigate");
            scheduled = slider.schedule.Execute(Repeat).Every(0);
            scheduled.Pause();
            slider.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
            slider.RegisterCallback<FocusOutEvent>(_ => Stop());
            slider.RegisterCallback<DetachFromPanelEvent>(_ => Stop());
            slider.RegisterCallback<PointerDownEvent>(_ => Stop(), TrickleDown.TrickleDown);
        }

        public bool IsReplaying => replayedMove != null;

        void OnMove(NavigationMoveEvent move)
        {
            if (move == replayedMove || navigate?.activeControl?.device is not Keyboard device) return;
            int direction = move.direction switch
            {
                NavigationMoveEvent.Direction.Left => -1,
                NavigationMoveEvent.Direction.Right => 1,
                _ => 0,
            };
            if (direction == 0 || direction != HeldDirection()) return;

            if (keyboard != device || navigate.WasPressedThisFrame()) repeat.Stop();
            if (repeat.Begin(direction, Time.unscaledTimeAsDouble))
            {
                keyboard = device;
                scheduled.Resume();
                return;
            }

            move.StopImmediatePropagation();
            slider.focusController?.IgnoreEvent(move);
        }

        void Repeat()
        {
            var focused = slider.focusController?.focusedElement as VisualElement;
            if (focused == null || (focused != slider && !slider.Contains(focused)) || !slider.canGrabFocus ||
                navigate.activeControl?.device != keyboard)
            {
                Stop();
                return;
            }

            if (repeat.ShouldRepeat(HeldDirection(), Time.unscaledTimeAsDouble))
            {
                bool canStep = repeat.Direction < 0 ? slider.value > slider.lowValue : slider.value < slider.highValue;
                if (canStep) SendMove(focused);
            }
            if (repeat.Direction == 0) Stop();
        }

        int HeldDirection()
        {
            Vector2 move = navigate.ReadValue<Vector2>();
            return Mathf.Abs(move.x) > Mathf.Abs(move.y) ? (move.x < 0f ? -1 : 1) : 0;
        }

        void SendMove(VisualElement target)
        {
            var direction = repeat.Direction < 0 ? NavigationMoveEvent.Direction.Left : NavigationMoveEvent.Direction.Right;
            var modifiers = keyboard.shiftKey.isPressed ? EventModifiers.Shift : EventModifiers.None;
            using var move = NavigationMoveEvent.GetPooled(direction, modifiers);
            move.target = target;
            replayedMove = move;
            try { target.SendEvent(move); }
            finally { replayedMove = null; }
        }

        void Stop()
        {
            bool wasHeld = keyboard != null;
            repeat.Stop();
            scheduled.Pause();
            keyboard = null;
            if (wasHeld) repeatEnded();
        }
    }
}
