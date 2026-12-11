using XemuManager.Core.Localization;

namespace XemuManager.Desktop;

/// <summary>توی XAML: Text="{l:Tr Nav.Library}" متن رو از فایل زبان برمی‌داره</summary>
[ContentProperty(nameof(Key))]
[AcceptEmptyServiceProvider]
public class TrExtension : IMarkupExtension<string>
{
    public string Key { get; set; } = "";

    public string ProvideValue(IServiceProvider serviceProvider) => Loc.T(Key);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
