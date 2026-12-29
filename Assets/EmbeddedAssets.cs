using Hjson;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace CrossTML.Assets;

/// <summary>
/// Loads the text and textures inside CrossTML.dll.<br/>
/// tModLoader only does this for mods.
/// </summary>
internal static class EmbeddedAssets
{
	private const string KeyPrefix = "Mods.CrossTML";

	private static Asset<Texture2D>? buttonModInfoRed;
	private static Asset<Texture2D>? scrollbarRed;
	private static Asset<Texture2D>? unknownMod;

	internal static Asset<Texture2D> ButtonModInfoRed => buttonModInfoRed ??= LoadTexture("ButtonModInfoRed.png");

	internal static Asset<Texture2D> ScrollbarRed => scrollbarRed ??= LoadTexture("ScrollbarRed.png");

	/// <summary>
	/// A 30x30 icon for mods that don't have one.
	/// </summary>
	internal static Asset<Texture2D> UnknownMod => unknownMod ??= LoadTexture("UnknownMod.png");

	internal static LocalizedText Text(string key) => Language.GetText($"{KeyPrefix}.{key}");

	// We have to manually load our localizations since this isn't a mod
	internal static void LoadText()
	{
		LoadText(GameCulture.DefaultCulture);
		LoadText(LanguageManager.Instance.ActiveCulture);

		// Changing the language resets all text, so add it again whenever mods' text is loaded.
		MonoModHooks.Add(
			typeof(LocalizationLoader).GetMethod(nameof(LocalizationLoader.LoadModTranslations)),
			(Action<GameCulture> orig, GameCulture culture) => {
				orig(culture);
				LoadText(culture);
			});
	}

	private static void LoadText(GameCulture culture)
	{
		using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"{culture.Name}.hjson");

		if (stream != null)
			AddText(KeyPrefix, HjsonValue.Load(stream));
	}

	private static void AddText(string key, JsonValue value)
	{
		if (value is JsonObject group) {
			foreach (KeyValuePair<string, JsonValue> entry in group)
				AddText($"{key}.{entry.Key}", entry.Value);

			return;
		}

		LanguageManager.Instance.GetOrRegister(key).SetValue(value.Qs());
	}

	private static Asset<Texture2D> LoadTexture(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!;
		return Main.Assets.CreateUntracked<Texture2D>(stream, name);
	}
}
