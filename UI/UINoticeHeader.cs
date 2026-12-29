using CrossTML.Assets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;
using Terraria.UI;
using Terraria.UI.Chat;

namespace CrossTML.UI;

/// <summary>
/// The icon and name of the mod that the notices below it came from.
/// </summary>
internal sealed class UINoticeHeader : UIElement
{
	private const int IconSize = 30;
	private const int TextLeft = IconSize + 6;
	private const float SideMargin = 6f;

	private readonly Mod mod;

	internal UINoticeHeader(Mod mod, UIVisibilityToggle toggle)
	{
		this.mod = mod;

		Left.Set(SideMargin, 0f);
		Width.Set(-2f * SideMargin, 1f);
		Height.Set(IconSize, 0f);

		toggle.HAlign = 1f;
		toggle.Top.Set(2f, 0f);
		Append(toggle);
	}

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		base.DrawSelf(spriteBatch);

		CalculatedStyle dimensions = GetDimensions();

		Asset<Texture2D> icon = mod.SmallModIcon ?? mod.ModIcon ?? EmbeddedAssets.UnknownMod;
		spriteBatch.Draw(icon.Value, new Rectangle((int)dimensions.X, (int)dimensions.Y, IconSize, IconSize), Color.White);

		Vector2 textPosition = new(dimensions.X + TextLeft, dimensions.Y + 2f);
		ChatManager.DrawColorCodedStringWithShadow(spriteBatch, FontAssets.MouseText.Value, $"{mod.DisplayName} v{mod.Version}", textPosition, Color.White, 0f, Vector2.Zero, Vector2.One);

		Rectangle divider = new((int)dimensions.X + TextLeft, (int)(dimensions.Y + dimensions.Height) - 6, (int)dimensions.Width - TextLeft, 4);
		spriteBatch.Draw(UICommon.DividerTexture.Value, divider, Color.White);
	}
}
