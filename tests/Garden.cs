namespace Petal.Tests;

/// <summary>Fills today's inventory for tests that need flowers to make bouquets with. Not a suite.</summary>
public static class Garden
{
	/// <summary>
	/// Plants the starter daisies in every pot, grows them overnight (so a day passes) and harvests them all on the day
	/// they ripen: 18–36 two-star daisies.
	/// </summary>
	public static Stem HarvestDaisies(this GameState game)
	{
		var daisy = new Seed(FlowerKind.Daisy, FlowerColour.White);
		foreach (var plot in game.Plots)
		{
			game.Plant(plot, daisy);
			game.Water(plot);
		}
		game.EndDay();
		foreach (var plot in game.Plots)
			game.Harvest(plot);
		return new Stem(FlowerKind.Daisy, FlowerColour.White, 2);
	}
}
