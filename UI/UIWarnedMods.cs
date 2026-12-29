using CrossTML.Assets;
using CrossTML.Notices;
using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Linq;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.UI;

namespace CrossTML.UI;

/// <summary>
/// Lists the enabled mods that other mods have warned about.
/// </summary>
/// <param name="warnings">The warnings to list.</param>
/// <param name="openedByPlayer">Whether the player opened this from the mod list, instead of it appearing after loading.</param>
internal sealed class UIWarnedMods(List<ModWarning> warnings, bool openedByPlayer) : UINoticeWindow
{
	// Only what's shown in the list, which is what the "ignore all" button acts on.
	private readonly List<ModWarning> listed = [];

	protected override Color HeaderColor => new(146, 66, 75);

	protected override Color ExplanationColor => new Color(124, 56, 66) * 0.7f;

	protected override LocalizedText Header => EmbeddedAssets.Text("Warnings.Header");

	protected override LocalizedText? Explanation => openedByPlayer ? null : EmbeddedAssets.Text("Warnings.Explanation").WithFormatArgs(
		warnings.Where(warning => !IgnoredNotices.IsIgnored(warning)).Select(warning => warning.Mod).Distinct().Count());

	protected override IEnumerable<string> ModNames => warnings.Select(warning => warning.ModName);

	protected override UIElement[][] CreateButtons() => [
		[
			CreateButton(EmbeddedAssets.Text("Notices.IgnoreAllButton"), EmbeddedAssets.Text("Warnings.IgnoreAllTip"), IgnoreAll),
			CreateShowHiddenButton(EmbeddedAssets.Text("Warnings.ShowHiddenTip")),
		],
		[
			CreateReloadButton(),
			openedByPlayer
				? CreateButton(Language.GetText("UI.Back"), EmbeddedAssets.Text("Notices.BackTip"), HandleBackButtonUsage)
				: CreateButton(EmbeddedAssets.Text("Warnings.ContinueButton"), EmbeddedAssets.Text("Warnings.ContinueTip"), HandleBackButtonUsage),
		],
	];

	protected override void FillList(UIList list)
	{
		listed.Clear();
		listed.AddRange(warnings.Where(warning => ShowHidden || !IgnoredNotices.IsIgnored(warning)));

		foreach (var group in listed.ToLookup(warning => warning.Mod)) {
			list.Add(new UINoticeHeader(group.Key, UIVisibilityToggle.ForWarner(group)));

			foreach (ModWarning warning in group) {
				UINoticeItem item = new(this, FindMod(warning.ModName), () => IgnoredNotices.IsIgnored(warning));
				item.AddToCorner(UIVisibilityToggle.ForWarning(warning), right: 2f, top: 4f);
				item.AddMessage(warning.MessageKey, required: true);

				// Only useful to developers, so it shouldn't stand out.
				item.AddToCorner(new UIText(EmbeddedAssets.Text("Warnings.Code").Format(warning.Code), 0.75f) {
					TextColor = new Color(146, 152, 176),
				}, right: 28f, top: 9f);
				list.Add(item);
			}
		}
	}

	private void IgnoreAll()
	{
		SoundEngine.PlaySound(in SoundID.MenuTick);

		foreach (ModWarning warning in listed)
			IgnoredNotices.SetIgnored(warning, true);
	}
}
