using Godot;

namespace Petal;

/// <summary>Helpers for buttons built in code.</summary>
public static class ButtonExtensions
{
	private static readonly StringName TextMeta = "text_without_note";
	private static readonly StringName[] IconColours =
	{
		"icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color", "icon_focus_color",
	};

	/// <summary>Tints the button's icon in every state, e.g. a white dot in a flower's colour.</summary>
	public static void SetIconTint(this Button button, Color tint)
	{
		foreach (var name in IconColours)
			button.AddThemeColorOverride(name, tint);
	}

	/// <summary>
	/// Swaps the button's text for a note child that fills it (e.g. "Decline ⓘ You have no flowers"). The note repeats
	/// the button's text itself, so the button's own text is blanked while the note shows and restored when it hides.
	/// </summary>
	public static void ShowNote(this Button button, Control note, bool show)
	{
		if (!button.HasMeta(TextMeta))
			button.SetMeta(TextMeta, button.Text);
		note.Visible = show;
		button.Text = show ? "" : button.GetMeta(TextMeta).AsString();
	}
}
