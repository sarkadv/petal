using System.Collections.Generic;
using System.Linq;

namespace Petal.Tests;

/// <summary>Requests for tests that go through everything a customer can ask for. Not a suite.</summary>
public static class Requests
{
	/// <summary>A specific request for this many of every flower in every colour, greenery left out.</summary>
	public static IEnumerable<Request> EverySpecific(int count) =>
		GameData.Instance.Flowers.Where(f => !f.IsFiller)
			.SelectMany(f => f.Colours.Select(c => Request.Specific(f.Kind, c, count)));
}
