using Godot;

namespace Petal;

/// <summary>
/// Pictures flying along a curve over a screen: harvested flowers to the basket (GREENHOUSE.md §4) and a customer's
/// coins to the wallet (SHOP.md §3).
/// </summary>
public static class Flight
{
	/// <summary>How long anything flying takes to fade in before it moves.</summary>
	public const float FadeInSeconds = 0.05f;

	/// <summary>
	/// After <paramref name="delay"/>, the sprite shows at <paramref name="from"/> and moves to <paramref name="to"/>
	/// along a curve pulled <paramref name="lift"/> upwards (its highest point is half that above the straight line).
	/// </summary>
	public static Tween Fly(Control sprite, Vector2 from, Vector2 to, float lift, float delay, float seconds,
		Tween.EaseType ease)
	{
		var bend = (from + to) / 2 + Vector2.Up * lift;
		SetCentre(sprite, from);
		var tween = sprite.CreateTween();
		tween.TweenInterval(delay);
		tween.TweenProperty(sprite, TweenPaths.ModulateAlpha, 1f, FadeInSeconds);
		// A quadratic Bézier curve: as t goes 0 → 1 it sets off from `from` towards `bend`, then curves into `to`.
		Vector2 Curve(float t) => from.Lerp(bend, t).Lerp(bend.Lerp(to, t), t);
		tween.TweenMethod(Callable.From<float>(t => SetCentre(sprite, Curve(t))), 0f, 1f, seconds)
			.SetTrans(Tween.TransitionType.Quad).SetEase(ease);
		return tween;
	}

	/// <summary>Where the middle of <paramref name="control"/> is on <paramref name="layer"/>, wherever it sits in the scene.</summary>
	public static Vector2 CentreOn(Control layer, Control control)
	{
		// Its middle in the game's global coordinates, the same for every node...
		var global = control.GetGlobalRect().GetCenter();
		// ...turned into the layer's own coordinates, by undoing the layer's position and scale.
		return layer.GetGlobalTransform().AffineInverse() * global;
	}

	public static void SetCentre(Control control, Vector2 centre) => control.Position = centre - control.Size / 2;

	/// <summary>A new picture of <paramref name="texture"/> on <paramref name="layer"/>, hidden until it flies.</summary>
	public static TextureRect Sprite(Control layer, Texture2D texture, Vector2 size, Color? tint = null) =>
		Add(layer, Picture(texture, tint ?? Colors.White), size);

	/// <summary>Puts the sprite on the layer, hidden until its animation shows it.</summary>
	public static TextureRect Add(Control layer, TextureRect sprite, Vector2 size)
	{
		sprite.Modulate = Colors.Transparent;
		layer.AddChild(sprite);
		sprite.Size = size;
		sprite.PivotOffset = size / 2;
		return sprite;
	}

	private static TextureRect Picture(Texture2D texture, Color tint) => new()
	{
		Texture = texture,
		// Can be given any size, not only the art's own.
		ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
		// The art is scaled to fit that size without being squashed.
		StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
		// Taps go straight through to whatever is underneath.
		MouseFilter = Control.MouseFilterEnum.Ignore,
		// Tints the art: its colours are multiplied by this, so white leaves it as drawn. Fading in and out uses
		// Modulate instead, so the tint and the fade don't overwrite each other.
		SelfModulate = tint,
	};
}
