using Godot;

namespace Petal;

/// <summary>
/// Autoload that changes screen with a slide: the new screen slides in from the right while the old one slides out
/// to the left. Going back to the menu slides the other way. Taps are blocked while it runs.
/// </summary>
public partial class SceneChanger : CanvasLayer
{
	private const float SlideSeconds = 0.6f;

	private static SceneChanger _instance;

	/// <summary>A picture of the old screen, which slides out while the new one slides in.</summary>
	private TextureRect _oldScreen;
	/// <summary>Stops taps reaching either screen while they move.</summary>
	private Control _blocker;
	private bool _changing;
	private Tween _tween;

	/// <summary>Slides to the scene at <paramref name="path"/>; <paramref name="back"/> slides the other way.</summary>
	public static void GoTo(string path, bool back = false) => _instance.Change(path, back);

	/// <summary>Jumps a running slide to its end, as if it had finished.</summary>
	public static void FinishSlide() => _instance._tween?.CustomStep(SlideSeconds);

	public override void _EnterTree()
	{
		_instance = this;
		Layer = 100;
		_oldScreen = new TextureRect
		{
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = Control.MouseFilterEnum.Ignore,
		};
		_blocker = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
		_blocker.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(_oldScreen);
		AddChild(_blocker);
		_oldScreen.Hide();
		_blocker.Hide();
	}

	private async void Change(string path, bool back)
	{
		if (_changing) return;
		_changing = true;
		var viewport = GetViewport();
		var screen = viewport.GetVisibleRect().Size;
		float width = back ? -screen.X : screen.X;

		// Headless runs (the tests) have nothing drawn to take a picture of.
		var picture = viewport.GetTexture().GetImage();
		if (picture != null && !picture.IsEmpty())
		{
			_oldScreen.Texture = ImageTexture.CreateFromImage(picture);
			_oldScreen.Size = screen;
			_oldScreen.Position = Vector2.Zero;
			_oldScreen.Show();
		}
		_blocker.Show();

		GetTree().ChangeSceneToFile(path);
		await ToSignal(GetTree(), SceneTree.SignalName.SceneChanged);

		var tween = _tween = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
		tween.TweenMethod(Callable.From<float>(x => viewport.CanvasTransform = Transform2D.Identity.Translated(new Vector2(x, 0))),
			width, 0f, SlideSeconds);
		tween.TweenProperty(_oldScreen, TweenPaths.Position, new Vector2(-width, 0), SlideSeconds);
		await ToSignal(tween, Tween.SignalName.Finished);

		_tween = null;
		viewport.CanvasTransform = Transform2D.Identity;
		_oldScreen.Hide();
		_oldScreen.Texture = null;
		_blocker.Hide();
		_changing = false;
	}
}
