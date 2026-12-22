namespace XemuManager.Core.Input;

/// <summary>Buttons by their place on the pad, not their printed name: South is the bottom one (A on Xbox, ✕ on PlayStation).</summary>
public enum PadButton
{
    South, East, West, North,
    Back, Start, Guide,
    Up, Down, Left, Right,
    LeftShoulder, RightShoulder,
}

/// <summary>Whose buttons are printed on the pad that is plugged in. Decides which symbols the screens show.</summary>
public enum PadKind { None, Xbox, PlayStation, Switch, Other }

/// <summary>The first connected pad at one moment. Sticks go from -32768 to 32767.</summary>
public readonly record struct PadSnapshot(int Buttons, short LeftX, short LeftY)
{
    public bool IsDown(PadButton button) => (Buttons & (1 << (int)button)) != 0;

    public static int Bit(PadButton button) => 1 << (int)button;
}

/// <summary>The controllers of this computer. The app supplies one, built on SDL.</summary>
public interface IPadInput
{
    PadKind Kind { get; }

    PadSnapshot Read();
}

/// <summary>
/// Turns a stream of snapshots into presses, like a keyboard does: one press when a button goes down,
/// and for directions more presses while it is held. The left stick counts as the directions.
/// </summary>
public sealed class PadRepeater
{
    public static readonly TimeSpan FirstRepeat = TimeSpan.FromMilliseconds(420);
    public static readonly TimeSpan NextRepeat = TimeSpan.FromMilliseconds(95);
    private const int StickDead = 16000;

    private readonly Dictionary<PadButton, DateTime> _nextRepeat = [];
    private readonly HashSet<PadButton> _held = [];

    /// <returns>The buttons pressed since the last call.</returns>
    public List<PadButton> Update(PadSnapshot pad, DateTime now)
    {
        var down = new HashSet<PadButton>();
        foreach (var button in Enum.GetValues<PadButton>())
            if (pad.IsDown(button))
                down.Add(button);
        if (pad.LeftX < -StickDead) down.Add(PadButton.Left);
        if (pad.LeftX > StickDead) down.Add(PadButton.Right);
        if (pad.LeftY < -StickDead) down.Add(PadButton.Up);
        if (pad.LeftY > StickDead) down.Add(PadButton.Down);

        _held.RemoveWhere(b => !down.Contains(b));
        foreach (var gone in _nextRepeat.Keys.Where(b => !down.Contains(b)).ToList())
            _nextRepeat.Remove(gone);

        var presses = new List<PadButton>();
        foreach (var button in down)
        {
            var repeats = button is PadButton.Up or PadButton.Down or PadButton.Left or PadButton.Right;
            if (_held.Add(button))
            {
                presses.Add(button);
                _nextRepeat[button] = now + FirstRepeat;
            }
            else if (repeats && _nextRepeat.TryGetValue(button, out var at) && now >= at)
            {
                presses.Add(button);
                _nextRepeat[button] = now + NextRepeat;
            }
        }
        return presses;
    }

    /// <summary>Forget what is held, for when the window lost focus.</summary>
    public void Reset()
    {
        _held.Clear();
        _nextRepeat.Clear();
    }
}

/// <summary>The text printed on a button, for the kind of pad that is plugged in.</summary>
public static class PadGlyphs
{
    /// <summary>The choice in Settings: 0 follows the pad that is plugged in, 1 Xbox, 2 PlayStation, 3 Switch.</summary>
    public static string? SetFor(PadKind plugged, int choice) => choice switch
    {
        1 => "xbox",
        2 => "playstation",
        3 => "switch",
        _ => plugged switch
        {
            PadKind.None => null,        // no pad: show keyboard keys
            PadKind.PlayStation => "playstation",
            PadKind.Switch => "switch",
            _ => "xbox",
        },
    };

    public static string Label(PadKind kind, PadButton button) => kind switch
    {
        PadKind.PlayStation => button switch
        {
            PadButton.South => "✕", PadButton.East => "○", PadButton.West => "□", PadButton.North => "△",
            PadButton.LeftShoulder => "L1", PadButton.RightShoulder => "R1",
            PadButton.Start => "Options", PadButton.Back => "Share", PadButton.Guide => "PS",
            _ => Arrow(button),
        },
        PadKind.Switch => button switch
        {
            // Nintendo prints the names the other way round: the bottom button is B
            PadButton.South => "B", PadButton.East => "A", PadButton.West => "Y", PadButton.North => "X",
            PadButton.LeftShoulder => "L", PadButton.RightShoulder => "R",
            PadButton.Start => "+", PadButton.Back => "−", PadButton.Guide => "Home",
            _ => Arrow(button),
        },
        _ => button switch
        {
            PadButton.South => "A", PadButton.East => "B", PadButton.West => "X", PadButton.North => "Y",
            PadButton.LeftShoulder => "LB", PadButton.RightShoulder => "RB",
            PadButton.Start => "Menu", PadButton.Back => "View", PadButton.Guide => "Xbox",
            _ => Arrow(button),
        },
    };

    private static string Arrow(PadButton button) => button switch
    {
        PadButton.Up => "↑", PadButton.Down => "↓", PadButton.Left => "←", PadButton.Right => "→", _ => "",
    };
}
