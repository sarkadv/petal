namespace Petal;

/// <summary>
/// Asks before leaving a day for the main menu, as the day will start over from its saved morning (GAMEPLAY.md §2).
/// </summary>
public partial class LeavePrompt : QuestionPrompt
{
	public override void _Ready()
	{
		base._Ready();
		Confirmed += () => SceneChanger.GoTo(Scenes.MainMenu, back: true);
	}
}
