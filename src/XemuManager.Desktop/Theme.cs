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
		("XAccent",       "#107C10", "#107C10"), // پس‌زمینه دکمه سبز
		("XAccentText",   "#5DC21E", "#0E6B0E"), // متن سبز، توی تم روشن تیره‌تر
		("XOnAccent",     "#FFFFFF", "#FFFFFF"), // متن روی دکمه سبز
		("XAccentSoft",   "#12300F", "#DCEFDC"),
		("XNotice",       "#0F240E", "#EAF6EA"),
		("XNoticeLine",   "#1F5C1B", "#A9D5A9"),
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
