namespace XemuManager.Core.Platform;

/// <summary>A game controller that is plugged in. <paramref name="Guid"/> is what xemu saves for a port.</summary>
public record ControllerInfo(string Name, string Guid);

public interface IControllerList
{
    /// <returns>The controllers plugged in right now. Empty if none, or if they can't be read.</returns>
    IReadOnlyList<ControllerInfo> Connected();
}
