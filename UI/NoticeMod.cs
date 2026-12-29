using CrossTML.Assets;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI.ModBrowser;
using Terraria.Social.Steam;

namespace CrossTML.UI;

/// <summary>
/// A mod listed in a <see cref="UINoticeWindow"/>, which may or may not be installed.
/// </summary>
internal sealed record NoticeMod(string InternalName, string DisplayName, Asset<Texture2D>? Icon = null, LocalMod? LocalMod = null, ModDownloadItem? DownloadItem = null)
{
	// tModLoader's own icon downloads are asynchronous, which can deadlock here.
	private static readonly HttpClient iconClient = new();
	private static readonly Dictionary<string, Asset<Texture2D>> iconCache = [];

	internal static NoticeMod FromLocalMod(LocalMod localMod)
	{
		using var _ = localMod.modFile.Open();
		return new NoticeMod(localMod.Name, $"{localMod.DisplayName} v{localMod.Version}", ModLoader.GetModIcon(localMod.modFile), LocalMod: localMod);
	}

	internal static NoticeMod FromUnknown(string modName) =>
		new(modName, EmbeddedAssets.Text("Notices.UnknownMod").Format(modName));

	internal static NoticeMod FromWorkshop(string modName)
	{
		if (!SteamedWraps.SteamAvailable)
			return FromNoConnection(modName);

		var state = WorkshopHelper.QueryHelper.AQueryInstance.TryGetModDownloadItem(modName, out ModDownloadItem? item);

		// The connection can also be lost during the search.
		if (!SteamedWraps.SteamAvailable)
			return FromNoConnection(modName);

		if (state != WorkshopHelper.WorkshopSearchReturnState.Success || item is null)
			return FromUnknown(modName);

		string displayName = $"{item.DisplayName} v{item.Version}";

		if (item.Banned)
			displayName = EmbeddedAssets.Text("Notices.BannedMod").Format(displayName);

		return new NoticeMod(item.ModName, displayName, DownloadIcon(item.ModIconUrl), DownloadItem: item);
	}

	private static NoticeMod FromNoConnection(string modName) =>
		new(modName, EmbeddedAssets.Text("Notices.NoConnectionMod").Format(modName));

	private static Asset<Texture2D>? DownloadIcon(string? url)
	{
		if (string.IsNullOrEmpty(url))
			return null;

		if (iconCache.TryGetValue(url, out var icon))
			return icon;

		try {
			using MemoryStream stream = new(iconClient.GetByteArrayAsync(url).GetAwaiter().GetResult());
			return iconCache[url] = Main.Assets.CreateUntracked<Texture2D>(stream, ".png");
		}
		catch {
			// The placeholder icon is shown instead.
			return null;
		}
	}
}
