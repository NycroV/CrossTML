using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;
using Terraria.UI;

namespace CrossTML.UI;

/// <summary>
/// One recommended or warned mod. Darker while the player has it hidden.
/// </summary>
internal sealed class UINoticeItem : UIPanel
{
	private const float ContentLeft = 85f;
	private const float HiddenBrightness = 0.45f;

	private readonly UINoticeWindow window;
	private readonly NoticeMod mod;
	private readonly Func<bool> isHidden;

	private float nextButtonLeft = ContentLeft;

	internal UINoticeItem(UINoticeWindow window, NoticeMod mod, Func<bool> isHidden)
	{
		this.window = window;
		this.mod = mod;
		this.isHidden = isHidden;

		Height.Set(92f, 0f);
		Width.Set(0f, 1f);
		SetPadding(6f);

		Append(new UIImage(mod.Icon ?? Mod.PlaceholderModIcon) {
			Width = { Pixels = 80f },
			Height = { Pixels = 80f },
			ScaleToFit = true,
		});

		Append(new UIText(mod.DisplayName) {
			Left = { Pixels = ContentLeft + 5f },
			Top = { Pixels = 6f },
		});

		if (mod.LocalMod != null || mod.DownloadItem != null)
			AddButton(UICommon.ButtonModInfoTexture, "tModLoader.ModsMoreInfo", ShowMoreInfo);

		if (mod.DownloadItem != null)
			AddButton(UICommon.ButtonDownloadMultipleTexture, "tModLoader.MBDownloadWithDependencies", Download);

		if (mod.LocalMod != null) {
			UIEnabledText enabledText = new(mod.LocalMod) {
				Left = { Pixels = nextButtonLeft },
				Top = { Pixels = 44f },
			};
			enabledText.OnLeftClick += ToggleEnabled;
			Append(enabledText);

			nextButtonLeft += UIEnabledText.WidestState + 5f;
		}
	}

	internal void AddToCorner(UIElement element, float right, float top)
	{
		element.HAlign = 1f;
		element.Left.Set(-right, 0f);
		element.Top.Set(top, 0f);
		Append(element);
	}

	/// <summary>
	/// Adds a box with the mod author's message to the right of the buttons.<br/>
	/// If there isn't any text for it, a required message shows its key instead, and an optional one isn't added.
	/// </summary>
	internal void AddMessage(string? messageKey, bool required = false)
	{
		string? message = messageKey != null && Language.Exists(messageKey) ? Language.GetTextValue(messageKey) : null;

		if (string.IsNullOrWhiteSpace(message)) {
			if (!required)
				return;

			message = messageKey!;
		}

		Append(new UINoticeMessage(message) {
			Left = { Pixels = nextButtonLeft },
			Top = { Pixels = 36f },
			Width = { Pixels = -nextButtonLeft, Percent = 1f },
			Height = { Pixels = 44f },
		});
	}

	private void AddButton(Asset<Texture2D> icon, string tooltipKey, MouseEvent onClick)
	{
		UIImage button = new(icon) {
			RemoveFloatingPointsFromDrawPosition = true,
			Width = { Pixels = 36f },
			Height = { Pixels = 36f },
			Left = { Pixels = nextButtonLeft },
			Top = { Pixels = 40f },
		};
		button.OnLeftClick += onClick;
		AddTooltip(button, tooltipKey);
		Append(button);

		nextButtonLeft += 36f + 5f;
	}

	private static void AddTooltip(UIElement element, string key)
	{
		element.OnDraw += self => {
			if (self.IsMouseHovering)
				UICommon.TooltipMouseText(Language.GetTextValue(key));
		};
	}

	// Multiplying a color directly would make it more transparent too.
	private static Color Darken(Color color, float brightness) =>
		new((int)(color.R * brightness), (int)(color.G * brightness), (int)(color.B * brightness), color.A);

	private void ToggleEnabled(UIMouseEvent evt, UIElement listeningElement)
	{
		SoundEngine.PlaySound(in SoundID.MenuTick);

		if (mod.LocalMod!.Enabled)
			ModToggler.Disable(mod.LocalMod, window);
		else
			ModToggler.Enable([mod.LocalMod], window);
	}

	private void ShowMoreInfo(UIMouseEvent evt, UIElement listeningElement)
	{
		SoundEngine.PlaySound(in SoundID.MenuOpen);

		if (mod.LocalMod != null)
			new UILocalModInfo(mod.LocalMod, window).Show();
		else
			Utils.OpenToURL(Interface.modBrowser.SocialBackend.GetModWebPage(mod.DownloadItem!.PublishId));
	}

	private void Download(UIMouseEvent evt, UIElement listeningElement)
	{
		SoundEngine.PlaySound(in SoundID.MenuTick);
		window.Download([mod.DownloadItem!]);
	}

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		// Checked every time, because any of the eyes or "ignore all" can change it.
		float brightness = isHidden() ? HiddenBrightness : 1f;
		BackgroundColor = Darken(UICommon.DefaultUIBlueMouseOver, brightness);
		BorderColor = Darken(new Color(89, 116, 213) * 0.7f, brightness);

		base.DrawSelf(spriteBatch);

		CalculatedStyle dimensions = GetInnerDimensions();
		Vector2 position = new(dimensions.X + ContentLeft + 4f, dimensions.Y + 30f);
		Vector2 scale = new((dimensions.Width - ContentLeft - 9f) / 8f, 1f);
		spriteBatch.Draw(UICommon.DividerTexture.Value, position, null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
	}
}
