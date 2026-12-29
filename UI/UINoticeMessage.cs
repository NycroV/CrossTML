using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using System;
using System.Linq;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using Terraria.UI.Chat;

namespace CrossTML.UI;

/// <summary>
/// A box with the mod author's message.<br/>
/// Long messages use smaller text, and are cut off with the rest in a tooltip if that isn't enough.
/// </summary>
internal sealed class UINoticeMessage : UIPanel
{
	private const float MaxScale = 0.9f;
	private const float MinScale = 0.7f;
	private const float MinSingleLineScale = 0.75f;
	private const float LineHeight = 25f;
	private const float TooltipWidth = 500f;

	private readonly string message;
	private string[] lines = [];
	private float scale;
	private float fittedWidth;
	private bool cutOff;

	internal UINoticeMessage(string message)
	{
		this.message = message;

		BackgroundColor = Color.Black * 0.25f;
		BorderColor = Color.Black * 0.4f;
		PaddingLeft = PaddingRight = 9f;
		PaddingTop = PaddingBottom = 2f;
	}

	private static DynamicSpriteFont Font => FontAssets.MouseText.Value;

	public override void Recalculate()
	{
		base.Recalculate();

		CalculatedStyle dimensions = GetInnerDimensions();

		if (dimensions.Width > 0f && dimensions.Width != fittedWidth) {
			fittedWidth = dimensions.Width;
			FitText(dimensions.Width, dimensions.Height);
		}
	}

	private void FitText(float width, float height)
	{
		cutOff = false;

		// Slightly smaller text looks better than a few words on a second line.
		float singleLineScale = Math.Min(MaxScale, width / Font.MeasureString(message).X);

		if (singleLineScale >= MinSingleLineScale && !message.Contains('\n')) {
			scale = singleLineScale;
			lines = [message];
			return;
		}

		for (scale = MaxScale; scale > MinScale; scale -= 0.05f) {
			lines = Wrap(width / scale);

			if (lines.Length * LineHeight * scale <= height)
				return;
		}

		scale = MinScale;
		lines = Wrap(width / scale);
		int visibleLines = Math.Max(1, (int)(height / (LineHeight * scale)));
		cutOff = lines.Length > visibleLines;

		if (cutOff) {
			lines = lines[..visibleLines];
			string lastLine = lines[^1];

			while (lastLine.Length > 0 && Font.MeasureString(lastLine + "...").X * scale > width)
				lastLine = lastLine[..^1];

			lines[^1] = lastLine.TrimEnd() + "...";
		}
	}

	private string[] Wrap(float width) => Font.CreateWrappedText(message, width).Split('\n').Select(line => line.Trim()).ToArray();

	protected override void DrawSelf(SpriteBatch spriteBatch)
	{
		base.DrawSelf(spriteBatch);

		CalculatedStyle dimensions = GetInnerDimensions();

		// Letters sit slightly above the middle of a line.
		float top = dimensions.Y + 2f + (dimensions.Height - lines.Length * LineHeight * scale) / 2f;

		for (int i = 0; i < lines.Length; i++) {
			Vector2 position = new(dimensions.X, top + i * LineHeight * scale);
			ChatManager.DrawColorCodedStringWithShadow(spriteBatch, Font, lines[i], position, Color.White, 0f, Vector2.Zero, new Vector2(scale));
		}

		if (cutOff && IsMouseHovering)
			UICommon.TooltipMouseText(Font.CreateWrappedText(message, TooltipWidth));
	}
}
