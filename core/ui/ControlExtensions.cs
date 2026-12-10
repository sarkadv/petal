using Godot;

namespace Petal;

/// <summary>Small animations and looks shared by screens.</summary>
public static class ControlExtensions
{
	private static readonly StringName BounceTween = "bounce_tween";
	private static readonly Color Faded = new(1, 1, 1, 0.45f);

	/// <summary>A quick bounce to show something worked or arrived, e.g. a pot after a tool (GREENHOUSE.md §4).</summary>
	public static void Bounce(this Control control, float size = 1.05f, float delay = 0f)
	{
		if (control.HasMeta(BounceTween))
			control.GetMeta(BounceTween).As<Tween>().Kill();
		control.PivotOffset = control.Size / 2;
		var tween = control.CreateTween();
		tween.TweenInterval(delay);
		tween.TweenProperty(control, TweenPaths.Scale, new Vector2(size, size), 0.08f);
		tween.TweenProperty(control, TweenPaths.Scale, Vector2.One, 0.12f);
		control.SetMeta(BounceTween, tween);
	}

	/// <summary>Greys the control out when what it offers can't be had right now.</summary>
	public static void ShowAvailable(this Control control, bool available) =>
		control.Modulate = available ? Colors.White : Faded;

	/// <summary>Removes and frees all the node's children.</summary>
	public static void ClearChildren(this Node node)
	{
		foreach (var child in node.GetChildren())
		{
			node.RemoveChild(child);
			child.QueueFree();
		}
	}
}
