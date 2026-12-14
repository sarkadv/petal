using System;

namespace Petal;

/// <summary>
/// A townsperson at the shop desk (GAMEPLAY.md §5.2): what they ask for (§5.3), a budget of 1–3 coins and, for some,
/// a decoration they secretly love (§5.5). <see cref="Look"/> picks how they're drawn.
/// </summary>
public readonly record struct Customer(Request Request, int Budget, DecorationData FavouriteDecoration, int Look)
{
	public static int MaxBudget => GameData.Instance.BudgetCaps.Length;

	/// <summary>The most they'll pay for the bouquet itself, before their reaction and tip (§5.6).</summary>
	public int BudgetCap => GameData.Instance.BudgetCaps[Budget - 1];

	public static Customer Random(GameState game, Random random)
	{
		var data = GameData.Instance;
		var favourite = random.NextDouble() < data.FavouriteDecorationChance
			? random.Pick(data.Decorations)
			: null;
		return new Customer(Request.Random(game, random), random.Next(1, MaxBudget + 1), favourite, random.Next());
	}
}
