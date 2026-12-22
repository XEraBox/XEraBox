using Avalonia.Markup.Xaml;
using XemuManager.Core.Localization;

namespace XemuManager.Ui.Services;

/// <summary>In XAML: Text="{s:Tr Nav.Library}" takes the text from the language file.</summary>
public class TrExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.T(Key);
}
