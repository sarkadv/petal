using Godot;

namespace Petal;

/// <summary>
/// One item in the <see cref="Inventory"/> (GREENHOUSE.md §2), a flower in one colour and quality: the flower in its
/// colour, a star per quality level (GAMEPLAY.md §4.4), the colour's name and how many there are.
/// </summary>
public partial class InventoryItem : Control
{
	public Stem Stem { get; private set; }

	/// <summary>Call once it's in the tree. The caption is the colour's name unless another is given.</summary>
	public void SetItem(Stem stem, int count, string caption = null)
	{
		Stem = stem;
		var flower = GetNode<TextureRect>("%Flower");
		flower.Texture = stem.Flower.Picture;
		flower.SelfModulate = stem.Colour.Tint();
		var stars = GetNode<TextureRect>("%Stars");
		var star = stars.Texture.GetSize();
		stars.CustomMinimumSize = new Vector2(star.X * stem.Quality, star.Y);
		var label = GetNode<Label>("%Caption");
		label.Text = caption ?? stem.Colour.DisplayName();
		label.ShrinkToFit();
		SetCount(count);
	}

	public void SetCount(int count) => GetNode<CountBadge>("%Badge").SetCount(count);
}
