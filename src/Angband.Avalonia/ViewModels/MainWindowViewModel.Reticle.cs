using Angband.Core.Geometry;
using Angband.Input;

namespace Angband.Avalonia.ViewModels;

// AVABand's own: aiming with the gamepad's right stick. With a monster in view, a flick of the stick puts
// a reticle on the one that way (target mode's cursor, the line of fire drawn to it); more flicks jump
// from monster to monster, and holding the stick moves it square by square. Fire, cast, throw, aim, zap
// or activate then go where the reticle is (as the map menu's "Fire on" does), A makes it the target and
// B puts it away. At a "Direction?" for a spell or a device the stick aims the same way, A answering
// toward the reticle. With nothing to aim at, the stick looks around the map as before.
public sealed partial class MainWindowViewModel
{
    /// <summary>How long the stick is held on one way before the reticle leaves the monsters and moves square by square.</summary>
    public static readonly TimeSpan ReticleHoldDelay = TimeSpan.FromMilliseconds(330);

    /// <summary>The cursor was brought up by the right stick (its buttons aim, as its hints say).</summary>
    private bool _reticle;

    /// <summary>The reticle is answering a direction prompt: A answers it toward the reticle.</summary>
    private bool _reticleAnswers;

    /// <summary>The cursor is the right stick's reticle.</summary>
    public bool IsAimingReticle => IsLooking && _reticle;

    /// <summary>Commands that go where the reticle is, rather than ending it.</summary>
    private static bool AimsAtReticle(InputAction action) => action is InputAction.Fire or InputAction.FireNearest
        or InputAction.Throw or InputAction.Cast or InputAction.AimWand or InputAction.ZapRod or InputAction.Activate;

    /// <summary>The right stick pushed (from the gamepad): aim, or look around.</summary>
    public void RightStick(StickPush push)
    {
        if (push.Direction == Direction.Here) return;
        if (IsWheelOpen)
        {
            PointWheel(push.Direction);
            return;
        }
        if (IsPeeking)
        {
            Peek(push.Direction);
            return;
        }
        if (IsLooking)
        {
            StepReticle(push);
            return;
        }
        if (push.Initial && ReticleCanStart(out var answering))
        {
            StartReticle(push, answering);
            return;
        }
        if (IsAtCommandPrompt && !IsShowingTitle) Peek(push.Direction);
    }

    /// <summary>The right stick let go: looking around ends (a reticle stays until used or put away).</summary>
    public void RightStickReleased() => EndPeek();

    /// <summary>
    /// The stick aims at a "Direction?" for a spell or a device, or at the command prompt when there is
    /// a monster to shoot at.
    /// </summary>
    private bool ReticleCanStart(out bool answering)
    {
        answering = false;
        if (IsShowingTitle || _game.Player.IsDead || IsPrompting || IsConfirming || IsInStore || IsShowingList) return false;
        if (PendingSpellDirection is not null || _pendingDirection == DirectionFor.Device)
        {
            answering = true;
            return true;
        }
        return IsAtCommandPrompt && _game.TargetableMonsters().Any();
    }

    private void StartReticle(StickPush push, bool answering)
    {
        EnterCursor(CursorMode.Target);
        _reticle = true;
        _reticleAnswers = answering;
        // The monster the flick points at; failing that, the nearest (the cursor already starts there).
        if (ReticleSnap.Next(_game.Player.Position, _cursorSpots, push.X, push.Y) is { } spot) JumpCursorTo(spot);
        else ShowCursor();
    }

    /// <summary>A flick jumps to the next spot that way (or a square, with none); a held stick moves square by square.</summary>
    private void StepReticle(StickPush push)
    {
        if (push.Initial)
        {
            if (ReticleSnap.Next(_cursor, _cursorSpots, push.X, push.Y) is { } spot) JumpCursorTo(spot);
            else MoveCursor(push.Direction);
        }
        else if (push.Held >= ReticleHoldDelay) MoveCursor(push.Direction);
    }

    private void JumpCursorTo(Loc spot)
    {
        _cursorFree = false;
        _cursorIndex = Math.Max(0, _cursorSpots.IndexOf(spot));
        _cursor = spot;
        ShowCursor();
    }

    /// <summary>The reticle's own buttons (from <see cref="HandleLookAction"/>); true if the action was used.</summary>
    private bool HandleReticleAction(InputAction action)
    {
        if (!_reticle) return false;
        if (_reticleAnswers)
        {
            switch (action)
            {
                case InputAction.Confirm or InputAction.Hold:
                    // Aim there, then answer the waiting "Direction?" toward it (as A does with a target).
                    TargetUnderCursor();
                    HandleAction(InputAction.Confirm);
                    return true;
                case InputAction.Cancel:
                    StopLooking();
                    LastMessage = "Direction?";
                    return true;
            }
            return false;
        }
        if (!AimsAtReticle(action)) return false;
        var at = _cursor;
        StopLooking();
        AimAt(at, action == InputAction.FireNearest ? InputAction.Fire : action);
        return true;
    }

    /// <summary>The reticle's hints, with the buttons the player has bound.</summary>
    private string ReticleHints()
    {
        var parts = new List<string>();
        void Add(InputAction action, string what)
        {
            if (Bindings.ButtonsFor(action).FirstOrDefault(b => !b.Contains('+')) is { } button) parts.Add($"[{PadButtonName(button)}] {what}");
        }
        if (_reticleAnswers)
        {
            Add(InputAction.Confirm, "aim here");
            Add(InputAction.Cancel, "back");
        }
        else
        {
            Add(InputAction.Fire, "fire");
            Add(InputAction.Cast, "cast");
            Add(InputAction.Throw, "throw");
            Add(InputAction.Confirm, "target");
            if (LookedAt is not null) Add(InputAction.Read, "recall");
            Add(InputAction.Cancel, "done");
        }
        return "[right stick] aim, " + string.Join(", ", parts);
    }

    /// <summary>A controller button's short name, as printed on an Xbox-style pad.</summary>
    public static string PadButtonName(string button) => button switch
    {
        "LeftShoulder" => "LB",
        "RightShoulder" => "RB",
        "LeftTrigger" => "LT",
        "RightTrigger" => "RT",
        "LeftStick" => "LS",
        "RightStick" => "RS",
        "DPadUp" => "D-pad up",
        "DPadDown" => "D-pad down",
        "DPadLeft" => "D-pad left",
        "DPadRight" => "D-pad right",
        _ => button,
    };
}
