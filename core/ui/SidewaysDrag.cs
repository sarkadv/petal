using System;
using Godot;

namespace Petal;

/// <summary>
/// Picks something up out of a scrolling column when the finger moves sideways from where it pressed, so moving up or
/// down still scrolls the column (docs/CRAFTING.md §3). Feed it the control's input.
/// </summary>
public class SidewaysDrag
{
	private const float Distance = 16f;

	private Vector2? _pressedAt;

	/// <summary>Starts dragging <paramref name="data"/> out of <paramref name="owner"/> once the press turns into a sideways drag.</summary>
	public void Feed(Control owner, InputEvent input, Variant data, Func<Control> preview)
	{
		if (!Starts(input)) return;
		owner.ForceDrag(data, preview());
		owner.AcceptEvent();
	}

	/// <summary>True once, on the motion that turns the press into a drag.</summary>
	private bool Starts(InputEvent input)
	{
		switch (input)
		{
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } button:
				_pressedAt = button.Pressed ? button.Position : null;
				return false;
			case InputEventMouseMotion motion when _pressedAt is { } from:
				var moved = motion.Position - from;
				if (Mathf.Abs(moved.X) <= Distance || Mathf.Abs(moved.X) <= Mathf.Abs(moved.Y))
					return false;
				_pressedAt = null;
				return true;
			default:
				return false;
		}
	}
}
