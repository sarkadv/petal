using System;
using Godot;

namespace Petal;

/// <summary>
/// A wrap or a decoration on the rail beside the workbench (docs/CRAFTING.md §3): its picture, name and price. Greyed out when it can't be chosen. A wrap is tapped; a decoration
/// is dragged sideways onto the bouquet.
/// </summary>
public partial class ChoiceCard : Button
{
	private readonly SidewaysDrag _drag = new();
	private GodotObject _dragData;
	private Func<Control> _dragPreview;

	public void SetChoice(Texture2D picture, string name, int price)
	{
		GetNode<TextureRect>("%Picture").Texture = picture;
		GetNode<Label>("%Name").Text = name;
		GetNode<Control>("%Coin").Visible = price > 0;
		GetNode<Label>("%Price").Text = price > 0 ? price.ToString() : Tr("Free");
	}

	/// <summary>Makes the card something to drag out rather than tap.</summary>
	public void MakeDraggable(GodotObject data, Func<Control> preview)
	{
		ToggleMode = false;
		_dragData = data;
		_dragPreview = preview;
	}

	public void Refresh(bool chosen, bool available)
	{
		SetPressedNoSignal(chosen);
		Disabled = !available;
		this.ShowAvailable(available);
	}

	public override void _GuiInput(InputEvent input)
	{
		if (_dragData != null)
			_drag.Feed(this, input, _dragData, _dragPreview);
	}
}
