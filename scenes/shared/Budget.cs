using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Petal;

/// <summary>
/// A customer's budget as gold coins (GAMEPLAY.md §5.3), in the shop's speech bubble and on the workbench's request
/// strip. The scene holds one coin; it's copied up to the largest budget, and as many show as the customer offers.
/// </summary>
public partial class Budget : HBoxContainer
{
	public override void _Ready()
	{
		var coin = GetChild(0);
		for (int i = 1; i < Customer.MaxBudget; i++)
			AddChild(coin.Duplicate());
	}

	/// <summary>The coins showing, one per budget point.</summary>
	public IEnumerable<Control> Coins => GetChildren().OfType<Control>().Where(c => c.Visible);

	public void SetBudget(int budget)
	{
		for (int i = 0; i < GetChildCount(); i++)
			GetChild<CanvasItem>(i).Visible = i < budget;
	}
}
