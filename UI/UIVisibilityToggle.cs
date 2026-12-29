using CrossTML.Assets;
using CrossTML.Notices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader.UI;
using Terraria.UI;

namespace CrossTML.UI;

/// <summary>
/// The eye that hides or shows a recommendation or warning, or everything from one mod.
/// </summary>
internal sealed class UIVisibilityToggle : UIElement
{
	private readonly string hideKey;
	private readonly string showKey;
	private readonly Func<bool> isVisible;
	private readonly Action<bool> setVisible;

	private UIVisibilityToggle(string hideKey, string showKey, Func<bool> isVisible, Action<bool> setVisible)
	{
		this.hideKey = hideKey;
		this.showKey = showKey;
		this.isVisible = isVisible;
		this.setVisible = setVisible;

		Width.Set(20f, 0f);
		Height.Set(18f, 0f);
	}

	/// <summary>
	/// Hides each recommendation by itself instead of the whole mod, so that new ones still appear.
	/// </summary>
	internal static UIVisibilityToggle ForRecommender(IEnumerable<ModRecommendation> recommendations) => new(
		"Recommendations.IgnoreRecommender",
		"Recommendations.ShowRecommender",
		() => recommendations.Any(recommendation => !IgnoredNotices.IsIgnored(recommendation)),
		visible => {
			foreach (ModRecommendation recommendation in recommendations)
				IgnoredNotices.SetIgnored(recommendation, !visible);
		});

	internal static UIVisibilityToggle ForRecommendation(ModRecommendation recommendation) => new(
		"Recommendations.IgnoreRecommended",
		"Recommendations.ShowRecommended",
		() => !IgnoredNotices.IsIgnored(recommendation),
		visible => IgnoredNotices.SetIgnored(recommendation, !visible));

	/// <summary>
	/// Hides each warning by itself instead of the whole mod, so that new ones still appear.
	/// </summary>
	internal static UIVisibilityToggle ForWarner(IEnumerable<ModWarning> warnings) => new(
		"Warnings.IgnoreWarner",
		"Warnings.ShowWarner",
		() => warnings.Any(warning => !IgnoredNotices.IsIgnored(warning)),
		visible => {
			foreach (ModWarning warning in warnings)
				IgnoredNotices.SetIgnored(warning, !visible);
		});

	internal static UIVisibilityToggle ForWarning(ModWarning warning) => new(
		"Warnings.IgnoreWarning",
		"Warnings.ShowWarning",
		() => !IgnoredNotices.IsIgnored(warning),
		visible => IgnoredNotices.SetIgnored(warning, !visible));

	public override void LeftMouseDown(UIMouseEvent evt)
	{
		base.LeftMouseDown(evt);

		SoundEngine.PlaySound(in SoundID.MenuTick);
		setVisible(!isVisible());
	}

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		base.DrawSelf(spriteBatch);

		Texture2D texture = (isVisible() ? TextureAssets.InventoryTickOn : TextureAssets.InventoryTickOff).Value;
		float opacity = IsMouseHovering ? 1f : 0.75f;
		spriteBatch.Draw(texture, GetDimensions().Center(), null, Color.White * opacity, 0f, texture.Size() / 2f, 1f, SpriteEffects.None, 0f);

		if (IsMouseHovering)
			UICommon.TooltipMouseText(EmbeddedAssets.Text(isVisible() ? hideKey : showKey).Value);
	}
}
