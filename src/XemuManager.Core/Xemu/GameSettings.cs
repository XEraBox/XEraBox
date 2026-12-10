namespace XemuManager.Core.Xemu;

/// <summary>The xemu setting a property is written to, e.g. "display.window.vsync".</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class TomlKeyAttribute(string key) : Attribute
{
    public string Key { get; } = key;
}

/// <summary>
/// The settings that can differ per game. Names and values follow xemu's
/// config_spec.yml; the defaults are xemu's own. To add a setting, add a property here.
/// </summary>
public class GameSettings
{
    // Graphics
    [TomlKey("display.renderer")] public string Renderer { get; set; } = "OPENGL";
    [TomlKey("display.quality.surface_scale")] public int SurfaceScale { get; set; } = 1;
    [TomlKey("display.filtering")] public string Filtering { get; set; } = "linear";
    [TomlKey("display.ui.aspect_ratio")] public string AspectRatio { get; set; } = "auto";
    [TomlKey("display.ui.fit")] public string Fit { get; set; } = "scale";
    [TomlKey("display.window.vsync")] public bool Vsync { get; set; } = true;

    // Window
    [TomlKey("display.window.startup_size")] public string StartupSize { get; set; } = "1280x960";
    [TomlKey("display.window.fullscreen_on_startup")] public bool Fullscreen { get; set; }
    [TomlKey("display.window.fullscreen_exclusive")] public bool ExclusiveFullscreen { get; set; }
    [TomlKey("display.ui.show_menubar")] public bool ShowMenubar { get; set; } = true;
    [TomlKey("display.ui.show_notifications")] public bool ShowNotifications { get; set; } = true;
    [TomlKey("display.ui.hide_cursor")] public bool HideCursor { get; set; } = true;

    // Audio
    [TomlKey("audio.volume_limit")] public double VolumeLimit { get; set; } = 1;
    [TomlKey("audio.use_dsp")] public bool UseDsp { get; set; }
    [TomlKey("audio.use_dsp_jit")] public bool UseDspJit { get; set; }
    [TomlKey("audio.hrtf")] public bool Hrtf { get; set; } = true;
    [TomlKey("audio.vp.num_workers")] public int VoiceWorkers { get; set; }

    // System
    [TomlKey("sys.mem_limit")] public string MemoryLimit { get; set; } = "64";
    [TomlKey("sys.avpack")] public string AvPack { get; set; } = "hdtv";
    [TomlKey("general.skip_boot_anim")] public bool SkipBootAnimation { get; set; }
    [TomlKey("perf.hard_fpu")] public bool HardFpu { get; set; } = true;
    [TomlKey("perf.cache_shaders")] public bool CacheShaders { get; set; } = true;

    // Controllers. null = leave it as xemu has it, "" = nothing plugged in
    [TomlKey("input.bindings.port1")] public string? Port1 { get; set; }
    [TomlKey("input.bindings.port2")] public string? Port2 { get; set; }
    [TomlKey("input.bindings.port3")] public string? Port3 { get; set; }
    [TomlKey("input.bindings.port4")] public string? Port4 { get; set; }
    [TomlKey("input.auto_bind")] public bool AutoBind { get; set; } = true;
    [TomlKey("input.allow_vibration")] public bool Vibration { get; set; } = true;
    [TomlKey("input.background_input_capture")] public bool BackgroundInput { get; set; }

    // Network
    [TomlKey("net.enable")] public bool NetworkEnabled { get; set; }
    [TomlKey("net.backend")] public string NetworkBackend { get; set; } = "nat";
    [TomlKey("net.udp.bind_addr")] public string UdpBindAddress { get; set; } = "0.0.0.0:9368";
    [TomlKey("net.udp.remote_addr")] public string UdpRemoteAddress { get; set; } = "1.2.3.4:9368";
    [TomlKey("net.pcap.netif")] public string NetworkInterface { get; set; } = "";

    // Advanced
    [TomlKey("general.snapshots.filter_current_game")] public bool OnlyThisGamesSnapshots { get; set; }

    /// <summary>Not part of the config file; added to the command line.</summary>
    public string ExtraArguments { get; set; } = "";
}
