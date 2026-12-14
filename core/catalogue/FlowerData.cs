using Godot;

namespace Petal;

/// <summary>One flower in the catalogue (GAMEPLAY.md §4.4). All flowers live in <see cref="GameData"/>.</summary>
[GlobalClass]
public partial class FlowerData : Resource
{
	[Export] public FlowerKind Kind { get; set; }

	/// <summary>English name, also the translation key.</summary>
	[Export] public string Name { get; set; } = "";

	/// <summary>English plural in lower case, also the translation key for requests that name the flower (see <see cref="Request"/>).</summary>
	[Export] public string Plural { get; set; } = "";

	[Export] public Godot.Collections.Array<FlowerColour> Colours { get; set; } = new();

	/// <summary>False for a flower in one colour, which is never named by its colour.</summary>
	public bool ComesInColours => Colours.Count > 1;

	[Export] public int GrowDays { get; set; } = 1;
	[Export] public int SeedPrice { get; set; }
	[Export] public int BaseValue { get; set; }
	/// <summary>The flower head drawn in white so it can be tinted to the stem's colour.</summary>
	[Export] public Texture2D Picture { get; set; }

	[Export] public string[] Tags { get; set; } = System.Array.Empty<string>();

	/// <summary>The tag of greenery that goes with every bouquet: it's never asked for and never counts against a request.</summary>
	public const string FillerTag = "filler";

	public bool IsFiller => System.Array.IndexOf(Tags, FillerTag) >= 0;

	/// <summary>Unlocked in a new game; the others come from seed catalogs and upgrades (§7).</summary>
	[Export] public bool UnlockedAtStart { get; set; }
}
