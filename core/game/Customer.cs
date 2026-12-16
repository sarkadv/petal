using System;

namespace Petal;

/// <summary>
/// A townsperson at the shop desk (GAMEPLAY.md §5.2): what they ask for (§5.3), a budget of 1–3 coins and, for some,
/// a decoration they secretly love (§5.5). <see cref="Look"/> picks how they're drawn. A story character (§5.7) has a
/// <see cref="Visit"/>: they come with a beat of their story, or drop in as a regular.
/// </summary>
public readonly record struct Customer(Request Request, int Budget, DecorationData FavouriteDecoration, int Look)
{
	private readonly string _line;
	private readonly string _ask;

	public static int MaxBudget => GameData.Instance.BudgetCaps.Length;

	/// <summary>The most they'll pay for the bouquet itself, before their reaction and tip (§5.6).</summary>
	public int BudgetCap => GameData.Instance.BudgetCaps[Budget - 1];

	public StoryVisit Visit { get; init; }

	/// <summary>The name on their tab, translated; null for townsfolk without a story.</summary>
	public string Name { get; init; }

	/// <summary>What they say at the counter, translated: their request unless their story gives them a line.</summary>
	public string Line { get => _line ?? Request.Text; init => _line = value; }

	/// <summary>Their request in a few words for the workbench, translated.</summary>
	public string Ask { get => _ask ?? Request.Text; init => _ask = value; }

	/// <summary>What a story character pays whatever the bouquet, 0 if they can't pay (§5.7); null to pay what the review says.</summary>
	public int? FixedPay { get; init; }

	/// <summary>The coins showing in their speech bubble.</summary>
	public int CoinsOffered => FixedPay == 0 ? 0 : Budget;

	/// <summary>A random townsperson, or a regular dropping in, who looks like themselves but asks like anyone.</summary>
	public static Customer Random(GameState game, Random random, StoryVisit dropIn = null)
	{
		var data = GameData.Instance;
		var favourite = random.NextDouble() < data.FavouriteDecorationChance
			? random.Pick(data.Decorations)
			: null;
		var customer = new Customer(Request.Random(game, random), random.Next(1, MaxBudget + 1), favourite,
			dropIn?.Story.Look ?? random.Next());
		return dropIn == null ? customer : customer with
		{
			Visit = dropIn,
			Name = Language.Translate(dropIn.Speaker),
			Line = $"{Language.Translate(dropIn.Remark)} {customer.Request.Text}",
		};
	}

	/// <summary>A story character with a beat of their story; one who can't pay is judged as offering one coin.</summary>
	public static Customer ForBeat(StoryVisit visit)
	{
		var beat = visit.Beat;
		int budget = beat.Budget < 0 ? visit.Story.Budget : beat.Budget;
		return new Customer(beat.Request.ToRequest(), Math.Max(budget, 1), null, visit.Story.Look)
		{
			Visit = visit,
			Name = Language.Translate(visit.Speaker),
			Line = Language.Translate(beat.Line),
			Ask = Language.Translate(beat.Ask),
			FixedPay = beat.FixedPay > 0 ? beat.FixedPay : budget == 0 ? 0 : null,
		};
	}
}
