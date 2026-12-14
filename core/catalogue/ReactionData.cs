using Godot;

namespace Petal;

/// <summary>
/// One row of the reaction table (GAMEPLAY.md §5.6): how much a customer with this <see cref="Reaction"/> pays and
/// tips. All rows live in <see cref="GameData"/>, one per reaction in its order.
/// </summary>
[GlobalClass]
public partial class ReactionData : Resource
{
	/// <summary>What the bouquet's value, up to the budget cap, is multiplied by.</summary>
	[Export] public float Multiplier { get; set; } = 1;

	/// <summary>The tip, as a share of the bouquet's value up to the budget cap.</summary>
	[Export] public float TipShare { get; set; }
}
