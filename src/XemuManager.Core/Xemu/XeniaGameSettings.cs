using System.Globalization;

namespace XemuManager.Core.Xemu;

/// <summary>
/// The Xenia settings that can differ per game. Every Xenia setting is also a launch option
/// (--name=value), so nothing is written into Xenia's own config: a game with its own settings
/// is started with these options added. Names and defaults are those of Xenia Canary.
/// To add a setting, add a property here and a line in <see cref="ToArguments"/>.
/// </summary>
public class XeniaGameSettings
{
    // Graphics
    public string Gpu { get; set; } = "any";                 // any, d3d12, vulkan
    public int ResolutionScale { get; set; } = 1;            // draw_resolution_scale_x and _y
    public bool Vsync { get; set; } = true;
    public int Anisotropic { get; set; } = -1;               // -1: the game decides
    public string Antialiasing { get; set; } = "";           // "", none, fxaa, fxaa_extreme
    public string ReadbackResolve { get; set; } = "none";
    public int FramerateLimit { get; set; }                  // 0: no limit
    public bool Fullscreen { get; set; }

    // Audio
    public bool Mute { get; set; }

    // Game
    public bool ApplyPatches { get; set; } = true;
    public bool MountCache { get; set; } = true;
    public int LicenseMask { get; set; }
    public bool AchievementNotifications { get; set; }
    public bool AllowGameRelativeWrites { get; set; }

    // Advanced
    public bool InvalidFetchConstants { get; set; } = true;
    public string ExtraArguments { get; set; } = "";

    public List<string> ToArguments()
    {
        string Flag(bool value) => value ? "true" : "false";
        string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        var arguments = new List<string>
        {
            $"--gpu={Gpu}",
            $"--draw_resolution_scale_x={Number(ResolutionScale)}",
            $"--draw_resolution_scale_y={Number(ResolutionScale)}",
            $"--vsync={Flag(Vsync)}",
            $"--anisotropic_override={Number(Anisotropic)}",
            $"--readback_resolve={ReadbackResolve}",
            $"--framerate_limit={Number(FramerateLimit)}",
            $"--fullscreen={Flag(Fullscreen)}",
            $"--mute={Flag(Mute)}",
            $"--apply_patches={Flag(ApplyPatches)}",
            $"--mount_cache={Flag(MountCache)}",
            $"--license_mask={Number(LicenseMask)}",
            $"--show_achievement_notification={Flag(AchievementNotifications)}",
            $"--allow_game_relative_writes={Flag(AllowGameRelativeWrites)}",
            $"--gpu_allow_invalid_fetch_constants={Flag(InvalidFetchConstants)}",
        };
        if (Antialiasing.Length > 0)
            arguments.Add($"--postprocess_antialiasing={Antialiasing}");

        arguments.AddRange(CommandLine.Split(ExtraArguments));
        return arguments;
    }
}
