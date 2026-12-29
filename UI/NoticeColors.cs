using CrossTML.Assets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.ModLoader.UI;

namespace CrossTML.UI;

/// <summary>
/// The colors and recolored textures of a <see cref="UINoticeWindow"/>.
/// </summary>
/// <param name="Window">The main panel behind the list.</param>
/// <param name="Header">The title, and buttons under the mouse.</param>
/// <param name="Panel">Everything on top of the main panel.</param>
/// <param name="ItemBorder">The border of each mod.</param>
/// <param name="EnabledTint">Tints the texture behind "Enabled" and "Disabled", which is blue.</param>
/// <param name="InfoButton">The button that shows more info about a mod.</param>
/// <param name="Tooltip">The background of tooltips, or null for Terraria's own.</param>
/// <param name="Scrollbar">The background of the scrollbar, or null for Terraria's own.</param>
internal sealed record NoticeColors(Color Window, Color Header, Color Panel, Color ItemBorder, Color EnabledTint, Asset<Texture2D> InfoButton, Color? Tooltip = null, Asset<Texture2D>? Scrollbar = null)
{
	/// <summary>
	/// The same colors as tModLoader's menus.
	/// </summary>
	internal static readonly NoticeColors Blue = new(
		Window: UICommon.MainPanelBackground,
		Header: UICommon.DefaultUIBlue,
		Panel: UICommon.DefaultUIBlueMouseOver,
		ItemBorder: new Color(89, 116, 213) * 0.7f,
		EnabledTint: Color.White,
		InfoButton: UICommon.ButtonModInfoTexture);

	internal static readonly NoticeColors Red = new(
		Window: new Color(68, 32, 41) * 0.8f,
		Header: new Color(146, 66, 75),
		Panel: new Color(124, 56, 66) * 0.7f,
		ItemBorder: new Color(196, 98, 105) * 0.7f,
		EnabledTint: Color.Black * 0.45f,
		InfoButton: EmbeddedAssets.ButtonModInfoRed,
		Tooltip: new Color(70, 22, 31) * 0.925f,
		Scrollbar: EmbeddedAssets.ScrollbarRed);
}
