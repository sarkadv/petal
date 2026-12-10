using System;
using System.Linq;
using Godot;

namespace Petal;

/// <summary>
/// The shop (GAMEPLAY.md §5, docs/SHOP.md): customers walk in from the door one at a time and stand behind the
/// counter with a request and a budget. Accept opens the workbench (§5.5, docs/CRAFTING.md); once the bouquet
/// is handed over they pay and leave, their coins flying from the speech bubble to the wallet. Decline sends them off
/// politely (§5.4); with no flowers left, Decline is the only choice. The alarm clock
/// on the shelf is the shop clock (§5.1). When the time runs out or the player closes the shop, the day ends and the
/// day-over screen shows how it went (§6).
/// </summary>
public partial class Shop : Control
{
	private const float WalkSeconds = 0.55f;
	private const float FadeSeconds = 0.2f;
	private const float FarewellSeconds = 0.8f;
	/// <summary>How far below its place the speech bubble and the desk buttons start when they slide up into view.</summary>
	private const float SlideDistance = 120f;
	private const float SlideSeconds = 0.3f;
	/// <summary>The buttons follow the bubble up a moment later.</summary>
	private const float ButtonsSlideDelay = 0.08f;
	/// <summary>How far upwards the coins' path to the wallet is pulled (see Flight.Fly).</summary>
	private const float CoinLift = 160f;
	private const float CoinGapSeconds = 0.1f;
	private const float CoinFlightSeconds = 0.6f;
	/// <summary>Paying for a wrap or decoration sends at most this many coins flying, however much it costs.</summary>
	private const int MaxCraftingCoins = 3;

	[Export] private Vector2 _doorPosition;
	[Export] private Vector2 _deskPosition;
	[Export] private Texture2D _coin;

	private ShopDay _day;
	private Tween _walk;
	private Tween _slide;
	/// <summary>Where the bubble and the buttons rest, as laid out in the scene.</summary>
	private float _speechTop;
	private float _buttonsTop;

	private CustomerView _customer;
	private Control _speech;
	private Label _lineLabel;
	private Control _budget;
	private Control _deskButtons;
	private Button _acceptButton;
	private Button _declineButton;
	private Control _noFlowers;
	private Label _clockLabel;
	private TopBar _topBar;
	private Control _effects;
	private Control _closeShopPrompt;
	private Control _putAwayPrompt;
	private Crafting _crafting;

	public override void _Ready()
	{
		_customer = GetNode<CustomerView>("%Customer");
		_speech = GetNode<Control>("%Speech");
		_lineLabel = GetNode<Label>("%LineLabel");
		_budget = GetNode<Control>("%Budget");
		_deskButtons = GetNode<Control>("%DeskButtons");
		_acceptButton = GetNode<Button>("%AcceptButton");
		_declineButton = GetNode<Button>("%DeclineButton");
		_noFlowers = GetNode<Control>("%NoFlowers");
		_clockLabel = GetNode<Label>("%ClockLabel");
		_topBar = GetNode<TopBar>("%TopBar");
		_effects = GetNode<Control>("%Effects");
		_closeShopPrompt = GetNode<Control>("%CloseShopPrompt");
		_putAwayPrompt = GetNode<Control>("%PutAwayPrompt");
		_crafting = GetNode<Crafting>("%Crafting");
		_speechTop = _speech.Position.Y;
		_buttonsTop = _deskButtons.Position.Y;

		_topBar.BackPressed += GoBack;
		_acceptButton.Pressed += () => _crafting.Open(_day.Customer!.Value);
		_crafting.HandedOver += OnHandedOver;
		_crafting.MoneyMoved += OnCraftingMoneyMoved;
		_declineButton.Pressed += OnDeclinePressed;
		GetNode<Button>("%CloseShopButton").Pressed += _closeShopPrompt.Show;
		GetNode<Button>("%KeepOpenButton").Pressed += _closeShopPrompt.Hide;
		GetNode<Button>("%ConfirmCloseButton").Pressed += OnCloseShopConfirmed;
		GetNode<Button>("%KeepMakingButton").Pressed += _putAwayPrompt.Hide;
		GetNode<Button>("%PutAwayButton").Pressed += OnPutAwayConfirmed;

		_day = new ShopDay(GameState.Current);
		Arrive();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationWMGoBackRequest)
			GoBack();
	}

	private void OnHandedOver(Bouquet bouquet)
	{
		var customer = _day.Customer!.Value;
		_topBar.HoldCoins(customer.Payment);
		_day.Serve(bouquet);
		PayCoins(customer);
		SayGoodbye("Thank you!");
	}

	/// <summary>
	/// The coins in the speech bubble fly to the wallet one by one; the wallet bounces and counts up as each lands,
	/// like the harvested flowers in the greenhouse.
	/// </summary>
	private void PayCoins(Customer customer)
	{
		var wallet = Flight.CentreOn(_effects, _topBar.WalletCoin);
		var coins = _budget.GetChildren().OfType<Control>().Take(customer.Budget).ToArray();
		int share = customer.Payment / coins.Length;
		for (int i = 0; i < coins.Length; i++)
		{
			// The last coin also brings whatever the even shares leave over.
			int amount = i < coins.Length - 1 ? share : customer.Payment - share * (coins.Length - 1);
			FlyCoin(Flight.CentreOn(_effects, coins[i]), wallet, coins[i].Size, i, () => _topBar.LandCoins(amount));
		}
	}

	/// <summary>Money paid for a wrap or decoration (positive) flies as coins from the wallet into the bouquet; a refund flies back.</summary>
	private void OnCraftingMoneyMoved(int coins, Control bouquet)
	{
		if (coins > 0)
			PayInto(bouquet, coins);
		else
			RefundFrom(bouquet, -coins);
	}

	private void PayInto(Control bouquet, int coins)
	{
		_topBar.ShowChange(-coins);
		var wallet = Flight.CentreOn(_effects, _topBar.WalletCoin);
		var target = Flight.CentreOn(_effects, bouquet);
		for (int i = 0; i < Math.Min(coins, MaxCraftingCoins); i++)
			FlyCoin(wallet, target, _topBar.WalletCoin.Size, i, fadeOut: true);
	}

	/// <summary>The refund is counted, and shown by the wallet, when the last coin lands.</summary>
	private void RefundFrom(Control bouquet, int coins)
	{
		_topBar.HoldCoins(coins);
		var wallet = Flight.CentreOn(_effects, _topBar.WalletCoin);
		var source = Flight.CentreOn(_effects, bouquet);
		int count = Math.Min(coins, MaxCraftingCoins);
		for (int i = 0; i < count; i++)
			FlyCoin(source, wallet, _topBar.WalletCoin.Size, i, i == count - 1
				? () =>
				{
					_topBar.LandCoins(coins);
					_topBar.ShowChange(coins);
				}
				: null);
	}

	/// <summary>The <paramref name="i"/>th coin of a payment flies from one place to another; <paramref name="landed"/> runs as it arrives.</summary>
	private void FlyCoin(Vector2 from, Vector2 to, Vector2 size, int i, Action landed = null, bool fadeOut = false)
	{
		var sprite = Flight.Sprite(_effects, _coin, size);
		var flight = Flight.Fly(sprite, from, to, CoinLift, i * CoinGapSeconds, CoinFlightSeconds, Tween.EaseType.InOut);
		if (landed != null)
			flight.TweenCallback(Callable.From(landed));
		if (fadeOut)
			flight.TweenProperty(sprite, TweenPaths.ModulateAlpha, 0f, FadeSeconds);
		flight.TweenCallback(new Callable(sprite, Node.MethodName.QueueFree));
	}

	private void OnDeclinePressed()
	{
		_day.Decline();
		SayGoodbye("Maybe next time!");
	}

	/// <summary>Closing the shop is asked about first, so it isn't tapped by accident.</summary>
	private void OnCloseShopConfirmed()
	{
		_closeShopPrompt.Hide();
		_day.Close();
		GoToDayOver();
	}

	private void OnPutAwayConfirmed()
	{
		_putAwayPrompt.Hide();
		_crafting.Cancel();
	}

	/// <summary>The customer at the desk comes in through the door and walks up to the counter.</summary>
	private void Arrive()
	{
		UpdateClock();
		_customer.ShowCustomer(_day.Customer!.Value);
		_customer.Position = _doorPosition;
		_customer.Modulate = Colors.Transparent;
		_walk = CreateTween();
		_walk.TweenProperty(_customer, TweenPaths.Position, _deskPosition, WalkSeconds)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		_walk.Parallel().TweenProperty(_customer, TweenPaths.ModulateAlpha, 1f, FadeSeconds);
		_walk.TweenCallback(Callable.From(ShowRequest));
	}

	private void ShowRequest()
	{
		var customer = _day.Customer!.Value;
		_lineLabel.Text = Tr(customer.Line);
		for (int i = 0; i < _budget.GetChildCount(); i++)
			_budget.GetChild<CanvasItem>(i).Visible = i < customer.Budget;
		_budget.Show();
		bool hasFlowers = GameState.Current.InventoryCount > 0;
		_acceptButton.Visible = hasFlowers;
		_noFlowers.Visible = !hasFlowers;
		// The note brings its own "Decline" so the button's text doesn't sit on top of it.
		_declineButton.Text = hasFlowers ? "Decline" : "";
		_slide = CreateTween().SetParallel();
		SlideIn(_speech, _speechTop, 0f);
		SlideIn(_deskButtons, _buttonsTop, ButtonsSlideDelay);
	}

	/// <summary>Shows the control sliding up from below into its place, fading in as it comes.</summary>
	private void SlideIn(Control control, float top, float delay)
	{
		control.Position = control.Position with { Y = top + SlideDistance };
		control.Modulate = Colors.Transparent;
		control.Show();
		_slide.TweenProperty(control, TweenPaths.Position, control.Position with { Y = top }, SlideSeconds)
			.SetDelay(delay).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		_slide.TweenProperty(control, TweenPaths.ModulateAlpha, 1f, SlideSeconds / 2).SetDelay(delay);
	}

	/// <summary>
	/// The customer says goodbye and walks out as their bubble slides away; then the next one comes in, or the day is
	/// over.
	/// </summary>
	private void SayGoodbye(string farewell)
	{
		// A tap that lands while the bubble is still sliding in settles it at once.
		_slide?.Kill();
		_speech.Position = _speech.Position with { Y = _speechTop };
		_speech.Modulate = Colors.White;
		_deskButtons.Hide();
		_budget.Hide();
		_lineLabel.Text = Tr(farewell);
		Action next = _day.IsClosed ? GoToDayOver : Arrive;
		_walk = CreateTween();
		_walk.TweenInterval(FarewellSeconds);
		_walk.TweenProperty(_speech, TweenPaths.Position, _speech.Position with { Y = _speechTop + SlideDistance },
			SlideSeconds).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
		_walk.Parallel().TweenProperty(_speech, TweenPaths.ModulateAlpha, 0f, SlideSeconds);
		_walk.Parallel().TweenProperty(_customer, TweenPaths.Position, _doorPosition, WalkSeconds)
			.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
		_walk.Parallel().TweenProperty(_customer, TweenPaths.ModulateAlpha, 0f, FadeSeconds)
			.SetDelay(WalkSeconds - FadeSeconds);
		_walk.TweenCallback(Callable.From(_speech.Hide));
		_walk.TweenCallback(Callable.From(next));
	}

	/// <summary>The day is over: on to the day-over screen, away from the shop.</summary>
	private void GoToDayOver()
	{
		_walk?.Kill();
		_slide?.Kill();
		SceneChanger.GoTo(Scenes.DayOver);
	}

	private void UpdateClock() => _clockLabel.Text = $"{_day.Clock / 60}:{_day.Clock % 60:00}";

	/// <summary>
	/// Closes the inventory, then the workbench (the customer is still waiting), asking first if the bouquet would be
	/// lost; then leaves for the menu.
	/// </summary>
	private void GoBack()
	{
		if (Overlay.CloseTopmost(this))
			return;
		if (_crafting.Visible && _crafting.IsUntouched)
			_crafting.Cancel();
		else if (_crafting.Visible)
			_putAwayPrompt.Show();
		else
			SceneChanger.GoTo(Scenes.MainMenu, back: true);
	}
}
