using CrossTML.Assets;
using CrossTML.Notices;
using Microsoft.Xna.Framework;
using MonoMod.Cil;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;
using Terraria.UI;

namespace CrossTML.UI;

/// <summary>
/// Opens the notice windows: both after mods load, and from the mod list.
/// </summary>
internal static class NoticeMenus
{
	private static bool checkedWarnings;
	private static bool checkedRecommendations;

	internal static void Load()
	{
		On_Main.UpdateUIStates += (orig, gameTime) => {
			ShowNextWindow();
			orig(gameTime);
		};

		// Tooltips are always blue, so change their background while a window with another color is open.
		On_Utils.DrawInvBG_SpriteBatch_int_int_int_int_Color += (orig, spriteBatch, x, y, width, height, color) => {
			if (Main.gameMenu && Main.MenuUI.CurrentState is UINoticeWindow { Colors.Tooltip: { } tooltipColor })
				color = tooltipColor;

			orig(spriteBatch, x, y, width, height, color);
		};

		MethodInfo initialize = typeof(UIModItem).GetMethod(nameof(UIModItem.OnInitialize), BindingFlags.Public | BindingFlags.Instance)!;

		MonoModHooks.Modify(initialize, (ILContext il) => {
			ILCursor c = new(il) { Next = null };

			// The last use decides whether the icon is shown, so add to the tooltip before it.
			if (c.TryGotoPrev(MoveType.Before, i => i.MatchLdfld<UIModItem>(nameof(UIModItem._modRequiresTooltip)))) {
				// AddToTooltip(this);
				c.EmitLdarg0();
				c.EmitDelegate(AddToTooltip);
			}

			else
				CrossMod.Logger.Warn("Failed to add recommendations and warnings to the mod list");
		});

		MonoModHooks.Add(initialize, (Action<UIModItem> orig, UIModItem self) => {
			orig(self);

			if (self._modReferenceIcon == null)
				return;

			bool hasRecommendations = FindRecommendations(self).Count > 0;

			if (hasRecommendations)
				self._modReferenceIcon.OnLeftClick += ShowRecommendations;

			if (FindWarnings(self).Count == 0)
				return;

			if (hasRecommendations)
				self._modReferenceIcon.OnRightClick += ShowWarnings;
			else
				self._modReferenceIcon.OnLeftClick += ShowWarnings;
		});

		// Don't keep mods in memory after they're unloaded.
		// The mod list keeps its items while mods reload.
		AssemblyLoadContext.GetLoadContext(Assembly.GetExecutingAssembly())!.Unloading += _ => {
			ModNotices.Clear();

			foreach (UIModItem item in Interface.modsMenu.items) {
				if (item._modReferenceIcon == null)
					continue;

				item._modReferenceIcon.OnLeftClick -= ShowRecommendations;
				item._modReferenceIcon.OnLeftClick -= ShowWarnings;
				item._modReferenceIcon.OnRightClick -= ShowWarnings;
			}
		};
	}

	private static void ShowRecommendations(UIMouseEvent evt, UIElement icon) =>
		new UIRecommendedMods(FindRecommendations((UIModItem)icon.Parent), openedByPlayer: true).Show(MenuID.FancyUI, Interface.modsMenu);

	private static void ShowWarnings(UIMouseEvent evt, UIElement icon)
	{
		// Includes hidden ones, because this may be the only way to show them again.
		UIWarnedMods window = new(FindWarnings((UIModItem)icon.Parent), openedByPlayer: true) { ShowHidden = true };
		window.Show(MenuID.FancyUI, Interface.modsMenu);
	}

	// Closing a window goes back to the title screen, which opens the next one.
	private static void ShowNextWindow()
	{
		if (checkedRecommendations || !Main.gameMenu || Main.menuMode != MenuID.Title)
			return;

		if (!checkedWarnings) {
			checkedWarnings = true;

			// Every mod has added its notices by now.
			IgnoredNotices.ForgetRemoved();

			List<ModWarning> warnings = ModNotices.ActiveWarnings.ToList();

			// Hidden ones are included, so that the window can show them again.
			if (warnings.Any(warning => !IgnoredNotices.IsIgnored(warning))) {
				new UIWarnedMods(warnings, openedByPlayer: false).Show(MenuID.Title);
				return;
			}
		}

		checkedRecommendations = true;

		// Only appears if there's something new to enable, but lists everything.
		if (ModNotices.Recommendations.Any(recommendation => !ModNotices.IsLoaded(recommendation.ModName) && !IgnoredNotices.IsIgnored(recommendation)))
			new UIRecommendedMods([.. ModNotices.Recommendations], openedByPlayer: false).Show(MenuID.Title);
	}

	private static List<ModRecommendation> FindRecommendations(UIModItem item) =>
		ModNotices.Recommendations.Where(recommendation => recommendation.Mod.Name == item.ModName).ToList();

	private static List<ModWarning> FindWarnings(UIModItem item) =>
		ModNotices.ActiveWarnings.Where(warning => warning.Mod.Name == item.ModName).ToList();

	private static void AddToTooltip(UIModItem item)
	{
		List<ModRecommendation> recommendations = FindRecommendations(item);
		List<ModWarning> warnings = FindWarnings(item);

		if (recommendations.Count == 0 && warnings.Count == 0)
			return;

		StringBuilder tooltip = new(item._modRequiresTooltip);

		if (tooltip.Length > 0)
			tooltip.Append("\n\n");

		if (recommendations.Count > 0)
			AddRecommendations(tooltip, recommendations);

		if (warnings.Count > 0)
			AddWarnings(tooltip, warnings);

		if (recommendations.Count > 0)
			tooltip.Append(EmbeddedAssets.Text("Recommendations.ModList.Footer").Value);

		if (recommendations.Count > 0 && warnings.Count > 0)
			tooltip.Append('\n').Append(EmbeddedAssets.Text("Warnings.ModList.RightClickFooter").Value);
		else if (warnings.Count > 0)
			tooltip.Append(EmbeddedAssets.Text("Warnings.ModList.Footer").Value);

		item._modRequiresTooltip = tooltip.ToString();
	}

	private static void AddRecommendations(StringBuilder tooltip, List<ModRecommendation> recommendations)
	{
		tooltip.Append(EmbeddedAssets.Text("Recommendations.ModList.Header").Value).Append('\n');
		int missing = 0;

		foreach (ModRecommendation recommendation in recommendations) {
			UIModItem? installed = Interface.modsMenu.items.FirstOrDefault(other => ModNotices.SameName(other.ModName, recommendation.ModName));

			if (installed != null)
				tooltip.Append(EmbeddedAssets.Text("Recommendations.ModList.Item").Format(installed._mod.DisplayName)).Append('\n');
			else
				missing++;
		}

		if (missing > 0)
			tooltip.Append(EmbeddedAssets.Text("Recommendations.ModList.Continuation").Format(missing)).Append('\n');
	}

	private static void AddWarnings(StringBuilder tooltip, List<ModWarning> warnings)
	{
		tooltip.Append(EmbeddedAssets.Text("Warnings.ModList.Header").Value).Append('\n');

		// A mod can be warned about more than once, with different codes.
		foreach (Mod warned in ModLoader.Mods.Where(mod => warnings.Any(warning => ModNotices.SameName(warning.ModName, mod.Name))))
			tooltip.Append(EmbeddedAssets.Text("Warnings.ModList.Item").Format(warned.DisplayName)).Append('\n');
	}
}
