using CommunityToolkit.Mvvm.ComponentModel;

namespace XemuManager.Desktop.ViewModels;

// هر سطر تنظیمات یکی از این‌هاست. get و set می‌گن مقدار از کجا خونده و کجا نوشته بشه

public abstract class SettingItem(string title, string hint) : ObservableObject
{
    public string Title { get; } = title;
    public string Hint { get; } = hint;
}

/// <summary>روشن / خاموش</summary>
public class ToggleSetting(string title, string hint, Func<bool> get, Action<bool> set) : SettingItem(title, hint)
{
    public bool Value
    {
        get => get();
        set => set(value);
    }
}

/// <summary>لیست انتخابی. هر گزینه: چیزی که کاربر می‌بینه + چیزی که توی toml نوشته می‌شه</summary>
public class ChoiceSetting(string title, string hint, (string Label, string? Value)[] options,
    Func<string?> get, Action<string?> set) : SettingItem(title, hint)
{
    public List<string> Labels { get; } = options.Select(o => o.Label).ToList();

    public int Index
    {
        get => Math.Max(0, Array.FindIndex(options, o => o.Value == get()));
        set
        {
            if (value >= 0 && value != Index)
                set(options[value].Value);
        }
    }
}

/// <summary>متن</summary>
public class TextSetting(string title, string hint, string placeholder, Func<string> get, Action<string> set)
    : SettingItem(title, hint)
{
    public string Placeholder { get; } = placeholder;

    public string Value
    {
        get => get();
        set => set(value ?? "");
    }
}

/// <summary>اسلایدر بین 0 و 1</summary>
public class SliderSetting(string title, string hint, Func<double> get, Action<double> set) : SettingItem(title, hint)
{
    public double Value
    {
        get => get();
        set => set(Math.Round(value, 2));
    }
}

/// <summary>یک کادر با عنوان و چند سطر</summary>
public record SettingSection(string Title, List<SettingItem> Items);
