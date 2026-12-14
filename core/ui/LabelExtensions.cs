using Godot;

namespace Petal;

/// <summary>Helpers for labels shared by screens.</summary>
public static class LabelExtensions
{
	private static readonly StringName Font = "font";
	private static readonly StringName FontSize = "font_size";
	private static readonly StringName LineSpacing = "line_spacing";

	/// <summary>
	/// Makes a label's text smaller, down to <paramref name="smallest"/>, until it fits: on one line across the label's
	/// width or, given a <paramref name="height"/>, wrapped to the label's width within that height. Long text (often
	/// Czech) then isn't cut short and doesn't stretch its box.
	/// </summary>
	public static void ShrinkToFit(this Label label, int smallest = 14, float height = 0)
	{
		// Removing an override always makes the label lay itself out again, even when there was none.
		if (label.HasThemeFontSizeOverride(FontSize))
			label.RemoveThemeFontSizeOverride(FontSize);
		var font = label.GetThemeFont(Font);
		int size = label.GetThemeFontSize(FontSize);
		int theme = size;
		while (size > smallest && !Fits(label, font, size, height))
			size--;
		if (size != theme)
			label.AddThemeFontSizeOverride(FontSize, size);
	}

	private static bool Fits(Label label, Font font, int size, float height)
	{
		if (height <= 0)
			return font.GetStringSize(label.Text, HorizontalAlignment.Left, -1, size).X <= label.Size.X;
		var text = font.GetMultilineStringSize(label.Text, HorizontalAlignment.Left, label.Size.X, size);
		int lines = Mathf.RoundToInt(text.Y / font.GetHeight(size));
		return text.Y + label.GetThemeConstant(LineSpacing) * (lines - 1) <= height;
	}
}
