using System.Threading.Tasks;
using System.Linq;
using GdUnit4;
using Godot;

namespace Petal.Tests;

/// <summary>Makes bouquets on the workbench over the shop (docs/CRAFTING.md) with real taps and drags. Not a suite.</summary>
public static class Workbench
{
	/// <summary>
	/// Where things are dropped, in the bouquet's own coordinates: above the wrap, about level with the rail's top, where
	/// both flowers and decorations can go.
	/// </summary>
	public static readonly Vector2 DropPoint = new(254, 300);

	/// <summary>How many coins the customer at the desk offers.</summary>
	public static int BudgetShown(this ISceneRunner runner) =>
		runner.Scene().GetNode("%Budget").GetChildren().Cast<CanvasItem>().Count(c => c.Visible);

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
