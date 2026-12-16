using System.Threading.Tasks;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>
/// Makes bouquets (docs/CRAFTING.md): on the workbench over the shop with real taps and drags, or straight on a
/// <see cref="Bouquet"/> for rules tests. Not a suite.
/// </summary>
public static class Workbench
{
	/// <summary>
	/// Where things are dropped, in the bouquet's own coordinates: above the wrap, about level with the rail's top, where
	/// both flowers and decorations can go.
	/// </summary>
	public static readonly Vector2 DropPoint = new(254, 300);

	/// <summary>Puts this many of the stem in the bouquet, each of which must go in.</summary>
	public static void AddStems(this Bouquet bouquet, Stem stem, int count)
	{
		for (int i = 0; i < count; i++)
			AssertThat(bouquet.Add(stem)).IsTrue();
	}

	/// <summary>
	/// Serves the customer at the desk a bouquet of up to this many of the stem, as many as are in stock; returns their
	/// review, or null if it can't be served.
	/// </summary>
	public static Review ServeStems(this ShopDay day, GameState game, Stem stem, int count = 1)
	{
		var bouquet = new Bouquet(game);
		for (int i = 0; i < count; i++)
			bouquet.Add(stem);
		return day.Serve(bouquet);
	}

	/// <summary>How many coins the customer at the desk offers, in the speech bubble or another budget on screen.</summary>
	public static int BudgetShown(this ISceneRunner runner, string budget = "%Budget") =>
		runner.Scene().GetNode(budget).GetChildren().Cast<CanvasItem>().Count(c => c.Visible);

	/// <summary>Taps one of the workbench's steps (WrapStep, FlowersStep, ExtrasStep).</summary>
	public static async Task ShowStep(this ISceneRunner runner, string step)
	{
		await runner.Tap(runner.Scene().GetNode<Button>($"%Crafting/%{step}"));
		await runner.AwaitIdleFrame();
	}

	/// <summary>Opens the bucket and drags its first stem onto the bouquet at <see cref="DropPoint"/>.</summary>
	public static Task DragFirstStemIn(this ISceneRunner runner) => runner.DragIn("FlowersStep", 0);

	/// <summary>Opens a step and drags the rail's item at <paramref name="index"/> onto the bouquet at <see cref="DropPoint"/>.</summary>
	public static async Task DragIn(this ISceneRunner runner, string step, int index)
	{
		await runner.ShowStep(step);
		var shop = runner.Scene();
		var item = shop.GetNode<Container>("%Crafting/%Rail").GetChild<Control>(index);
		var bouquet = shop.GetNode<Control>("%Crafting/%Bouquet");
		await runner.Drag(item, bouquet.GetGlobalRect().Position + DropPoint - item.GetGlobalRect().GetCenter());
	}

	/// <summary>Gives the customer at the desk a one-stem bouquet in brown paper.</summary>
	public static async Task ServeABouquet(this ISceneRunner runner)
	{
		var shop = runner.Scene();
		await runner.Tap(shop.GetNode<Button>("%AcceptButton"));
		await runner.DragFirstStemIn();
		await runner.Tap(shop.GetNode<Button>("%Crafting/%HandOverButton"));
	}
}
