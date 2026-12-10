using System.Linq;
using Godot;

namespace Petal;

/// <summary>
/// The bouquet on the workbench (docs/CRAFTING.md §2, §3). Flowers and decorations stay where they're dropped: flowers
/// in the space above the wrap, with their stems drawn down to the wrap's tie and the wrap in front of them;
/// decorations anywhere on the bouquet, wrap included, on top.
/// </summary>
public partial class BouquetView : Control
{
	/// <summary>The stems drawn from each flower down to the tie.</summary>
	[Export] private Color _stemColour;
	[Export] private float _stemWidth;

	/// <summary>Where the middle of a flower can be dropped.</summary>
	[Export] private Rect2 _flowerArea;
	/// <summary>Where the middle of a decoration can be dropped.</summary>
	[Export] private Rect2 _decorationArea;
	/// <summary>Where the stems meet, at the wrap's tie.</summary>
	[Export] private Vector2 _tie;

	private Bouquet _bouquet;
	private Control _flowers;
	private Control _decorations;
	private TextureRect _wrap;

	public override void _Ready()
	{
		_flowers = GetNode<Control>("%Flowers");
		_decorations = GetNode<Control>("%Decorations");
		_wrap = GetNode<TextureRect>("%Wrap");
	}

	/// <summary>Starts showing a new bouquet, with nothing on it yet.</summary>
	public void Arrange(Bouquet bouquet)
	{
		_bouquet = bouquet;
		_flowers.ClearChildren();
		_decorations.ClearChildren();
		Refresh();
	}

	public void Refresh()
	{
		_wrap.Texture = _bouquet.Wrap.Picture;
		QueueRedraw();
	}

	public override bool _CanDropData(Vector2 atPosition, Variant data) => data.AsGodotObject() switch
	{
		PlacedPiece => true,
		BucketStem item => _bouquet.CanAdd(item.Stem),
		DecorationData decoration => _bouquet.CanAdd(decoration),
		_ => false,
	};

	public override void _DropData(Vector2 atPosition, Variant data)
	{
		switch (data.AsGodotObject())
		{
			case BucketStem item when _bouquet.Add(item.Stem):
				Place(PlacedPiece.Of(item.Stem), atPosition);
				break;
			case DecorationData decoration when _bouquet.Add(decoration):
				Place(PlacedPiece.Of(decoration), atPosition);
				break;
			case PlacedPiece piece:
				Move(piece, atPosition);
				break;
		}
	}

	private void Place(PlacedPiece piece, Vector2 at)
	{
		piece.DraggedOff += PutBack;
		(piece.IsFlower ? _flowers : _decorations).AddChild(piece);
		Move(piece, at);
	}

	/// <summary>Moves the piece to the nearest spot it's allowed and puts it on top of its layer.</summary>
	private void Move(PlacedPiece piece, Vector2 at)
	{
		var area = piece.IsFlower ? _flowerArea : _decorationArea;
		piece.MoveTo(at.Clamp(area.Position, area.End));
		piece.GetParent().MoveChild(piece, -1);
		QueueRedraw();
	}

	private void PutBack(PlacedPiece piece)
	{
		piece.GetParent().RemoveChild(piece);
		piece.QueueFree();
		if (piece.Stem is { } stem)
			_bouquet.Remove(stem);
		else
			_bouquet.Remove(piece.Decoration);
	}

	/// <summary>The flowers' stems, behind them and the wrap.</summary>
	public override void _Draw()
	{
		foreach (var piece in _flowers.GetChildren().OfType<PlacedPiece>())
			DrawLine(piece.Centre, _tie, _stemColour, _stemWidth, true);
	}
}
