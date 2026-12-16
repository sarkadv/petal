using System.Collections.Generic;
using System.Text.RegularExpressions;
using Godot;

namespace Petal;

/// <summary>Helpers for labels shared by screens.</summary>
public static class LabelExtensions
{
	private static readonly StringName Font = "font";
	private static readonly StringName FontSize = "font_size";
	private static readonly StringName LineSpacing = "line_spacing";
	/// <summary>The space after a sentence's full stop, question or exclamation mark, ellipsis or closing quote.</summary>
	private static readonly Regex SentenceEnd = new(@"(?<=[.!?…][""“”]?)\s+");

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
		int size = label.GetThemeFontSize(FontSize);
		int theme = size;
		var font = label.GetThemeFont(Font);
		while (size > smallest && !label.Fits(font, label.Text, size, height))
			size--;
		if (size != theme)
			label.AddThemeFontSizeOverride(FontSize, size);
	}

	private static bool Fits(this Label label, Font font, string text, int size, float height)
	{
		if (height <= 0)
			return font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X <= label.Size.X;
		var wrapped = font.GetMultilineStringSize(text, HorizontalAlignment.Left, label.Size.X, size);
		int lines = Mathf.RoundToInt(wrapped.Y / font.GetHeight(size));
		return wrapped.Y + label.GetThemeConstant(LineSpacing) * (lines - 1) <= height;
	}

	/// <summary>
	/// Splits text into as few pages as fit the label's width within <paramref name="height"/> at this font size, each
	/// ending at the end of a sentence. A sentence too long for a page gets one to itself.
	/// </summary>
	public static List<string> Pages(this Label label, string text, int size, float height)
	{
		var pages = new List<string>();
		var font = label.GetThemeFont(Font);
		string page = "";
		foreach (string sentence in SentenceEnd.Split(text))
		{
			string longer = page == "" ? sentence : $"{page} {sentence}";
			if (page != "" && !label.Fits(font, longer, size, height))
			{
				pages.Add(page);
				page = sentence;
			}
			else
				page = longer;
		}
		pages.Add(page);
		return pages;
	}
}
