using System.Linq;

namespace Petal.Tests;

/// <summary>Fills today's inventory for tests that need flowers to make bouquets with. Not a suite.</summary>
public static class Garden
{
	/// <summary>
	/// Plants the starter daisies in every pot, grows them overnight (so a day passes) and harvests them all on the day
	/// they ripen: 18–36 two-star daisies, or one-star ones if <paramref name="late"/> leaves them a day longer.
	/// </summary>
	public static Stem HarvestDaisies(this GameState game, bool late = false)
	{
		var daisy = new Seed(FlowerKind.Daisy, FlowerColour.White);
		foreach (var plot in game.Plots)
		{
			game.Plant(plot, daisy);
			game.Water(plot);
		}
		game.EndDay();
		if (late)
			game.EndDay();
		foreach (var plot in game.Plots)
			game.Harvest(plot);
		return new Stem(FlowerKind.Daisy, FlowerColour.White, late ? 1 : 2);
	}

	/// <summary>
	/// Plants each seed in a pot of its own, the slowest first, so they all ripen on the same day, waters them every day
	/// and harvests them all on the day they ripen: 3–6 two-star stems per seed.
	/// </summary>
	public static void Grow(this GameState game, params Seed[] seeds)
	{
		var plots = game.Plots.Take(seeds.Length).ToArray();
		int planted = 0;
		for (int days = seeds.Max(s => s.Flower.GrowDays); days > 0; days--)
		{
			foreach (var seed in seeds.Where(s => s.Flower.GrowDays == days))
				game.Plant(plots[planted++], seed);
			foreach (var plot in plots)
				game.Water(plot);
			game.EndDay();
		}
		foreach (var plot in plots)
			game.Harvest(plot);
	}
}
