using System;
using Godot;

namespace Petal;

/// <summary>
/// A flower or decoration placed on the bouquet (docs/CRAFTING.md §2, §3). It can be dragged to another spot, or off the
/// bouquet to put it back.
/// </summary>
public partial class PlacedPiece : TextureRect
{
	private static readonly Vector2 FlowerSize = new(140, 140);
	/// <summary>Decorations are drawn at their art's size times this, to match the size of the bouquet.</summary>
	private const float DecorationScale = 1.25f;

	/// <summary>Let go anywhere but the bouquet.</summary>
	public event Action<PlacedPiece> DraggedOff;

	/// <summary>The stem, for a flower; null for a decoration.</summary>
	public Stem? Stem { get; private set; }
	public DecorationData Decoration { get; private set; }

	public bool IsFlower => Stem != null;

	public Vector2 Centre => Position + Size / 2;

	private bool _dragging;

	public static PlacedPiece Of(Stem stem) => Paint(new PlacedPiece { Stem = stem }, stem);
	public static PlacedPiece Of(DecorationData decoration) =>
		Paint(new PlacedPiece { Decoration = decoration }, decoration);

	/// <summary>The piece under the finger while it's carried, centred on it.</summary>
	public static Control DragPreview(Stem stem) => Centred(Paint(new TextureRect(), stem));
	public static Control DragPreview(DecorationData decoration) => Centred(Paint(new TextureRect(), decoration));

	private Control DragPreview() => Stem is { } stem ? DragPreview(stem) : DragPreview(Decoration);

	private static T Paint<T>(T picture, Stem stem) where T : TextureRect =>
		Paint(picture, stem.Flower.Picture, FlowerSize, stem.Colour.Tint());

	private static T Paint<T>(T picture, DecorationData decoration) where T : TextureRect =>
		Paint(picture, decoration.Picture, decoration.Picture.GetSize() * DecorationScale, Colors.White);

	private static T Paint<T>(T picture, Texture2D texture, Vector2 size, Color tint) where T : TextureRect
	{
		picture.Texture = texture;
		picture.SelfModulate = tint;
		picture.ExpandMode = ExpandModeEnum.IgnoreSize;
		picture.StretchMode = StretchModeEnum.KeepAspectCentered;
		picture.MouseFilter = MouseFilterEnum.Pass;
		picture.Size = size;
		return picture;
	}

	private static Control Centred(TextureRect picture)
	{
		picture.Position = -picture.Size / 2;
		var preview = new Control();
		preview.AddChild(picture);
		return preview;
	}

	public void MoveTo(Vector2 centre) => Position = centre - Size / 2;

	public override Variant _GetDragData(Vector2 atPosition)
	{
		_dragging = true;
		Modulate = Colors.Transparent;
		SetDragPreview(DragPreview());
		return this;
	}

	public override void _Notification(int what)
	{
		if (what != NotificationDragEnd || !_dragging) return;
		_dragging = false;
		Modulate = Colors.White;
		if (!IsDragSuccessful())
			DraggedOff?.Invoke(this);
	}
}
