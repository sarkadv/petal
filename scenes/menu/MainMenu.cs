using Godot;

namespace Petal;

/// <summary>
/// Title screen (GAMEPLAY.md §2) with Play and Settings. The <see cref="SaveSlotsScreen"/> and
/// <see cref="SettingsScreen"/> live in this scene; Play and Settings swap them in with a short fade, Back swaps home
/// back in.
/// </summary>
public partial class MainMenu : Control
{
	private Control _home;
	private SaveSlotsScreen _saveSlots;
	private SettingsScreen _settings;
	private Control[] _screens;
	private Tween _fade;

	public override void _Ready()
	{
		_home = GetNode<Control>("%Home");
		_saveSlots = GetNode<SaveSlotsScreen>("%SaveSlots");
		_settings = GetNode<SettingsScreen>("%Settings");
		_screens = new[] { _home, _saveSlots, _settings };

		GetNode<Button>("%PlayButton").Pressed += () => ShowScreen(_saveSlots);
		GetNode<Button>("%SettingsButton").Pressed += () => ShowScreen(_settings);
		_saveSlots.BackRequested += () => ShowScreen(_home);
		_settings.BackRequested += () => ShowScreen(_home);
	}

	public override void _Notification(int what)
	{
		// Android back button/gesture: close the delete question, leave a screen, or quit from the home screen.
		if (what != NotificationWMGoBackRequest) return;
		if (_home.Visible)
			GetTree().Quit();
		else if (!Overlay.CloseTopmost(_saveSlots))
			ShowScreen(_home);
	}

	private void ShowScreen(Control screen)
	{
		foreach (var other in _screens)
			other.Visible = other == screen;

		screen.Modulate = Colors.Transparent;
		_fade?.Kill();
		_fade = CreateTween();
		_fade.TweenProperty(screen, TweenPaths.Modulate, Colors.White, 0.2f)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
	}
}
