using System.Threading.Tasks;
using GdUnit4;
using static GdUnit4.Assertions;
using Godot;

namespace Petal.Tests;

/// <summary>
/// Taps, holds and drags on screen with real mouse input, as a player would. Events go straight to the scene's viewport in
/// its own (720×1280 layout) coordinates, so they land where a control is drawn whatever the window size.
/// </summary>
public static class Touch
{
	private const uint HoldMillis = (uint)(Greenhouse.HoldSeconds * 1000) + 200;

	/// <summary>Waits, up to five seconds, for the control to show, as after an animation.</summary>
	public static async Task AwaitVisible(this ISceneRunner runner, Control control)
	{
		for (int i = 0; i < 100 && !control.Visible; i++)
			await runner.AwaitMillis(50);
		AssertThat(control.Visible).IsTrue();
	}

	public static Task Tap(this ISceneRunner runner, Control target) =>
		runner.TapAt(target.GetGlobalRect().GetCenter());

	public static async Task TapAt(this ISceneRunner runner, Vector2 position)
	{
		Press(runner, position, true);
		Press(runner, position, false);
		await runner.AwaitInputProcessed();
	}

	public static async Task Hold(this ISceneRunner runner, Control target)
	{
		var position = target.GetGlobalRect().GetCenter();
		Press(runner, position, true);
		await runner.AwaitInputProcessed();
		await runner.AwaitMillis(HoldMillis);
		Press(runner, position, false);
		await runner.AwaitInputProcessed();
	}

	/// <summary>Presses on the target, slides by <paramref name="by"/> in a few steps and lets go.</summary>
	public static async Task Drag(this ISceneRunner runner, Control target, Vector2 by)
	{
		const int steps = 5;
		// Scroll containers only follow drags on a touchscreen; this makes them follow the mouse as they would a finger.
		bool emulating = Input.EmulateTouchFromMouse;
		Input.EmulateTouchFromMouse = true;
		var from = target.GetGlobalRect().GetCenter();
		Press(runner, from, true);
		await runner.AwaitInputProcessed();
		for (int i = 1; i <= steps; i++)
		{
			var position = from + by * i / steps;
			var motion = new InputEventMouseMotion
			{
				ButtonMask = MouseButtonMask.Left,
				Position = position,
				GlobalPosition = position,
				Relative = by / steps,
			};
			runner.Scene().GetViewport().PushInput(motion, true);
			await runner.AwaitInputProcessed();
		}
		await MoveMouse(runner, from + by);
		Press(runner, from + by, false);
		await runner.AwaitInputProcessed();
		Input.EmulateTouchFromMouse = emulating;
	}

	/// <summary>
	/// Moves Godot's own idea of where the mouse is, which events pushed straight to the viewport leave alone. Godot reads
	/// it to work out where a dragged item is dropped.
	/// </summary>
	private static async Task MoveMouse(ISceneRunner runner, Vector2 position)
	{
		var onScreen = runner.Scene().GetViewport().GetScreenTransform() * position;
		Input.ParseInputEvent(new InputEventMouseMotion { Position = onScreen, GlobalPosition = onScreen });
		Input.FlushBufferedEvents();
		await runner.AwaitInputProcessed();
	}

	private static void Press(ISceneRunner runner, Vector2 position, bool down)
	{
		var press = new InputEventMouseButton
		{
			ButtonIndex = MouseButton.Left,
			ButtonMask = down ? MouseButtonMask.Left : 0,
			Pressed = down,
			Position = position,
			GlobalPosition = position,
		};
		runner.Scene().GetViewport().PushInput(press, true);
	}
}
