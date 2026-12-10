using System;
using Godot;

namespace Petal;

/// <summary>
/// The bar along the top of the greenhouse and the shop (GREENHOUSE.md §2, SHOP.md §3): Back, the day on the
/// chalkboard, the inventory basket with its count, and the wallet. Stems and coins still flying to the basket or the
/// wallet aren't counted until they land; the wallet bounces as they do, and shows money spent or got back ("−2", "+2").
/// </summary>
public partial class TopBar : Control
{
	/// <summary>Each screen decides what Back does.</summary>
	public event Action BackPressed;

	private const float WalletBounce = 1.15f;
	/// <summary>How far the "−2" / "+2" by the wallet drifts as it fades.</summary>
	private const float ChangeDrift = 36f;
	private const float ChangeSeconds = 0.9f;

	[Export] private Inventory _inventory;

	private GameState _game;
	private CountBadge _inventoryBadge;
	private Label _moneyLabel;
	private Control _wallet;
	private int _stemsInFlight;
	private int _coinsInFlight;

	/// <summary>The inventory button, where harvested flowers fly to.</summary>
	public Button Basket { get; private set; }
	/// <summary>Where paid coins fly to.</summary>
	public Control WalletCoin { get; private set; }

	public override void _Ready()
	{
		_game = GameState.Current;
		_inventoryBadge = GetNode<CountBadge>("%InventoryBadge");
		_moneyLabel = GetNode<Label>("%MoneyLabel");
		Basket = GetNode<Button>("%InventoryButton");
		_wallet = GetNode<Control>("%Wallet");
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
		_wallet.Bounce(WalletBounce);
	}

	/// <summary>
	/// Bounces the wallet and shows how the money changed just under it: a loss drifts down as it fades, a gain rises.
	/// </summary>
	public void ShowChange(int coins)
	{
		_wallet.Bounce(WalletBounce);
		bool gain = coins > 0;
		var label = new Label
		{
			Text = gain ? $"+{coins}" : $"−{-coins}",
			ThemeTypeVariation = gain ? "MoneyGainLabel" : "MoneyLossLabel",
			MouseFilter = MouseFilterEnum.Ignore,
		};
		AddChild(label);
		label.Size = label.GetMinimumSize();
		var wallet = _wallet.GetRect();
		var start = new Vector2(wallet.GetCenter().X - label.Size.X / 2, wallet.End.Y + (gain ? ChangeDrift : 0));
		label.Position = start;
		var tween = label.CreateTween().SetParallel();
		tween.TweenProperty(label, TweenPaths.Position, start + Vector2.Down * (gain ? -ChangeDrift : ChangeDrift),
			ChangeSeconds).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
		tween.TweenProperty(label, TweenPaths.ModulateAlpha, 0f, ChangeSeconds / 2).SetDelay(ChangeSeconds / 2);
		tween.Chain().TweenCallback(new Callable(label, Node.MethodName.QueueFree));
	}

	private void Refresh()
	{
		UpdateMoney();
		UpdateBadge();
	}

	private void UpdateMoney() => _moneyLabel.Text = (_game.Money - _coinsInFlight).ToString();

	private void UpdateBadge() => _inventoryBadge.SetCount(_game.InventoryCount - _stemsInFlight);
}
