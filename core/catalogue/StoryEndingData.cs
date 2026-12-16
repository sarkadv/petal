using Godot;

namespace Petal;

/// <summary>
/// How a story ends (GAMEPLAY.md §5.7). The character either becomes a regular, who drops in now and then with one of
/// <see cref="RegularLines"/>, or is gone and never comes back.
/// </summary>
[GlobalClass]
public partial class StoryEndingData : Resource
{
	/// <summary>Like <c>ellie.home_together</c>.</summary>
	[Export] public string Id { get; set; } = "";

	[Export] public bool Gone { get; set; }

	[Export] public string[] RegularLines { get; set; } = System.Array.Empty<string>();
}
