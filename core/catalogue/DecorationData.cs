using Godot;

namespace Petal;

/// <summary>One decoration for bouquets (GAMEPLAY.md §5.5). All decorations live in <see cref="GameData"/>.</summary>
[GlobalClass]
public partial class DecorationData : Resource
{
	[Export] public DecorationKind Kind { get; set; }

	/// <summary>English name, also the translation key.</summary>
	[Export] public string Name { get; set; } = "";

	/// <summary>What each one put on a bouquet costs.</summary>
	[Export] public int Price { get; set; }

	/// <summary>Shown on its card and, at its own size, wherever it's placed on the bouquet.</summary>
	[Export] public Texture2D Picture { get; set; }
}
