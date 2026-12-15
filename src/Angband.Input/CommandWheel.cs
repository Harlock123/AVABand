using Angband.Core.Geometry;

namespace Angband.Input;

/// <summary>
/// One slice of the command wheel: a command, or (with <see cref="Ring"/>) a group that opens a ring
/// of its own. Up to eight slices a ring, the first at the top and the rest clockwise.
/// </summary>
public sealed record WheelSlice(string Label, InputAction Action = InputAction.None, IReadOnlyList<WheelSlice>? Ring = null)
{
    public bool IsGroup => Ring is not null;

    /// <summary>A gap in a ring: no command there (a ring laid out with commands only some ways).</summary>
    public bool IsEmpty => Ring is null && Action == InputAction.None;

    /// <summary>A gap, for a way of a ring with nothing on it.</summary>
    public static readonly WheelSlice Empty = new("");
}

/// <summary>
/// AVABand's own: the gamepad's command wheel. Eight groups round a ring, each opening a ring of up to
/// eight commands, so every command is a push of a stick and a press away. The slice the stick (or the
/// D-pad) points at is highlighted; choosing a group opens its ring, choosing a command gives it back;
/// going back from a ring returns to the groups. Pure logic, so it is testable without a controller;
/// the window draws it and runs what it gives back.
/// </summary>
public sealed class CommandWheel(IReadOnlyList<WheelSlice> groups)
{
    /// <summary>Slices a ring can hold: one per direction of a stick.</summary>
    public const int SlicesPerRing = 8;

    public IReadOnlyList<WheelSlice> Groups { get; } = groups;

    /// <summary>Whether the wheel is up.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>The group whose ring is showing, or null for the ring of groups.</summary>
    public WheelSlice? OpenGroup { get; private set; }

    /// <summary>The slices showing now.</summary>
    public IReadOnlyList<WheelSlice> Slices => OpenGroup?.Ring ?? Groups;

    /// <summary>The slice pointed at (an index into <see cref="Slices"/>), or null with none.</summary>
    public int? Highlighted { get; private set; }

    /// <summary>The slice pointed at, if any.</summary>
    public WheelSlice? HighlightedSlice => Highlighted is { } i ? Slices[i] : null;

    /// <summary>Which group's ring was open last, and the slice chosen in it, so the wheel opens on them again.</summary>
    private WheelSlice? _lastGroup;
    private readonly Dictionary<string, int> _lastInGroup = new(StringComparer.Ordinal);

    public void Open()
    {
        IsOpen = true;
        OpenGroup = null;
        Highlighted = _lastGroup is { } g ? IndexOf(Groups, g) : null;
    }

    public void Close()
    {
        IsOpen = false;
        OpenGroup = null;
        Highlighted = null;
    }

    /// <summary>Points at the slice that way (north is the first, then clockwise); a way with no slice points at none.</summary>
    public void Point(Direction direction)
    {
        if (!IsOpen || SliceIndex(direction) is not { } i) return;
        Highlighted = i < Slices.Count && !Slices[i].IsEmpty ? i : null;
    }

    /// <summary>
    /// Chooses the highlighted slice: a group opens its ring (and null comes back); a command closes the
    /// wheel and comes back to be run. With nothing highlighted, nothing happens.
    /// </summary>
    public InputAction? Choose()
    {
        if (!IsOpen || HighlightedSlice is not { } slice) return null;
        if (slice.IsGroup)
        {
            OpenGroup = slice;
            _lastGroup = slice;
            Highlighted = _lastInGroup.TryGetValue(slice.Label, out var last) && last < slice.Ring!.Count ? last : null;
            return null;
        }
        if (OpenGroup is { } group && Highlighted is { } at) _lastInGroup[group.Label] = at;
        var action = slice.Action;
        Close();
        return action;
    }

    /// <summary>Back: from a group's ring to the groups, from the groups closed. True if the wheel is still open.</summary>
    public bool Back()
    {
        if (!IsOpen) return false;
        if (OpenGroup is { } group)
        {
            OpenGroup = null;
            Highlighted = IndexOf(Groups, group);
            return true;
        }
        Close();
        return false;
    }

    /// <summary>The slice a direction points at: north 0, north-east 1, ... north-west 7.</summary>
    public static int? SliceIndex(Direction direction)
    {
        var (dx, dy) = (direction.Offset().X, direction.Offset().Y);
        return (dx, dy) switch
        {
            (0, -1) => 0, (1, -1) => 1, (1, 0) => 2, (1, 1) => 3,
            (0, 1) => 4, (-1, 1) => 5, (-1, 0) => 6, (-1, -1) => 7,
            _ => null,
        };
    }

    private static int? IndexOf(IReadOnlyList<WheelSlice> slices, WheelSlice slice)
    {
        for (var i = 0; i < slices.Count; i++)
            if (ReferenceEquals(slices[i], slice) || slices[i] == slice) return i;
        return null;
    }

    /// <summary>The wheel as it comes: eight groups clockwise from the top, the commands of each.</summary>
    public static IReadOnlyList<WheelSlice> DefaultLayout() =>
    [
        Group("Use",
            ("Quaff", InputAction.Quaff), ("Read", InputAction.Read), ("Eat", InputAction.Eat), ("Aim wand", InputAction.AimWand),
            ("Use staff", InputAction.UseStaff), ("Zap rod", InputAction.ZapRod), ("Activate", InputAction.Activate), ("Use any", InputAction.UseItem)),
        Group("Combat",
            ("Fire", InputAction.Fire), ("Fire nearest", InputAction.FireNearest), ("Throw", InputAction.Throw), ("Target", InputAction.Target),
            ("Target nearest", InputAction.TargetClosest), ("Look", InputAction.Look), ("Repeat", InputAction.RepeatCommand), ("Steal", InputAction.Steal)),
        Group("Magic",
            ("Cast", InputAction.Cast), ("Study", InputAction.Study), ("Browse", InputAction.Browse), ("Hireling: follow", InputAction.HirelingFollow),
            ("Hireling: hold", InputAction.HirelingHold), ("Hireling: attack", InputAction.HirelingAttack)),
        Group("Gear",
            ("Wield", InputAction.Wield), ("Take off", InputAction.TakeOff), ("Drop", InputAction.Drop), ("Pick up", InputAction.Pickup),
            ("Inventory", InputAction.Inventory), ("Equipment", InputAction.Equipment), ("Inscribe", InputAction.Inscribe), ("Refuel", InputAction.Refuel)),
        Group("Explore",
            ("Explore", InputAction.Explore), ("Search", InputAction.Search), ("Rest", InputAction.Rest), ("Open", InputAction.Open),
            ("Close", InputAction.Close), ("Tunnel", InputAction.Tunnel), ("Disarm", InputAction.Disarm), ("Walk onto trap", InputAction.WalkIntoTrap)),
        Group("Travel",
            ("Stairs down", InputAction.StairsDown), ("Stairs up", InputAction.StairsUp), ("Run", InputAction.Run), ("Level map", InputAction.OverviewMap),
            ("Locate", InputAction.Locate), ("Centre map", InputAction.CenterMap), ("Trail", InputAction.ShowTrail), ("Enter store", InputAction.EnterStore)),
        Group("Info",
            ("Character", InputAction.CharacterSheet), ("Monsters", InputAction.MonsterList), ("Objects", InputAction.ObjectList), ("Messages", InputAction.MessageHistory),
            ("Knowledge", InputAction.MonsterKnowledge), ("Quest log", InputAction.QuestLog), ("Feeling", InputAction.Feeling), ("Ignore", InputAction.Ignore)),
        Group("Game",
            ("Save", InputAction.SaveGame), ("Options", InputAction.Options), ("Settings", InputAction.OpenSettings), ("Help", InputAction.Help),
            ("Commands", InputAction.ShowCommands), ("Note", InputAction.TakeNote), ("Tiles / ASCII", InputAction.ToggleTiles), ("Save and quit", InputAction.SaveAndQuit)),
    ];

    /// <summary>The short name a command has on the wheel as it comes, or its name in the command list.</summary>
    public static string LabelFor(InputAction action) =>
        DefaultLayout().SelectMany(g => g.Ring ?? []).FirstOrDefault(s => s.Action == action)?.Label ?? action.Label();

    /// <summary>
    /// A layout with one way of one group's ring given another command (<see cref="InputAction.None"/>
    /// leaves a gap); the ring grows to reach that way, and gaps at its end are dropped.
    /// </summary>
    public static IReadOnlyList<WheelSlice> WithCommand(IReadOnlyList<WheelSlice> layout, int group, int way, InputAction action)
    {
        var ring = (layout[group].Ring ?? []).ToList();
        while (ring.Count <= way) ring.Add(WheelSlice.Empty);
        ring[way] = action == InputAction.None ? WheelSlice.Empty : new WheelSlice(LabelFor(action), action);
        while (ring.Count > 0 && ring[^1].IsEmpty) ring.RemoveAt(ring.Count - 1);
        return Replace(layout, group, layout[group] with { Ring = ring });
    }

    /// <summary>A layout with a group renamed (a blank name keeps the old one).</summary>
    public static IReadOnlyList<WheelSlice> WithGroupName(IReadOnlyList<WheelSlice> layout, int group, string name) =>
        string.IsNullOrWhiteSpace(name) ? layout : Replace(layout, group, layout[group] with { Label = name.Trim() });

    private static IReadOnlyList<WheelSlice> Replace(IReadOnlyList<WheelSlice> layout, int at, WheelSlice slice) =>
        [.. layout.Select((s, i) => i == at ? slice : s)];

    private static WheelSlice Group(string label, params (string Label, InputAction Action)[] commands) =>
        new(label, Ring: [.. commands.Select(c => new WheelSlice(c.Label, c.Action))]);
}
