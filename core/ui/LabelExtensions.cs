using Godot;

namespace Petal;

/// <summary>Helpers for labels shared by screens.</summary>
public static class LabelExtensions
{
	private static readonly StringName Font = "font";
	private static readonly StringName FontSize = "font_size";

	/// <summary>
	/// Makes a one-line label's text smaller, down to <paramref name="smallest"/>, until it fits the label's width,
	/// so long names (often Czech ones) aren't cut short.
	/// </summary>
	public static void ShrinkToFit(this Label label, int smallest = 14)
	{
		// Removing an override always makes the label lay itself out again, even when there was none.
		if (label.HasThemeFontSizeOverride(FontSize))
			label.RemoveThemeFontSizeOverride(FontSize);
		var font = label.GetThemeFont(Font);
		int size = label.GetThemeFontSize(FontSize);
		int theme = size;
		while (size > smallest && font.GetStringSize(label.Text, HorizontalAlignment.Left, -1, size).X > label.Size.X)
			size--;
		if (size != theme)
			label.AddThemeFontSizeOverride(FontSize, size);
	}
}
