using System;
using System.Linq;
using Godot;

namespace Petal;

/// <summary>
/// The shop (GAMEPLAY.md §5, docs/SHOP.md): customers walk in from the door one at a time and stand behind the
/// counter with a request and a budget. Create a bouquet serves them and they pay and leave (crafting comes later,
/// §5.5): their coins fly from the speech bubble to the wallet. Decline sends them off politely (§5.4). The alarm clock
/// on the shelf is the shop clock (§5.1). When the time runs out or the player closes the shop, the day ends and a
/// summary card shows how it went (§6).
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
	private const float WalletBounce = 1.15f;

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
	private Label _clockLabel;
	private TopBar _topBar;
	private Control _effects;
	private Control _summary;

	public override void _Ready()
	{
		_customer = GetNode<CustomerView>("%Customer");
		_speech = GetNode<Control>("%Speech");
		_lineLabel = GetNode<Label>("%LineLabel");
		_budget = GetNode<Control>("%Budget");
		_deskButtons = GetNode<Control>("%DeskButtons");
		_clockLabel = GetNode<Label>("%ClockLabel");
		_topBar = GetNode<TopBar>("%TopBar");
		_effects = GetNode<Control>("%Effects");
		_summary = GetNode<Control>("%Summary");
		_speechTop = _speech.Position.Y;
		_buttonsTop = _deskButtons.Position.Y;

		_topBar.BackPressed += GoBack;
		GetNode<Button>("%BouquetButton").Pressed += OnBouquetPressed;
		GetNode<Button>("%DeclineButton").Pressed += OnDeclinePressed;
		GetNode<Button>("%CloseShopButton").Pressed += OnCloseShopPressed;
		GetNode<Button>("%NextDayButton").Pressed += () => GetTree().ChangeSceneToFile(Scenes.Greenhouse);

		_day = new ShopDay(GameState.Current);
		Arrive();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationWMGoBackRequest)
			GoBack();
	}

	private void OnBouquetPressed()
	{
		var customer = _day.Customer!.Value;
		_topBar.HoldCoins(customer.Payment);
		_day.Serve();
		PayCoins(customer);
		SayGoodbye("Thank you!");
	}

	/// <summary>
	/// The coins in the speech bubble fly to the wallet one by one; the wallet bounces and counts up as each lands,
	/// like the harvested flowers in the greenhouse.
	/// </summary>
	private void PayCoins(Customer customer)
	{
		var to = Flight.CentreOn(_effects, _topBar.WalletCoin);
		var coins = _budget.GetChildren().OfType<Control>().Take(customer.Budget).ToArray();
		int share = customer.Payment / coins.Length;
		for (int i = 0; i < coins.Length; i++)
		{
			// The last coin also brings whatever the even shares leave over.
			int amount = i < coins.Length - 1 ? share : customer.Payment - share * (coins.Length - 1);
			var sprite = Flight.Sprite(_effects, _coin, coins[i].Size);
			var flight = Flight.Fly(sprite, Flight.CentreOn(_effects, coins[i]), to, CoinLift, i * CoinGapSeconds,
				CoinFlightSeconds, Tween.EaseType.InOut);
			flight.TweenCallback(Callable.From(() =>
			{
				_topBar.LandCoins(amount);
				_topBar.Wallet.Bounce(WalletBounce);
			}));
			flight.TweenCallback(new Callable(sprite, Node.MethodName.QueueFree));
		}
	}

	private void OnDeclinePressed()
	{
		_day.Decline();
		SayGoodbye("Maybe next time!");
	}

	private void OnCloseShopPressed()
	{
		_day.Close();
		ShowSummary();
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
		Action next = _day.IsClosed ? ShowSummary : Arrive;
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

	private void ShowSummary()
	{
		_walk?.Kill();
		_slide?.Kill();
		UpdateClock();
		_customer.Hide();
		_speech.Hide();
		_deskButtons.Hide();
		GetNode<Label>("%SummaryTitle").Text = string.Format(Tr("Day {0} is over"), _day.Day);
		GetNode<Label>("%ServedLabel").Text = string.Format(Tr("Customers served: {0}"), _day.CustomersServed);
		GetNode<Label>("%EarnedLabel").Text = _day.Earned.ToString();
		_summary.Show();
	}

	private void UpdateClock() => _clockLabel.Text = $"{_day.Clock / 60}:{_day.Clock % 60:00}";

	private void GoBack()
	{
		if (!Overlay.CloseTopmost(this))
			GetTree().ChangeSceneToFile(Scenes.MainMenu);
	}
}
