using XemuManager.Core.Localization;
using XemuManager.Core.Platform;
using XemuManager.Core.Xemu;

namespace XemuManager.Ui.ViewModels;

/// <summary>همه تنظیمات صفحه جزئیات. برای اضافه کردن تنظیم جدید، یک سطر اینجا اضافه کن</summary>
public static class SettingSections
{
    public static List<SettingSection> Build(GameSettings s, IReadOnlyList<ControllerInfo> controllers) =>
    [
        new(Loc.T("Game.Graphics"),
        [
            new ChoiceSetting(Loc.T("Game.Renderer"), Loc.T("Game.RendererHint"),
                [("OpenGL", "OPENGL"), ("Vulkan", "VULKAN")], () => s.Renderer, v => s.Renderer = v!),
            new ChoiceSetting(Loc.T("Game.Scale"), Loc.T("Game.ScaleHint"),
                [("1x", "1"), ("2x", "2"), ("3x", "3"), ("4x", "4")],
                () => s.SurfaceScale.ToString(), v => s.SurfaceScale = int.Parse(v!)),
            new ChoiceSetting(Loc.T("Game.Filtering"), Loc.T("Game.FilteringHint"),
                [(Loc.T("Game.Linear"), "linear"), (Loc.T("Game.Nearest"), "nearest")], () => s.Filtering, v => s.Filtering = v!),
            new ChoiceSetting(Loc.T("Game.Aspect"), Loc.T("Game.AspectHint"),
                [(Loc.T("Game.Auto"), "auto"), (Loc.T("Game.Native"), "native"), ("4:3", "4x3"), ("16:9", "16x9")],
                () => s.AspectRatio, v => s.AspectRatio = v!),
            new ChoiceSetting(Loc.T("Game.Fit"), Loc.T("Game.FitHint"),
                [(Loc.T("Game.ScaleFit"), "scale"), (Loc.T("Game.Stretch"), "stretch"), (Loc.T("Game.Center"), "center")], () => s.Fit, v => s.Fit = v!),
            new ToggleSetting(Loc.T("Game.Vsync"), Loc.T("Game.VsyncHint"), () => s.Vsync, v => s.Vsync = v),
        ]),
        new(Loc.T("Game.Window"),
        [
            new ChoiceSetting(Loc.T("Game.StartupSize"), Loc.T("Game.StartupSizeHint"),
                [
                    (Loc.T("Game.LastUsed"), "last_used"), .. Same("640x480", "720x480", "1280x720", "1280x800", "1280x960",
                        "1920x1080", "2560x1440", "2560x1600", "2560x1920", "3840x2160"),
                ],
                () => s.StartupSize, v => s.StartupSize = v!),
            new ToggleSetting(Loc.T("Game.Fullscreen"), Loc.T("Game.FullscreenHint"), () => s.Fullscreen, v => s.Fullscreen = v),
            new ToggleSetting(Loc.T("Game.Exclusive"), Loc.T("Game.ExclusiveHint"), () => s.ExclusiveFullscreen, v => s.ExclusiveFullscreen = v),
            new ToggleSetting(Loc.T("Game.Menubar"), Loc.T("Game.MenubarHint"), () => s.ShowMenubar, v => s.ShowMenubar = v),
            new ToggleSetting(Loc.T("Game.Notifications"), Loc.T("Game.NotificationsHint"), () => s.ShowNotifications, v => s.ShowNotifications = v),
            new ToggleSetting(Loc.T("Game.HideCursor"), Loc.T("Game.HideCursorHint"), () => s.HideCursor, v => s.HideCursor = v),
        ]),
        new(Loc.T("Game.Audio"),
        [
            new SliderSetting(Loc.T("Game.Volume"), Loc.T("Game.VolumeHint"), () => s.VolumeLimit, v => s.VolumeLimit = v),
            new ToggleSetting(Loc.T("Game.Dsp"), Loc.T("Game.DspHint"), () => s.UseDsp, v => s.UseDsp = v),
            new ToggleSetting(Loc.T("Game.DspJit"), Loc.T("Game.DspJitHint"), () => s.UseDspJit, v => s.UseDspJit = v),
            new ToggleSetting(Loc.T("Game.Hrtf"), Loc.T("Game.HrtfHint"), () => s.Hrtf, v => s.Hrtf = v),
            new ChoiceSetting(Loc.T("Game.Voice"), Loc.T("Game.VoiceHint"),
                [(Loc.T("Game.Auto"), "0"), .. Same("1", "2", "4", "8")],
                () => s.VoiceWorkers.ToString(), v => s.VoiceWorkers = int.Parse(v!)),
        ]),
        new(Loc.T("Game.System"),
        [
            new ChoiceSetting(Loc.T("Game.Memory"), Loc.T("Game.MemoryHint"),
                [("64 MB", "64"), ("128 MB", "128")], () => s.MemoryLimit, v => s.MemoryLimit = v!),
            new ChoiceSetting(Loc.T("Game.AvPack"), Loc.T("Game.AvPackHint"),
                [("HDTV", "hdtv"), ("SCART", "scart"), ("VGA", "vga"), ("RF", "rfu"), ("S-Video", "svideo"),
                    ("Composite", "composite"), (Loc.T("Game.None"), "none")],
                () => s.AvPack, v => s.AvPack = v!),
            new ToggleSetting(Loc.T("Game.SkipBoot"), Loc.T("Game.SkipBootHint"), () => s.SkipBootAnimation, v => s.SkipBootAnimation = v),
            new ToggleSetting(Loc.T("Game.Fpu"), Loc.T("Game.FpuHint"), () => s.HardFpu, v => s.HardFpu = v),
            new ToggleSetting(Loc.T("Game.Shaders"), Loc.T("Game.ShadersHint"), () => s.CacheShaders, v => s.CacheShaders = v),
        ]),
        new(Loc.T("Game.Controllers"),
        [
            Port(Loc.T("Game.Port1"), controllers, () => s.Port1, v => s.Port1 = v),
            Port(Loc.T("Game.Port2"), controllers, () => s.Port2, v => s.Port2 = v),
            Port(Loc.T("Game.Port3"), controllers, () => s.Port3, v => s.Port3 = v),
            Port(Loc.T("Game.Port4"), controllers, () => s.Port4, v => s.Port4 = v),
            new ToggleSetting(Loc.T("Game.AutoBind"), Loc.T("Game.AutoBindHint"), () => s.AutoBind, v => s.AutoBind = v),
            new ToggleSetting(Loc.T("Game.Vibration"), Loc.T("Game.VibrationHint"), () => s.Vibration, v => s.Vibration = v),
            new ToggleSetting(Loc.T("Game.Background"), Loc.T("Game.BackgroundHint"), () => s.BackgroundInput, v => s.BackgroundInput = v),
        ]),
        new(Loc.T("Game.Network"),
        [
            new ToggleSetting(Loc.T("Game.NetEnabled"), Loc.T("Game.NetEnabledHint"), () => s.NetworkEnabled, v => s.NetworkEnabled = v),
            new ChoiceSetting(Loc.T("Game.Backend"), Loc.T("Game.BackendHint"),
                [("NAT", "nat"), ("UDP tunnel", "udp"), ("pcap", "pcap")], () => s.NetworkBackend, v => s.NetworkBackend = v!),
            new TextSetting(Loc.T("Game.UdpBind"), Loc.T("Game.UdpBindHint"), "0.0.0.0:9368", () => s.UdpBindAddress, v => s.UdpBindAddress = v),
            new TextSetting(Loc.T("Game.UdpRemote"), Loc.T("Game.UdpBindHint"), "1.2.3.4:9368", () => s.UdpRemoteAddress, v => s.UdpRemoteAddress = v),
            new TextSetting(Loc.T("Game.Interface"), Loc.T("Game.InterfaceHint"), Loc.T("Game.AdapterName"), () => s.NetworkInterface, v => s.NetworkInterface = v),
        ]),
        new(Loc.T("Game.Advanced"),
        [
            new TextSetting(Loc.T("Game.Arguments"), Loc.T("Game.ArgumentsHint"),
                "-machine xbox,short-animation=on", () => s.ExtraArguments, v => s.ExtraArguments = v),
            new ToggleSetting(Loc.T("Game.Snapshots"), Loc.T("Game.SnapshotsHint"),
                () => s.OnlyThisGamesSnapshots, v => s.OnlyThisGamesSnapshots = v),
        ]),
    ];

    /// <summary>The settings of an Xbox 360 game, run by Xenia.</summary>
    public static List<SettingSection> BuildXenia(XeniaGameSettings s) =>
    [
        new(Loc.T("Game.Graphics"),
        [
            new ChoiceSetting(Loc.T("Xenia.Gpu"), Loc.T("Xenia.GpuHint"),
                [(Loc.T("Game.Auto"), "any"), ("Direct3D 12", "d3d12"), ("Vulkan", "vulkan")], () => s.Gpu, v => s.Gpu = v!),
            new ChoiceSetting(Loc.T("Xenia.Scale"), Loc.T("Xenia.ScaleHint"),
                [("1x", "1"), ("2x", "2"), ("3x", "3"), ("4x", "4")],
                () => s.ResolutionScale.ToString(), v => s.ResolutionScale = int.Parse(v!)),
            new ChoiceSetting(Loc.T("Xenia.Aniso"), Loc.T("Xenia.AnisoHint"),
                [(Loc.T("Game.Auto"), "-1"), (Loc.T("Game.None"), "0"), ("2x", "2"), ("4x", "4"), ("8x", "8"), ("16x", "16")],
                () => s.Anisotropic.ToString(), v => s.Anisotropic = int.Parse(v!)),
            new ChoiceSetting(Loc.T("Xenia.Aa"), Loc.T("Xenia.AaHint"),
                [(Loc.T("Game.Auto"), ""), (Loc.T("Game.None"), "none"), ("FXAA", "fxaa"), ("FXAA extreme", "fxaa_extreme")],
                () => s.Antialiasing, v => s.Antialiasing = v!),
            new ToggleSetting(Loc.T("Game.Vsync"), Loc.T("Game.VsyncHint"), () => s.Vsync, v => s.Vsync = v),
            new ChoiceSetting(Loc.T("Xenia.Fps"), Loc.T("Xenia.FpsHint"),
                [(Loc.T("Xenia.NoLimit"), "0"), .. Same("30", "60", "120", "144")],
                () => s.FramerateLimit.ToString(), v => s.FramerateLimit = int.Parse(v!)),
            new ToggleSetting(Loc.T("Game.Fullscreen"), Loc.T("Game.FullscreenHint"), () => s.Fullscreen, v => s.Fullscreen = v),
        ]),
        new(Loc.T("Game.Audio"),
        [
            new ToggleSetting(Loc.T("Xenia.Mute"), Loc.T("Xenia.MuteHint"), () => s.Mute, v => s.Mute = v),
        ]),
        new(Loc.T("Xenia.Game"),
        [
            new ToggleSetting(Loc.T("Xenia.Patches"), Loc.T("Xenia.PatchesHint"), () => s.ApplyPatches, v => s.ApplyPatches = v),
            new ToggleSetting(Loc.T("Xenia.Cache"), Loc.T("Xenia.CacheHint"), () => s.MountCache, v => s.MountCache = v),
            new ToggleSetting(Loc.T("Xenia.License"), Loc.T("Xenia.LicenseHint"),
                () => s.LicenseMask != 0, v => s.LicenseMask = v ? 1 : 0),
            new ToggleSetting(Loc.T("Xenia.Achievements"), Loc.T("Xenia.AchievementsHint"),
                () => s.AchievementNotifications, v => s.AchievementNotifications = v),
        ]),
        new(Loc.T("Game.Advanced"),
        [
            new ToggleSetting(Loc.T("Xenia.Writes"), Loc.T("Xenia.WritesHint"),
                () => s.AllowGameRelativeWrites, v => s.AllowGameRelativeWrites = v),
            new ToggleSetting(Loc.T("Xenia.Fetch"), Loc.T("Xenia.FetchHint"),
                () => s.InvalidFetchConstants, v => s.InvalidFetchConstants = v),
            new TextSetting(Loc.T("Game.Arguments"), Loc.T("Xenia.ArgumentsHint"),
                "--gpu_allow_invalid_fetch_constants=false", () => s.ExtraArguments, v => s.ExtraArguments = v),
        ]),
    ];

    private static ChoiceSetting Port(string title, IReadOnlyList<ControllerInfo> controllers,
        Func<string?> get, Action<string?> set)
    {
        var options = new List<(string Label, string? Value)>
        {
            (Loc.T("Game.SameAsXemu"), null), (Loc.T("Game.Keyboard"), "keyboard"), (Loc.T("Game.Nothing"), ""),
        };

        // دو دسته هم‌نام (مثلاً دو دسته Xbox) با شماره از هم جدا می‌شن
        foreach (var group in controllers.GroupBy(c => c.Name))
            options.AddRange(group.Select((c, i) => (group.Count() > 1 ? $"{c.Name} ({i + 1})" : c.Name, (string?)c.Guid)));

        // دسته‌ای که قبلاً انتخاب شده ولی الان وصل نیست، نباید بی‌صدا گم بشه
        if (get() is { Length: > 0 } saved && saved != "keyboard" && options.All(o => o.Value != saved))
            options.Add((Loc.T("Game.NotConnected"), saved));

        return new ChoiceSetting(title, Loc.T("Game.PortHint"), options.ToArray(), get, set);
    }

    // گزینه‌هایی که اسم و مقدارشون یکیه
    private static (string, string?)[] Same(params string[] values) =>
        values.Select(v => (v, (string?)v)).ToArray();
}
