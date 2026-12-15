using Godot;

namespace Petal;

/// <summary>
/// A note over its parent button saying why the button can't do what it usually does, e.g. "Decline ⓘ You have no
/// flowers" (docs/SHOP.md §3, docs/CRAFTING.md §4). It repeats the button's text in the button's own colour, so the
/// button's text is blanked while it shows.
/// </summary>
public partial class ButtonNote : HBoxContainer
{
	private static readonly StringName FontColour = "font_color";

	[Export] private string _reason = "";

	private Button _button;
	private Label _text;
	private string _buttonText;

	public override void _Ready()
	{
		_button = GetParent<Button>();
		_buttonText = _button.Text;
		_text = GetNode<Label>("%Text");
		_text.Text = _buttonText;
		GetNode<Label>("%Reason").Text = _reason;
	}

	/// <summary>Shows or hides the note. Set the button's <c>Disabled</c> first, as the note takes its colour.</summary>
	public void SetShown(bool show)
	{
		Visible = show;
		_button.Text = show ? "" : _buttonText;
		_text.AddThemeColorOverride(FontColour, _button.GetThemeColor(_button.Disabled ? "font_disabled_color" : FontColour));
	}
}
