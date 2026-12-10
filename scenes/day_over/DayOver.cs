using Godot;

namespace Petal;

/// <summary>
/// The screen between closing the shop and the next morning (GAMEPLAY.md §6, docs/SHOP.md §4): which day it was, how
/// many customers were served and what they paid. Next day, or Back, goes to the greenhouse.
/// </summary>
public partial class DayOver : Control
{
	public override void _Ready()
	{
		var game = GameState.Current;
		// Launched directly, before any shop day: an empty yesterday.
		var day = game.LastDay ?? new DayResult(game.Day, 0, 0);
		GetNode<Label>("%SummaryTitle").Text = string.Format(Tr("Day {0} is over"), day.Day);
		GetNode<Label>("%ServedLabel").Text = string.Format(Tr("Customers served: {0}"), day.CustomersServed);
		GetNode<Label>("%EarnedLabel").Text = day.Earned.ToString();
		GetNode<Button>("%NextDayButton").Pressed += NextDay;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationWMGoBackRequest)
			NextDay();
	}

	private void NextDay() => SceneChanger.GoTo(Scenes.Greenhouse);
}
