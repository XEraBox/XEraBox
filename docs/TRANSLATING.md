# Translating Xemu Manager

Every language is one file in
[`src/XemuManager.Core/Localization/Languages`](../src/XemuManager.Core/Localization/Languages).
You don't need to know programming, and you can do it all on the GitHub website.

## Add a language

1. Open [`en.json`](../src/XemuManager.Core/Localization/Languages/en.json) and copy everything.
2. In the `Languages` folder, click **Add file → Create new file**. Name it with your
   [language code](https://en.wikipedia.org/wiki/List_of_ISO_639_language_codes), for example
   `de.json`, `fr.json` or `tr.json`.
3. Paste, then translate the text on the **right** side of each line.
4. Set `"_language"` to the name of your language, written in your language (`Deutsch`, `Français`).
   For a right-to-left language set `"_rightToLeft"` to `"true"`.
5. Click **Commit changes**, then **Create pull request**.

The new language shows up in **Settings** by itself. No code changes are needed.

## Fix or finish a translation

Open the file, click the pencil icon, edit, and create a pull request.

## Rules

| Do | Example |
|---|---|
| Translate only the right side | `"Common.Cancel": "Abbrechen"` |
| Keep `{0}`, `{1}`, `{0:0.0}` exactly as they are | `"Library.ManyGames": "{0} Spiele"` |
| Keep `\n` (it starts a new line) | |
| Keep names such as xemu, BIOS, XISO and GitHub | |

A line you leave out is shown in English, so a partly finished translation is welcome too.

## Test it (optional)

```powershell
dotnet test tests/XemuManager.Core.Tests
```

This checks that no key is misspelled and no placeholder got lost.
