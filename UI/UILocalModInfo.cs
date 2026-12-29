using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI;
using Terraria.Social.Base;
using Terraria.Social.Steam;
using Terraria.UI;
using Terraria.UI.Gamepad;

namespace CrossTML.UI;

/// <summary>
/// An installed mod's description and links.<br/>
/// tModLoader's own version can only go back to a menu, not to a <see cref="UINoticeWindow"/>.
/// </summary>
internal sealed class UILocalModInfo(LocalMod mod, UINoticeWindow window) : UIState, IHaveBackButtonCommand
{
	public UIState? PreviousUIState { get; set; }

	internal void Show()
	{
		Main.menuMode = MenuID.FancyUI;
		Main.MenuUI.SetState(this);
	}

	public void HandleBackButtonUsage()
	{
		SoundEngine.PlaySound(in SoundID.MenuClose);
		Main.MenuUI.SetState(window);
	}

	public override void OnDeactivate()
	{
		base.OnDeactivate();
		UINoticeWindow.RemoveFromHistory(this);
	}

	public override void OnInitialize()
	{
		base.OnInitialize();

		UIElement area = new() {
			Width = { Percent = 0.8f },
			MaxWidth = UICommon.MaxPanelWidth,
			Top = { Pixels = 220f },
			Height = { Pixels = -220f, Percent = 1f },
			HAlign = 0.5f,
		};
		Append(area);

		UIPanel panel = new() {
			Width = { Percent = 1f },
			Height = { Pixels = -110f, Percent = 1f },
			BackgroundColor = UICommon.MainPanelBackground,
		};
		area.Append(panel);

		string description = mod.properties.description;
		UIMessageBox descriptionBox = new(string.IsNullOrEmpty(description) ? Language.GetTextValue("tModLoader.ModInfoNoDescriptionAvailable") : description) {
			Width = { Pixels = -25f, Percent = 1f },
			Height = { Percent = 1f },
		};
		panel.Append(descriptionBox);

		UIScrollbar scrollbar = new() {
			Height = { Pixels = -12f, Percent = 1f },
			VAlign = 0.5f,
			HAlign = 1f,
		};
		panel.Append(scrollbar.WithView(100f, 1000f));
		descriptionBox.SetScrollbar(scrollbar);

		area.Append(new UITextPanel<string>(Language.GetTextValue("tModLoader.ModInfoHeader") + mod.DisplayName, 0.8f, large: true) {
			HAlign = 0.5f,
			Top = { Pixels = -35f },
			BackgroundColor = UICommon.DefaultUIBlue,
		}.WithPadding(15f));

		AddButton(area, "UI.Back", 0f, HandleBackButtonUsage);

		if (!string.IsNullOrEmpty(mod.properties.homepage)) {
			AddButton(area, "tModLoader.ModInfoVisitHomepage", 0.5f, () => OpenLink(mod.properties.homepage)).OnDraw += self => {
				if (self.IsMouseHovering)
					UICommon.TooltipMouseText(mod.properties.homepage);
			};
		}

		if (WorkshopHelper.GetPublishIdLocal(mod.modFile, out ulong publishId)) {
			ModPubId_t id = new() { m_ModPubId = publishId.ToString() };
			AddButton(area, "tModLoader.ModInfoVisitSteampage", 1f, () => OpenLink(Interface.modBrowser.SocialBackend.GetModWebPage(id)));
		}
	}

	private static UIElement AddButton(UIElement area, string textKey, float align, Action onClick)
	{
		UIAutoScaleTextTextPanel<LocalizedText> button = new(Language.GetText(textKey)) {
			Width = { Pixels = -10f, Percent = 1f / 3f },
			Height = { Pixels = 40f },
			HAlign = align,
			VAlign = 1f,
			Top = { Pixels = -65f },
		};
		button.WithFadedMouseOver();
		button.OnLeftClick += (_, _) => onClick();
		area.Append(button);
		return button;
	}

	private static void OpenLink(string url)
	{
		SoundEngine.PlaySound(in SoundID.MenuOpen);
		Utils.OpenToURL(url);
	}

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		base.DrawSelf(spriteBatch);
		UILinkPointNavigator.Shortcuts.BackButtonCommand = 7;
	}
}
