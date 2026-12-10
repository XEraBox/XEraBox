using XemuManager.Desktop.ViewModels;

namespace XemuManager.Desktop.Views;

/// <summary>برای هر نوع تنظیم، شکل مخصوص خودش رو انتخاب می‌کنه</summary>
public class SettingTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Toggle { get; set; }
    public DataTemplate? Choice { get; set; }
    public DataTemplate? Text { get; set; }
    public DataTemplate? Slider { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container) => item switch
    {
        ToggleSetting => Toggle!,
        ChoiceSetting => Choice!,
        TextSetting => Text!,
        _ => Slider!,
    };
}
