namespace XemuManager.Desktop;

/// <summary>
/// همه رنگ‌های برنامه. هر رنگ یک اسم داره و دو مقدار: تیره و روشن.
/// توی XAML با {DynamicResource اسم} استفاده می‌شه.
/// </summary>
public static class Theme
{
	private const string PreferenceKey = "theme";

	private static readonly (string Name, string Dark, string Light)[] Colors =
	[
		("XBackground",   "#0F1311", "#F4F7F4"),
		("XSidebar",      "#0B0E0C", "#E8EDE9"),
		("XSurface",      "#151A17", "#FFFFFF"),
		("XSelected",     "#1C231F", "#D6E0D8"),
		("XLine",         "#29322D", "#D5DDD7"),
		("XLineStrong",   "#3A4640", "#B4C1B8"),
		("XText",         "#E9EFEA", "#141A16"),
		("XTextSoft",     "#B7C2BA", "#3F4B43"),
		("XTextMuted",    "#9AA79F", "#5A675E"),
		("XAccent",       "#9BF00B", "#9BF00B"), // پس‌زمینه دکمه سبز
		("XAccentText",   "#9BF00B", "#3D6B00"), // متن سبز، توی تم روشن تیره‌تر
		("XOnAccent",     "#0B1208", "#0B1208"), // متن روی دکمه سبز
		("XAccentSoft",   "#1E3309", "#E3F6C6"),
		("XNotice",       "#14260F", "#EEF9DF"),
		("XNoticeLine",   "#2F5A14", "#B7DC88"),
		("XWarning",      "#FF7A59", "#B23A1C"),
		("XWarningSoft",  "#3A1C14", "#FFE3DB"),
		("XDanger",       "#F28B82", "#B3261E"),
	];

	/// <summary>انتخاب ذخیره‌شده: 0 تیره، 1 روشن، 2 مثل ویندوز</summary>
	public static int Saved => int.TryParse(AppSettings.Get(PreferenceKey, "0"), out var choice) ? choice : 0;

	public static void Apply(Application app, int choice, bool save = true)
	{
		if (save)
			AppSettings.Set(PreferenceKey, choice);

		app.UserAppTheme = choice switch
		{
			1 => AppTheme.Light,
			2 => AppTheme.Unspecified,
			_ => AppTheme.Dark,
		};

		var light = app.RequestedTheme == AppTheme.Light;
		foreach (var (name, dark, lightValue) in Colors)
			app.Resources[name] = Color.FromArgb(light ? lightValue : dark);
	}
}
