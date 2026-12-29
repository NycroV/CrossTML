using CrossTML.Assets;
using CrossTML.Notices;
using System.Collections.Generic;
using System.Linq;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI;
using Terraria.ModLoader.UI.ModBrowser;
using Terraria.UI;

namespace CrossTML.UI;

/// <summary>
/// Lists the mods that other mods have recommended.
/// </summary>
/// <param name="recommendations">The recommendations to list.</param>
/// <param name="openedByPlayer">Whether the player opened this from the mod list, instead of it appearing after loading.</param>
internal sealed class UIRecommendedMods(List<ModRecommendation> recommendations, bool openedByPlayer) : UINoticeWindow
{
	// Only what's shown in the list, which is what the "all" buttons act on.
	private readonly List<(ModRecommendation Recommendation, NoticeMod Mod)> listed = [];

	protected override LocalizedText Header => EmbeddedAssets.Text("Recommendations.Header");

	protected override LocalizedText? Explanation => openedByPlayer ? null : EmbeddedAssets.Text("Recommendations.Explanation").WithFormatArgs(
		recommendations.Where(recommendation => !IgnoredNotices.IsIgnored(recommendation)).Select(recommendation => recommendation.Mod).Distinct().Count());

	protected override IEnumerable<string> ModNames => recommendations.Select(recommendation => recommendation.ModName);

	protected override UIElement[][] CreateButtons() => [
		[
			CreateReloadButton(),
			CreateButton(Language.GetText("tModLoader.ModsEnableAll"), EmbeddedAssets.Text("Recommendations.EnableAllTip"), EnableAll),
			CreateButton(EmbeddedAssets.Text("Notices.IgnoreAllButton"), EmbeddedAssets.Text("Recommendations.IgnoreAllTip"), IgnoreAll),
		],
		[
			openedByPlayer
				? CreateButton(Language.GetText("UI.Back"), EmbeddedAssets.Text("Notices.BackTip"), HandleBackButtonUsage)
				: CreateButton(EmbeddedAssets.Text("Recommendations.SkipButton"), EmbeddedAssets.Text("Recommendations.SkipTip"), HandleBackButtonUsage),
			CreateButton(Language.GetText("tModLoader.MBDownloadAll"), EmbeddedAssets.Text("Recommendations.DownloadAllTip"), DownloadAll),
			CreateRefreshButton(),
			CreateShowHiddenButton(EmbeddedAssets.Text("Recommendations.ShowHiddenTip")),
		],
	];

	protected override void FillList(UIList list)
	{
		listed.Clear();

		foreach (var group in recommendations.GroupBy(recommendation => recommendation.Mod)) {
			// Always shown, so that an ignored recommender can be restored.
			list.Add(new UINoticeHeader(group.Key, UIVisibilityToggle.ForRecommender(group)));

			foreach (ModRecommendation recommendation in group) {
				if (!ShowHidden && IgnoredNotices.IsIgnored(recommendation))
					continue;

				NoticeMod mod = FindMod(recommendation.ModName);
				UINoticeItem item = new(this, mod, () => IgnoredNotices.IsIgnored(recommendation));
				item.AddToCorner(UIVisibilityToggle.ForRecommendation(recommendation), right: 2f, top: 4f);
				item.AddMessage(recommendation.MessageKey);
				list.Add(item);
				listed.Add((recommendation, mod));
			}
		}
	}

	private void EnableAll()
	{
		SoundEngine.PlaySound(in SoundID.MenuTick);
		ModToggler.Enable(listed.Select(entry => entry.Mod.LocalMod).OfType<LocalMod>(), this);
	}

	private void DownloadAll()
	{
		SoundEngine.PlaySound(in SoundID.MenuTick);
		Download(listed.Select(entry => entry.Mod.DownloadItem).OfType<ModDownloadItem>().Distinct().ToList());
	}

	private void IgnoreAll()
	{
		SoundEngine.PlaySound(in SoundID.MenuTick);

		foreach (var (recommendation, _) in listed)
			IgnoredNotices.SetIgnored(recommendation, true);
	}
}
