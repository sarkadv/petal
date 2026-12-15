using System;
using Godot;

namespace Petal;

/// <summary>
/// A question over the screen with a card saying what will happen and two answers: the left one (or Back, or a tap
/// outside the card) keeps things as they are, the right one goes ahead and raises <see cref="Confirmed"/>.
/// The texts are translation keys set on each instance.
/// </summary>
public partial class QuestionPrompt : Overlay
{
	public event Action Confirmed;

	[Export] private string _title;
	[Export(PropertyHint.MultilineText)] private string _text;
	[Export] private string _cancelText;
	[Export] private string _confirmText;

	public override void _Ready()
	{
		GetNode<Label>("%Title").Text = _title;
		var text = GetNode<Label>("%Text");
		text.Text = _text;
		text.Visible = !string.IsNullOrEmpty(_text);
		var cancel = GetNode<Button>("%CancelButton");
		cancel.Text = _cancelText;
		cancel.Pressed += Hide;
		var confirm = GetNode<Button>("%ConfirmButton");
		confirm.Text = _confirmText;
		confirm.Pressed += () =>
		{
			Hide();
			Confirmed?.Invoke();
		};
	}
}
