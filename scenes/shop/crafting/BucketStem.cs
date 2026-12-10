using Godot;

namespace Petal;

/// <summary>
/// A stem in the bucket beside the workbench (docs/CRAFTING.md §3): an inventory item that's dragged sideways onto the
/// bouquet. Dragging it up or down scrolls the bucket instead.
/// </summary>
public partial class BucketStem : InventoryItem
{
	private readonly SidewaysDrag _drag = new();

	/// <summary>Shows the flower with its name (its colour is in the picture). Call once it's in the tree.</summary>
	public void SetStem(Stem stem) => SetItem(stem, 0, Tr(stem.Flower.Name));

	/// <summary>How many are left in the bucket, greyed out when none of them can go in the bouquet.</summary>
	public void Refresh(int left, bool canAdd)
	{
		SetCount(left);
		this.ShowAvailable(canAdd);
	}

	public override void _GuiInput(InputEvent input) =>
		_drag.Feed(this, input, this, () => PlacedPiece.DragPreview(Stem));
}
