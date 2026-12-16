using Godot;

namespace Petal;

/// <summary>
/// A story beat's request as it's stored (GAMEPLAY.md §5.7), made into a <see cref="Petal.Request"/> to judge the
/// bouquet: tags for a vibe; the flower, colour and count for a specific request. The request's own text is never
/// shown (the beat's line and ask are), so a specific one can ask for any number of stems.
/// </summary>
[GlobalClass]
public partial class StoryRequest : Resource
{
	[Export] public RequestKind Kind { get; set; }
	[Export] public string[] Tags { get; set; } = System.Array.Empty<string>();
	[Export] public FlowerKind Flower { get; set; }
	[Export] public FlowerColour Colour { get; set; }
	[Export] public int Count { get; set; }

	public Request ToRequest() => new(Kind, "", Tags, Flower, Colour, Count);
}
