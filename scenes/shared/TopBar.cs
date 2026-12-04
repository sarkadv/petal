using System;
using Godot;

namespace Petal;

/// <summary>
/// The bar along the top of the greenhouse and the shop (GREENHOUSE.md §2, SHOP.md §3): Back, the day on the
/// chalkboard, the inventory basket with its count, and the wallet. Stems and coins still flying to the basket or the
/// wallet aren't counted until they land.
/// </summary>
public partial class TopBar : Control
{
	/// <summary>Each screen decides what Back does.</summary>
	public event Action BackPressed;

	[Export] private Inventory _inventory;

	private GameState _game;
	private CountBadge _inventoryBadge;
	private Label _moneyLabel;
	private int _stemsInFlight;
	private int _coinsInFlight;

	/// <summary>The inventory button, where harvested flowers fly to.</summary>
	public Button Basket { get; private set; }
	public Control Wallet { get; private set; }
	/// <summary>Where paid coins fly to.</summary>
	public Control WalletCoin { get; private set; }

	public override void _Ready()
	{
		_game = GameState.Current;
		_inventoryBadge = GetNode<CountBadge>("%InventoryBadge");
		_moneyLabel = GetNode<Label>("%MoneyLabel");
		Basket = GetNode<Button>("%InventoryButton");
		Wallet = GetNode<Control>("%Wallet");
		WalletCoin = GetNode<Control>("%WalletCoin");

		// Set once: the shop keeps showing its day behind the summary after the day has ended.
		GetNode<Label>("%DayLabel").Text = string.Format(Tr("Day {0}"), _game.Day);
		GetNode<Button>("%BackButton").Pressed += () => BackPressed?.Invoke();
		Basket.Pressed += () => _inventory.Open(_game.Inventory);

		_game.Changed += Refresh;
		Refresh();
	}

	public override void _ExitTree()
	{
		_game.Changed -= Refresh;
	}

	public void HoldStems(int stems)
	{
		_stemsInFlight += stems;
		UpdateBadge();
	}

	public void LandStem()
	{
		_stemsInFlight--;
		UpdateBadge();
	}

	public void HoldCoins(int coins)
	{
		_coinsInFlight += coins;
		UpdateMoney();
	}

	public void LandCoins(int coins)
	{
		_coinsInFlight -= coins;
		UpdateMoney();
	}

	private void Refresh()
	{
		UpdateMoney();
		UpdateBadge();
	}

	private void UpdateMoney() => _moneyLabel.Text = (_game.Money - _coinsInFlight).ToString();

	private void UpdateBadge() => _inventoryBadge.SetCount(_game.InventoryCount - _stemsInFlight);
}
