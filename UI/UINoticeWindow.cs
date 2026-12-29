using CrossTML.Assets;
using CrossTML.Notices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.Default;
using Terraria.ModLoader.UI;
using Terraria.ModLoader.UI.ModBrowser;
using Terraria.UI;
using Terraria.UI.Gamepad;

namespace CrossTML.UI;

/// <summary>
/// A menu that lists mods on behalf of other mods.<br/>
/// Shared by recommendations and warnings.
/// </summary>
internal abstract class UINoticeWindow : UIState, IHaveBackButtonCommand
{
	private const float ExplanationHeight = 80f;
	private const float ScrollbarSpace = 24f;

	private CancellationTokenSource? cancellation;
	private Task<(Dictionary<string, NoticeMod> Mods, Dictionary<string, LocalMod> LocalMods)>? search;
	private Dictionary<string, NoticeMod> mods = [];

	private UIPanel panel = null!;
	private UIElement listArea = null!;
	private UIList list = null!;
	private UIScrollbar scrollbar = null!;
	private UILoaderAnimatedImage loader = null!;
	private UIAutoScaleTextTextPanel<LocalizedText>? showHiddenButton;

	private int backMenu;
	private UIState? backState;

	public UIState? PreviousUIState { get; set; }

	internal Dictionary<string, LocalMod> LocalMods { get; private set; } = [];

	internal bool ShowHidden { get; set; }

	protected virtual Color HeaderColor => UICommon.DefaultUIBlue;

	protected virtual Color ExplanationColor => UICommon.DefaultUIBlueMouseOver;

	protected abstract LocalizedText Header { get; }

	/// <summary>
	/// The message above the list, or null for none.
	/// </summary>
	protected abstract LocalizedText? Explanation { get; }

	/// <summary>
	/// The mods that the list needs information about.
	/// </summary>
	protected abstract IEnumerable<string> ModNames { get; }

	private LocalizedText ShowHiddenText => EmbeddedAssets.Text(ShowHidden ? "Notices.HideHiddenButton" : "Notices.ShowHiddenButton");

	protected abstract void FillList(UIList list);

	protected abstract UIElement[][] CreateButtons();

	internal void Show(int backMenu, UIState? backState = null)
	{
		this.backMenu = backMenu;
		this.backState = backState;

		Main.menuMode = MenuID.FancyUI;
		Main.MenuUI.SetState(this);
	}

	public void HandleBackButtonUsage()
	{
		SoundEngine.PlaySound(in SoundID.MenuOpen);

		Main.menuMode = backMenu;

		if (backState != null)
			Main.MenuUI.SetState(backState);
	}

	/// <summary>
	/// Downloads mods and their dependencies, then comes back to this window.
	/// </summary>
	internal async void Download(List<ModDownloadItem> items)
	{
		if (items.Count == 0 || !await Interface.modBrowser.DownloadMods(items))
			return;

		Main.QueueMainThreadAction(() => {
			Main.menuMode = MenuID.FancyUI;
			Main.MenuUI.SetState(this);
		});
	}

	public override void OnInitialize()
	{
		base.OnInitialize();

		UIElement area = new() {
			Width = { Percent = 0.8f },
			MaxWidth = UICommon.MaxPanelWidth,
			Top = { Pixels = 200f },
			Height = { Pixels = -200f, Percent = 1f },
			HAlign = 0.5f,
		};
		Append(area);

		panel = new UIPanel {
			Width = { Percent = 1f },
			Height = { Pixels = -110f, Percent = 1f },
			BackgroundColor = UICommon.MainPanelBackground,
		};
		area.Append(panel);

		area.Append(new UITextPanel<LocalizedText>(Header, 0.8f, large: true) {
			HAlign = 0.5f,
			Top = { Pixels = -35f },
			BackgroundColor = HeaderColor,
		}.WithPadding(15f));

		float listTop = 0f;

		if (Explanation is { } explanation) {
			listTop = ExplanationHeight;

			UIPanel explanationPanel = new() {
				Width = StyleDimension.Fill,
				Height = { Pixels = ExplanationHeight },
				BackgroundColor = ExplanationColor,
			};
			explanationPanel.Append(new UIText(explanation) {
				Width = StyleDimension.Fill,
				Height = StyleDimension.Fill,
				IsWrapped = true,
				PaddingTop = 5f,
			});
			panel.Append(explanationPanel);
		}

		scrollbar = new UIScrollbar {
			Height = { Pixels = -(listTop + 18f), Percent = 1f },
			Top = { Pixels = listTop + 12f },
			HAlign = 1f,
		};
		panel.Append(scrollbar.WithView(100f, 1000f));

		listArea = new UIElement {
			Top = { Pixels = listTop + 6f },
			Width = { Pixels = -ScrollbarSpace, Percent = 1f },
			Height = { Pixels = -(listTop + 6f), Percent = 1f },
		};
		listArea.PaddingTop = listArea.PaddingBottom = 6f;
		panel.Append(listArea);

		list = new UIList {
			Width = StyleDimension.Fill,
			Height = StyleDimension.Fill,
			ListPadding = 4f,
			ManualSortMethod = _ => { },
		};
		list.SetScrollbar(scrollbar);
		listArea.Append(list);

		loader = new UILoaderAnimatedImage(0.5f, 0.5f);

		UIElement[][] rows = CreateButtons();

		for (int row = 0; row < rows.Length; row++) {
			UIElement[] buttons = rows[row];

			for (int i = 0; i < buttons.Length; i++) {
				buttons[i].Width.Set(-10f, 1f / buttons.Length);
				buttons[i].Height.Set(40f, 0f);
				buttons[i].Top.Set(-65f + 45f * row, 0f);
				buttons[i].HAlign = i / (buttons.Length - 1f);
				buttons[i].VAlign = 1f;
				area.Append(buttons[i]);
			}
		}
	}

	protected UIAutoScaleTextTextPanel<LocalizedText> CreateButton(LocalizedText text, LocalizedText? tooltip, Action onClick)
	{
		UIAutoScaleTextTextPanel<LocalizedText> button = new(text) {
			BackgroundColor = UICommon.DefaultUIBlueMouseOver,
		};
		button.WithFadedMouseOver();
		button.OnLeftClick += (_, _) => onClick();
		button.OnDraw += self => {
			if (tooltip != null && self.IsMouseHovering)
				UICommon.TooltipMouseText(tooltip.Value);
		};
		return button;
	}

	protected UIElement CreateReloadButton() =>
		CreateButton(Language.GetText("tModLoader.ModsReloadMods"), EmbeddedAssets.Text("Notices.ReloadModsTip"), ReloadMods);

	protected UIElement CreateRefreshButton() =>
		CreateButton(EmbeddedAssets.Text("Notices.RefreshListButton"), EmbeddedAssets.Text("Notices.RefreshListTip"), () => {
			SoundEngine.PlaySound(in SoundID.MenuTick);
			StartSearch();
		});

	protected UIElement CreateShowHiddenButton(LocalizedText tooltip) => showHiddenButton = CreateButton(ShowHiddenText, tooltip, ToggleHidden);

	private void ToggleHidden()
	{
		SoundEngine.PlaySound(in SoundID.MenuTick);

		ShowHidden = !ShowHidden;
		showHiddenButton!.SetText(ShowHiddenText);

		// Otherwise, the list is filled when the search finishes.
		if (search == null)
			RefillList();
	}

	private void ReloadMods()
	{
		HashSet<string> loaded = ModLoader.Mods.Where(mod => mod is not ModLoaderMod).Select(mod => mod.Name).ToHashSet();

		if (loaded.SetEquals(ModLoader.EnabledMods)) {
			HandleBackButtonUsage();
			return;
		}

		SoundEngine.PlaySound(in SoundID.MenuOpen);
		ModLoader.Reload();
	}

	protected NoticeMod FindMod(string modName) => mods.GetValueOrDefault(modName) ?? NoticeMod.FromUnknown(modName);

	private void RefillList()
	{
		list.Clear();
		FillList(list);
		list.Recalculate();
		UpdateScrollbar();
	}

	/// <summary>
	/// Hides the scrollbar while there's nothing to scroll, and lets the list fill its space.
	/// </summary>
	private void UpdateScrollbar()
	{
		bool visible = scrollbar.Parent != null;

		if (visible == scrollbar.CanScroll)
			return;

		if (visible)
			scrollbar.Remove();
		else
			panel.Append(scrollbar);

		listArea.Width.Pixels = visible ? 0f : -ScrollbarSpace;
		listArea.Recalculate();
	}

	public override void OnActivate()
	{
		base.OnActivate();

		cancellation = new CancellationTokenSource();
		StartSearch();
	}

	public override void OnDeactivate()
	{
		base.OnDeactivate();
		RemoveFromHistory(this);

		cancellation?.Cancel();
		cancellation?.Dispose();
		cancellation = null;
		search = null;
	}

	public override void Update(GameTime gameTime)
	{
		base.Update(gameTime);

		// The window's height, and so whether the list fits, can change at any time.
		UpdateScrollbar();

		if (search is not { IsCompleted: true })
			return;

		if (search.IsCompletedSuccessfully)
			(mods, LocalMods) = search.Result;
		else if (search.IsFaulted)
			CrossMod.Logger.Warn("Failed to look up the listed mods", search.Exception);

		search = null;
		listArea.RemoveChild(loader);
		RefillList();
	}

	/// <summary>
	/// Makes the menu forget a closed window.<br/>
	/// Otherwise, it would keep every mod in memory after they're unloaded.
	/// </summary>
	internal static void RemoveFromHistory(UIState window) => Main.MenuUI._history.RemoveAll(state => state == window);

	private void StartSearch()
	{
		if (search != null)
			return;

		list.Clear();
		listArea.Append(loader);
		Recalculate();

		string[] names = ModNames.ToArray();
		search = Task.Run(() => FindMods(names), cancellation?.Token ?? CancellationToken.None);
	}

	private static (Dictionary<string, NoticeMod>, Dictionary<string, LocalMod>) FindMods(string[] names)
	{
		var localMods = ModOrganizer.FindMods(logDuplicates: false).ToDictionary(mod => mod.Name);

		// Without this, a name with the wrong casing would be offered as a download even if the mod is installed.
		Dictionary<string, NoticeMod> mods = new(StringComparer.OrdinalIgnoreCase);

		foreach (string name in names) {
			if (mods.ContainsKey(name))
				continue;

			LocalMod? localMod = localMods.Values.FirstOrDefault(mod => ModNotices.SameName(mod.Name, name));
			mods[name] = localMod != null ? NoticeMod.FromLocalMod(localMod) : NoticeMod.FromWorkshop(name);
		}

		return (mods, localMods);
	}

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		base.DrawSelf(spriteBatch);
		UILinkPointNavigator.Shortcuts.BackButtonCommand = 7;
	}
}
