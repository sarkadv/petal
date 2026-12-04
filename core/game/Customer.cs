using System;

namespace Petal;

/// <summary>
/// A townsperson at the shop desk (GAMEPLAY.md §5.2). Placeholder until real requests exist (§5.3): they say a
/// <see cref="Line"/> and bring a budget of 1–3 coins. <see cref="Look"/> picks how they're drawn.
/// </summary>
public readonly record struct Customer(string Line, int Budget, int Look)
{
	public const int MaxBudget = 3;

	/// <summary>What they pay for a bouquet: a placeholder amount per budget coin until satisfaction is scored (§5.6).</summary>
	public int Payment => Budget * GameData.Instance.PaymentPerBudgetCoin;

	public static Customer Random(Random random)
	{
		var lines = GameData.Instance.CustomerLines;
		return new Customer(lines[random.Next(lines.Length)], random.Next(1, MaxBudget + 1), random.Next());
	}
}
