using System.Text;
using SDL;
using XemuManager.Core.Input;
using XemuManager.Core.Platform;

namespace XemuManager.Ui;

/// <summary>
/// لیست دسته‌های وصل‌شده. xemu برای هر پورت شناسه SDL دسته رو ذخیره می‌کنه،
/// پس از همون SDL استفاده می‌کنیم تا شناسه دقیقاً یکی باشه.
/// </summary>
/// <remarks>
/// SDL باید روی همون رشته‌ای که راه‌اندازیش کرده زنده بمونه، وگرنه دسته‌ها رو پیدا نمی‌کنه
/// (و چند لحظه هم طول می‌کشه تا اولین دسته دیده بشه). برای همین یک رشته مخصوص داره
/// که لیست رو هر نیم ثانیه تازه می‌کنه؛ <see cref="Connected"/> فقط آخرین لیست رو برمی‌گردونه.
/// </remarks>
public sealed unsafe class SdlControllerList : IControllerList, IPadInput
{
    private const int RefreshMs = 500;
    private const int FirstListMs = 1500;

    private readonly ManualResetEventSlim _first = new();
    private readonly object _start = new();
    private volatile IReadOnlyList<ControllerInfo> _latest = [];
    private bool _started;

    // The first pad, for menus and Big Picture. Written by the SDL thread, read by the window.
    private volatile PadKind _kind = PadKind.None;
    private PadSnapshot _pad;
    private readonly object _padLock = new();
    private SDL_Gamepad* _open;
    private SDL_JoystickID _openId;

    public PadKind Kind
    {
        get
        {
            Start();
            return _kind;
        }
    }

    public PadSnapshot Read()
    {
        Start();
        lock (_padLock)
            return _pad;
    }

    private void Start()
    {
        lock (_start)
        {
            if (!_started)
            {
                _started = true;
                new Thread(Watch) { IsBackground = true, Name = "Controllers" }.Start();
            }
        }
    }

    public IReadOnlyList<ControllerInfo> Connected()
    {
        Start();

        // فقط بار اول ممکنه کمی صبر کنه
        _first.Wait(FirstListMs);
        return _latest;
    }

    private void Watch()
    {
        try
        {
            // ویندوز دسته بلوتوثی رو فقط به پنجره فعال نشون می‌ده؛ مثل خود xemu پس‌زمینه هم قبول می‌کنیم
            SDL3.SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");

            if (!SDL3.SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_GAMEPAD))
                return;

            // دسته‌ای که چند لحظه بعد از شروع دیده می‌شه هم توی لیست بیاد
            var attempts = 0;
            var lastList = DateTime.MinValue;
            while (true)
            {
                SDL3.SDL_UpdateGamepads();

                // The list changes rarely; the pad is read many times a second
                if (DateTime.UtcNow - lastList >= TimeSpan.FromMilliseconds(RefreshMs))
                {
                    lastList = DateTime.UtcNow;
                    _latest = ReadList();
                    OpenFirst();
                    if (_latest.Count > 0 || ++attempts >= 3)
                        _first.Set();
                }

                ReadPad();
                Thread.Sleep(8);
            }
        }
        catch (Exception)
        {
            // SDL بالا نیومد؛ فقط کیبورد و هیچی می‌مونه
        }
        finally
        {
            _first.Set();
        }
    }

    private static IReadOnlyList<ControllerInfo> ReadList()
    {
        int count;
        var ids = SDL3.SDL_GetGamepads(&count);
        if (ids is null)
            return [];

        var result = new List<ControllerInfo>();
        for (var i = 0; i < count; i++)
        {
            var name = SDL3.SDL_GetGamepadNameForID(ids[i]) ?? "Controller";
            result.Add(new ControllerInfo(name, GuidOf(ids[i])));
        }

        SDL3.SDL_free(ids);
        return result;
    }

    private static string GuidOf(SDL_JoystickID id)
    {
        var buffer = new byte[40];
        fixed (byte* text = buffer)
            SDL3.SDL_GUIDToString(SDL3.SDL_GetJoystickGUIDForID(id), text, buffer.Length);
        return Encoding.ASCII.GetString(buffer).TrimEnd('\0');
    }

    // Keeps the first pad open, and notes what kind it is
    private static string? _lastDevices;

    // Development: XEMU_PADLOG=file also lists every device SDL sees and whether it knows its layout
    private static void LogDevices()
    {
        if (Environment.GetEnvironmentVariable("XEMU_PADLOG") is not { Length: > 0 } log)
            return;
        int count;
        var ids = SDL3.SDL_GetJoysticks(&count);
        if (ids is null)
            return;
        var text = new StringBuilder();
        for (var i = 0; i < count; i++)
            text.AppendLine($"  device: {SDL3.SDL_GetJoystickNameForID(ids[i])} | gamepad={SDL3.SDL_IsGamepad(ids[i])} | guid={GuidOf(ids[i])}");
        SDL3.SDL_free(ids);
        if (text.ToString() != _lastDevices)
        {
            _lastDevices = text.ToString();
            File.AppendAllText(log, $"{DateTime.Now:HH:mm:ss} SDL devices ({count}):\n{_lastDevices}");
        }
    }

    private void OpenFirst()
    {
        LogDevices();
        int count;
        var ids = SDL3.SDL_GetGamepads(&count);
        var first = ids is not null && count > 0 ? ids[0] : default;
        if (ids is not null)
            SDL3.SDL_free(ids);

        if (_open is not null && (count == 0 || first != _openId || !SDL3.SDL_GamepadConnected(_open)))
        {
            SDL3.SDL_CloseGamepad(_open);
            _open = null;
            _kind = PadKind.None;
        }

        if (_open is null && count > 0)
        {
            _open = SDL3.SDL_OpenGamepad(first);
            _openId = first;
            if (_open is not null)
                _kind = KindOf(SDL3.SDL_GetGamepadType(_open));
        }
    }

    private static PadKind KindOf(SDL_GamepadType type) => type switch
    {
        SDL_GamepadType.SDL_GAMEPAD_TYPE_XBOX360 or SDL_GamepadType.SDL_GAMEPAD_TYPE_XBOXONE => PadKind.Xbox,
        SDL_GamepadType.SDL_GAMEPAD_TYPE_PS3 or SDL_GamepadType.SDL_GAMEPAD_TYPE_PS4
            or SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5 => PadKind.PlayStation,
        SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_PRO or SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_LEFT
            or SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_RIGHT
            or SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_PAIR => PadKind.Switch,
        _ => PadKind.Other,
    };

    private static readonly (SDL_GamepadButton From, PadButton To)[] Buttons =
    [
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH, PadButton.South),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST, PadButton.East),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST, PadButton.West),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH, PadButton.North),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK, PadButton.Back),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START, PadButton.Start),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_GUIDE, PadButton.Guide),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP, PadButton.Up),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN, PadButton.Down),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT, PadButton.Left),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT, PadButton.Right),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER, PadButton.LeftShoulder),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER, PadButton.RightShoulder),
    ];

    private void ReadPad()
    {
        var state = default(PadSnapshot);
        if (_open is not null)
        {
            var bits = 0;
            foreach (var (from, to) in Buttons)
                if (SDL3.SDL_GetGamepadButton(_open, from))
                    bits |= PadSnapshot.Bit(to);
            state = new PadSnapshot(bits,
                SDL3.SDL_GetGamepadAxis(_open, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX),
                SDL3.SDL_GetGamepadAxis(_open, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY));
        }
        lock (_padLock)
            _pad = state;
    }
}
