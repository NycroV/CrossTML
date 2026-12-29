using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader.Core;
using Terraria.ModLoader.UI;
using Terraria.UI;

namespace CrossTML.UI;

/// <summary>
/// Shows whether a mod is enabled.<br/>
/// Looks like UIModStateText, but other mods hook that and expect its parent to be a UIModItem.
/// </summary>
internal sealed class UIEnabledText : UIElement
{
	private const float HorizontalPadding = 5f;

	private readonly LocalMod mod;
	private readonly Color backgroundTint;
	private bool enabled;

	internal UIEnabledText(LocalMod mod, Color backgroundTint)
	{
		this.mod = mod;
		this.backgroundTint = backgroundTint;
		enabled = mod.Enabled;

		PaddingLeft = PaddingRight = HorizontalPadding;
		PaddingTop = PaddingBottom = 10f;
	}

	internal static float WidestState => Math.Max(MeasureWidth(true), MeasureWidth(false));

	private string DisplayText => GetText(enabled);

	private static string GetText(bool enabled) => Language.GetTextValue(enabled ? "GameUI.Enabled" : "GameUI.Disabled");

	private static float MeasureWidth(bool enabled) => FontAssets.MouseText.Value.MeasureString(GetText(enabled)).X + HorizontalPadding * 2f;

	public override void Update(GameTime gameTime)
	{
		base.Update(gameTime);

		// Toggling one mod can also toggle others in the list.
		if (enabled != mod.Enabled) {
			enabled = mod.Enabled;
			Recalculate();
		}
	}

	public override void Recalculate()
	{
		Width.Set(MeasureWidth(enabled), 0f);
		Height.Set(16f + PaddingTop + PaddingBottom, 0f);

		base.Recalculate();
	}

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		base.DrawSelf(spriteBatch);

		Vector2 position = GetDimensions().Position();
		float width = Width.Pixels;

		Texture2D panel = UICommon.InnerPanelTexture.Value;
		spriteBatch.Draw(panel, position, new Rectangle(0, 0, 8, panel.Height), backgroundTint);
		spriteBatch.Draw(panel, position + new Vector2(8f, 0f), new Rectangle(8, 0, 8, panel.Height), backgroundTint, 0f, Vector2.Zero, new Vector2((width - 16f) / 8f, 1f), SpriteEffects.None, 0f);
		spriteBatch.Draw(panel, position + new Vector2(width - 8f, 0f), new Rectangle(16, 0, 8, panel.Height), backgroundTint);

		Utils.DrawBorderString(spriteBatch, DisplayText, position + new Vector2(PaddingLeft, PaddingTop * 0.5f), enabled ? Color.Green : Color.Red);

		if (IsMouseHovering)
			UICommon.TooltipMouseText(Language.GetTextValue(enabled ? "tModLoader.ModsDisable" : "tModLoader.ModsEnable"));
	}
}
