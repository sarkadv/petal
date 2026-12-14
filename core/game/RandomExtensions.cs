using System;
using System.Collections.Generic;

namespace Petal;

/// <summary>Random choices shared by the game's rules and screens.</summary>
public static class RandomExtensions
{
	public static T Pick<T>(this Random random, IReadOnlyList<T> items) => items[random.Next(items.Count)];
}
