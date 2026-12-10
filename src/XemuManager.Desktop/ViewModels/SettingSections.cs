using XemuManager.Core.Xemu;

namespace XemuManager.Desktop.ViewModels;

/// <summary>همه تنظیمات صفحه جزئیات. برای اضافه کردن تنظیم جدید، یک سطر اینجا اضافه کن</summary>
public static class SettingSections
{
    public static List<SettingSection> Build(GameSettings s) =>
    [
        new("Graphics",
        [
            new ChoiceSetting("Renderer", "Graphics API used to draw the game.",
                [("OpenGL", "OPENGL"), ("Vulkan", "VULKAN")], () => s.Renderer, v => s.Renderer = v!),
            new ChoiceSetting("Resolution scale", "Higher is sharper and needs a faster GPU.",
                [("1x", "1"), ("2x", "2"), ("3x", "3"), ("4x", "4")],
                () => s.SurfaceScale.ToString(), v => s.SurfaceScale = int.Parse(v!)),
            new ChoiceSetting("Filtering", "How the image is smoothed when scaled.",
                [("Linear", "linear"), ("Nearest", "nearest")], () => s.Filtering, v => s.Filtering = v!),
            new ChoiceSetting("Aspect ratio", "Shape of the picture.",
                [("Auto", "auto"), ("Native", "native"), ("4:3", "4x3"), ("16:9", "16x9")],
                () => s.AspectRatio, v => s.AspectRatio = v!),
            new ChoiceSetting("Fit", "How the picture fills the window.",
                [("Scale", "scale"), ("Stretch", "stretch"), ("Center", "center")], () => s.Fit, v => s.Fit = v!),
            new ToggleSetting("Vertical sync", "Reduces screen tearing.", () => s.Vsync, v => s.Vsync = v),
        ]),
        new("Window",
        [
            new ChoiceSetting("Startup size", "Window size when the game starts.",
                [
                    ("Last used", "last_used"), .. Same("640x480", "720x480", "1280x720", "1280x800", "1280x960",
                        "1920x1080", "2560x1440", "2560x1600", "2560x1920", "3840x2160"),
                ],
                () => s.StartupSize, v => s.StartupSize = v!),
            new ToggleSetting("Start in fullscreen", "Open the game in fullscreen.", () => s.Fullscreen, v => s.Fullscreen = v),
            new ToggleSetting("Exclusive fullscreen", "Give the game the whole display.", () => s.ExclusiveFullscreen, v => s.ExclusiveFullscreen = v),
            new ToggleSetting("Show menu bar", "The xemu menu at the top.", () => s.ShowMenubar, v => s.ShowMenubar = v),
            new ToggleSetting("Show notifications", "Messages from xemu on screen.", () => s.ShowNotifications, v => s.ShowNotifications = v),
            new ToggleSetting("Hide cursor", "Hide the mouse while playing.", () => s.HideCursor, v => s.HideCursor = v),
        ]),
        new("Audio",
        [
            new SliderSetting("Volume limit", "Maximum output volume.", () => s.VolumeLimit, v => s.VolumeLimit = v),
            new ToggleSetting("Audio DSP", "More accurate sound, uses more CPU.", () => s.UseDsp, v => s.UseDsp = v),
            new ToggleSetting("DSP JIT", "Faster DSP emulation.", () => s.UseDspJit, v => s.UseDspJit = v),
            new ToggleSetting("3D audio (HRTF)", "Positional sound for headphones.", () => s.Hrtf, v => s.Hrtf = v),
            new ChoiceSetting("Voice processor threads", "Auto is best for most computers.",
                [("Auto", "0"), .. Same("1", "2", "4", "8")],
                () => s.VoiceWorkers.ToString(), v => s.VoiceWorkers = int.Parse(v!)),
        ]),
        new("System",
        [
            new ChoiceSetting("System memory", "Retail consoles have 64 MB.",
                [("64 MB", "64"), ("128 MB", "128")], () => s.MemoryLimit, v => s.MemoryLimit = v!),
            new ChoiceSetting("AV pack", "The video cable the console thinks it has.",
                [("HDTV", "hdtv"), ("SCART", "scart"), ("VGA", "vga"), ("RF", "rfu"), ("S-Video", "svideo"),
                    ("Composite", "composite"), ("None", "none")],
                () => s.AvPack, v => s.AvPack = v!),
            new ToggleSetting("Skip boot animation", "Go straight to the game.", () => s.SkipBootAnimation, v => s.SkipBootAnimation = v),
            new ToggleSetting("Hardware FPU", "Faster, slightly less accurate.", () => s.HardFpu, v => s.HardFpu = v),
            new ToggleSetting("Cache shaders", "Less stutter after the first run.", () => s.CacheShaders, v => s.CacheShaders = v),
        ]),
        new("Controllers",
        [
            Port("Port 1", () => s.Port1, v => s.Port1 = v),
            Port("Port 2", () => s.Port2, v => s.Port2 = v),
            Port("Port 3", () => s.Port3, v => s.Port3 = v),
            Port("Port 4", () => s.Port4, v => s.Port4 = v),
            new ToggleSetting("Auto-bind controllers", "Assign new controllers to a free port.", () => s.AutoBind, v => s.AutoBind = v),
            new ToggleSetting("Vibration", "Let the controller rumble.", () => s.Vibration, v => s.Vibration = v),
            new ToggleSetting("Background input", "Read the controller when the window is not focused.", () => s.BackgroundInput, v => s.BackgroundInput = v),
        ]),
        new("Network",
        [
            new ToggleSetting("Enable network", "Connect the emulated console to a network.", () => s.NetworkEnabled, v => s.NetworkEnabled = v),
            new ChoiceSetting("Backend", "How the console reaches the network.",
                [("NAT", "nat"), ("UDP tunnel", "udp"), ("pcap", "pcap")], () => s.NetworkBackend, v => s.NetworkBackend = v!),
            new TextSetting("UDP bind address", "Only for UDP tunnel.", "0.0.0.0:9368", () => s.UdpBindAddress, v => s.UdpBindAddress = v),
            new TextSetting("UDP remote address", "Only for UDP tunnel.", "1.2.3.4:9368", () => s.UdpRemoteAddress, v => s.UdpRemoteAddress = v),
            new TextSetting("Network interface", "Only for pcap.", "Adapter name", () => s.NetworkInterface, v => s.NetworkInterface = v),
        ]),
        new("Advanced",
        [
            new TextSetting("Extra launch arguments", "Leave empty unless you know you need one.",
                "-machine xbox,short-animation=on", () => s.ExtraArguments, v => s.ExtraArguments = v),
            new ToggleSetting("Show only this game's snapshots", "Hide save states from other games.",
                () => s.OnlyThisGamesSnapshots, v => s.OnlyThisGamesSnapshots = v),
        ]),
    ];

    private static ChoiceSetting Port(string title, Func<string?> get, Action<string?> set) =>
        new(title, "Device plugged into this port.",
            [("Same as in xemu", null), ("Keyboard", "keyboard"), ("Nothing", "")], get, set);

    // گزینه‌هایی که اسم و مقدارشون یکیه
    private static (string, string?)[] Same(params string[] values) =>
        values.Select(v => (v, (string?)v)).ToArray();
}
