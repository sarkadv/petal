using System;
using System.Globalization;
using Godot;

namespace Petal;

/// <summary>
/// One save slot on the <see cref="SaveSlotsScreen"/> (GAMEPLAY.md §2). An empty slot is a dashed New game button.
/// A saved one is a card showing the day on a small chalkboard, the money and when it was last played, with a round
/// play button that continues the game and a round bin button on its corner to delete it.
/// </summary>
public partial class SaveSlotCard : Control
{
	public event Action NewGamePressed;
	public event Action ContinuePressed;
	public event Action DeletePressed;

	// Month names are translated in the CSV rather than taken from .NET cultures, which phones may not ship.
	private static readonly string[] Months =
	{
		"January", "February", "March", "April", "May", "June",
		"July", "August", "September", "October", "November", "December",
	};

	public override void _Ready()
	{
		GetNode<Button>("%NewGameButton").Pressed += () => NewGamePressed?.Invoke();
		GetNode<Button>("%ContinueButton").Pressed += () => ContinuePressed?.Invoke();
		GetNode<Button>("%DeleteButton").Pressed += () => DeletePressed?.Invoke();
	}

	/// <summary>Shows a saved game, or an empty slot when <paramref name="save"/> is null.</summary>
	public void ShowSave(GameSave save)
	{
		GetNode<Control>("%NewGameButton").Visible = save == null;
		GetNode<Control>("%Card").Visible = save != null;
		if (save == null) return;

		var time = save.SavedAt;
		GetNode<Label>("%DayLabel").Text = save.Day.ToString();
		GetNode<Label>("%MoneyLabel").Text = save.Money.ToString();
		GetNode<Label>("%PlayedLabel").Text = string.Format(Tr("Last played {0} {1}, {2}"),
			time.Day, Tr(Months[time.Month - 1]), time.ToString("HH:mm", CultureInfo.InvariantCulture));
	}
}
