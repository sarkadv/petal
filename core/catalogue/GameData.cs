using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Petal;

/// <summary>
/// Balancing numbers and the flower and fertilizer catalogues, kept in <c>data/game_data.tres</c> so they can be
/// tuned without touching code (GAMEPLAY.md §9).
/// </summary>
[GlobalClass]
public partial class GameData : Resource
{
	private const string FilePath = "res://data/game_data.tres";
	private static GameData _instance;

	public static GameData Instance => _instance ??= GD.Load<GameData>(FilePath);

	[Export] public int StartingMoney { get; set; }
	[Export] public int StartingPlots { get; set; }

	/// <summary>A harvest gives a random number of stems in this range, inclusive, whatever the flower.</summary>
	[Export] public int MinHarvestStems { get; set; } = 3;
	[Export] public int MaxHarvestStems { get; set; } = 6;

	/// <summary>Seed counts keyed like <c>"Tulip:Red"</c> (see <see cref="Seed.Parse"/>).</summary>
	[Export] public Godot.Collections.Dictionary<string, int> StarterSeeds { get; set; } = new();

	/// <summary>Chance, from 0 to 1, that one Bloom fertilizer gives an extra star at harvest.</summary>
	[Export] public float BloomStarChance { get; set; } = 0.4f;
	[Export] public Godot.Collections.Array<FlowerData> Flowers { get; set; } = new();
	[Export] public Godot.Collections.Array<FertilizerData> Fertilizers { get; set; } = new();

	/// <summary>Wraps for bouquets, cheapest first: a new bouquet starts in the first one (§5.5).</summary>
	[Export] public Godot.Collections.Array<WrapData> Wraps { get; set; } = new();
	[Export] public Godot.Collections.Array<DecorationData> Decorations { get; set; } = new();

	/// <summary>The shop's opening hours, as hours of the day (§5.1).</summary>
	[Export] public int ShopOpensAt { get; set; } = 9;
	[Export] public int ShopClosesAt { get; set; } = 17;

	/// <summary>Shop clock minutes each action takes (§5.1).</summary>
	[Export] public int ArrivalMinutes { get; set; } = 30;
	[Export] public int BouquetMinutes { get; set; } = 60;
	[Export] public int DeclineMinutes { get; set; } = 10;

	/// <summary>Chance, from 0 to 1, that a customer asks for particular flowers, or for a surprise (§5.3); the rest ask for a vibe.</summary>
	[Export] public float SpecificRequestChance { get; set; } = 0.15f;
	[Export] public float SurpriseRequestChance { get; set; } = 0.15f;

	/// <summary>How many stems a specific request asks for, inclusive: from 5 to 9, the numbers <see cref="Request"/> can say.</summary>
	[Export] public int MinSpecificStems { get; set; } = 5;
	[Export] public int MaxSpecificStems { get; set; } = 7;

	/// <summary>Chance that a request is about flowers in today's inventory rather than any unlocked flower.</summary>
	[Export] public float RequestFromStockChance { get; set; } = 0.75f;

	/// <summary>Chance that a customer adds a wish for a particular wrap or decoration to their request (§5.3).</summary>
	[Export] public float WishChance { get; set; } = 0.5f;

	/// <summary>Chance that a customer secretly loves one decoration (§5.5).</summary>
	[Export] public float FavouriteDecorationChance { get; set; } = 0.5f;

	[Export] public Godot.Collections.Array<VibeLineData> VibeLines { get; set; } = new();

	/// <summary>What a customer asking for a surprise says, a translation key.</summary>
	[Export] public string SurpriseLine { get; set; } = "Surprise me!";

	/// <summary>The most a customer pays for the bouquet itself, before the reaction and tip, for a budget of 1, 2 and 3 coins (§5.6).</summary>
	[Export] public int[] BudgetCaps { get; set; } = { 15, 30, 50 };

	/// <summary>A bouquet worth at least this share of the budget cap is big enough (§5.6).</summary>
	[Export] public float FullSizeShare { get; set; } = 0.75f;

	/// <summary>Each star above the first adds this share of the flower's base value to a stem's worth.</summary>
	[Export] public float ValuePerStar { get; set; } = 0.25f;

	/// <summary>Stems averaging at least this many stars pass the quality check (§5.6).</summary>
	[Export] public float GoodQualityStars { get; set; } = 2;

	/// <summary>What each <see cref="Petal.Reaction"/> pays and tips, one row per reaction in its order.</summary>
	[Export] public Godot.Collections.Array<ReactionData> Reactions { get; set; } = new();

	/// <summary>A surprise's tip is this many times the usual one.</summary>
	[Export] public float SurpriseTipFactor { get; set; } = 2;

	/// <summary>Story characters, in the order they're met (§5.7).</summary>
	[Export] public Godot.Collections.Array<StoryData> Stories { get; set; } = new();

	/// <summary>
	/// The day's story character comes in as one of the first this many customers, at random, so closing early rarely
	/// leaves them out.
	/// </summary>
	[Export] public int StoryArrivals { get; set; } = 4;

	/// <summary>Chance that any other customer is a regular, a character whose story is over, dropping in.</summary>
	[Export] public float RegularVisitChance { get; set; } = 0.15f;

	/// <summary>What a story character says after a bouquet that doesn't fit, unless the beat has its own reply.</summary>
	[Export] public string PoorReply { get; set; } = "Thank you. It's not quite what I pictured, but thank you.";

	/// <summary>What a story character says when declined and their beat waits, unless the beat has its own reply.</summary>
	[Export] public string WaitReply { get; set; } = "That's alright. I'll come back another day.";

	private Dictionary<FlowerKind, FlowerData> _flowersByKind;
	private Dictionary<FertilizerKind, FertilizerData> _fertilizersByKind;
	private Dictionary<WrapKind, WrapData> _wrapsByKind;
	private Dictionary<DecorationKind, DecorationData> _decorationsByKind;

	public FlowerData Flower(FlowerKind kind) => (_flowersByKind ??= Flowers.ToDictionary(f => f.Kind))[kind];

	public FertilizerData Fertilizer(FertilizerKind kind) =>
		(_fertilizersByKind ??= Fertilizers.ToDictionary(f => f.Kind))[kind];

	public WrapData Wrap(WrapKind kind) => (_wrapsByKind ??= Wraps.ToDictionary(w => w.Kind))[kind];

	public ReactionData Reaction(Reaction reaction) => Reactions[(int)reaction];

	public DecorationData Decoration(DecorationKind kind) =>
		(_decorationsByKind ??= Decorations.ToDictionary(d => d.Kind))[kind];
}
