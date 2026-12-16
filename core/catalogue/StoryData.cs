using System.Linq;
using Godot;

namespace Petal;

/// <summary>
/// One story character (GAMEPLAY.md §5.7): who they are, when they first come in (their gate), and their story as
/// beats that lead to one another and end in one of a few endings. All stories live in <see cref="GameData"/>, in the
/// order characters are met; each has a file in <c>data/stories/</c>. Text is translation keys from
/// <c>localization/stories.csv</c>.
/// </summary>
[GlobalClass]
public partial class StoryData : Resource
{
	[Export] public string Id { get; set; } = "";

	/// <summary>Shown on the name tab above their speech bubble.</summary>
	[Export] public string Name { get; set; } = "";

	/// <summary>Picks how they're drawn, as <see cref="Customer.Look"/> does, so they always look the same.</summary>
	[Export] public int Look { get; set; }

	/// <summary>Coins they offer, unless a beat says otherwise; 0 when they can't pay.</summary>
	[Export] public int Budget { get; set; } = 1;

	/// <summary>The gate: the first day they can come in…</summary>
	[Export] public int EarliestDay { get; set; } = 1;

	/// <summary>…once these flowers are unlocked, so they only ask for flowers the player can grow…</summary>
	[Export] public Godot.Collections.Array<FlowerKind> NeedsFlowers { get; set; } = new();

	/// <summary>…and once another character has been past this beat (its id); empty for none.</summary>
	[Export] public string AfterBeat { get; set; } = "";

	/// <summary>The story starts at the first one.</summary>
	[Export] public Godot.Collections.Array<StoryBeatData> Beats { get; set; } = new();

	[Export] public Godot.Collections.Array<StoryEndingData> Endings { get; set; } = new();

	public StoryBeatData Beat(string id) => Beats.FirstOrDefault(b => b.Id == id);

	public StoryEndingData Ending(string id) => Endings.FirstOrDefault(e => e.Id == id);
}
