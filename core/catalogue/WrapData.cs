using Godot;

namespace Petal;

/// <summary>
/// One wrap for bouquets (GAMEPLAY.md §5.5): what it costs and how it looks. All wraps live in
/// <see cref="GameData"/>; the first one is where every bouquet starts.
/// </summary>
[GlobalClass]
public partial class WrapData : Resource
{
	[Export] public WrapKind Kind { get; set; }

	/// <summary>English name, also the translation key.</summary>
	[Export] public string Name { get; set; } = "";

	[Export] public int Price { get; set; }

	public bool IsFree => Price == 0;

	/// <summary>The wrap as drawn around the bouquet on the workbench, also shown on its card.</summary>
	[Export] public Texture2D Picture { get; set; }
}
