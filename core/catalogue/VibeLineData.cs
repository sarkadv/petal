using Godot;

namespace Petal;

/// <summary>
/// Something a customer can say when they ask for a mood or an occasion rather than particular flowers (GAMEPLAY.md
/// §5.3): the line, and the flower tags a bouquet should have to suit it. All lines live in <see cref="GameData"/>.
/// </summary>
[GlobalClass]
public partial class VibeLineData : Resource
{
	/// <summary>English text, also the translation key.</summary>
	[Export] public string Line { get; set; } = "";

	[Export] public string[] Tags { get; set; } = System.Array.Empty<string>();
}
