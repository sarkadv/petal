using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Petal;

/// <summary>
/// The shop (GAMEPLAY.md §5, docs/SHOP.md): customers walk in from the door one at a time and stand behind the
/// counter with a request (§5.3) and a budget. Accept opens the workbench (§5.5, docs/CRAFTING.md), with a note when
/// the request names a flower the player has none of; once the bouquet is handed over the customer reacts to it, pays
/// (§5.6) and leaves, their coins flying from the speech bubble to the wallet. Decline sends them off politely (§5.4);
/// with no flowers left, Decline is the only choice. A story character (§5.7) has their name on a tab above the
/// bubble and answers with their own reply; what they say is shown a page at a time if it's long. The budget's coins
/// are on a tab at the bubble's top right. The alarm clock
/// on the shelf is the shop clock (§5.1). When the time runs out or the player closes the shop, the day ends and the
/// day-over screen shows how it went (§6).
/// </summary>
public partial class Shop : Control
{
	private const float WalkSeconds = 0.55f;
	private const float FadeSeconds = 0.2f;
	/// <summary>How long the customer stays to say goodbye (their reaction or farewell), long enough to read it; a tap skips it.</summary>
	private const float FarewellSeconds = 2f;
	/// <summary>
	/// The height the speech bubble's line may take: one line at full size, or two at <see cref="PageSpeech"/>, plus the
	/// counter between the bubble and the desk buttons. Longer lines get smaller text, or pages, rather than pushing the
	/// bubble into the buttons. Every random customer's request fits on one page.
	/// </summary>
	private const float SpeechHeight = 57f;
	/// <summary>Text too long to fit at this size is split into pages, a tap showing the next.</summary>
	private const int PageSpeech = 20;
	/// <summary>Only a single sentence too long for a page is made smaller than <see cref="PageSpeech"/>.</summary>
	private const int SmallestSpeech = 16;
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
	/// <summary>A face for each <see cref="Reaction"/>, in its order.</summary>
	[Export] private Texture2D[] _reactionFaces = System.Array.Empty<Texture2D>();

	private ShopDay _day;
	private Tween _walk;
	/// <summary>The customer is saying goodbye, and a tap sends them off.</summary>
	private bool _sayingGoodbye;
	private Tween _slide;
	private Tween _buttonsSlide;
	/// <summary>What's being said, a page at a time; <see cref="_whenSaid"/> runs once the last page shows.</summary>
	private List<string> _pages = new();
	private int _page;
	private Action _whenSaid;
	/// <summary>Counted down each frame from <see cref="Say"/>, which turns processing on until the line is fitted.</summary>
	private int _framesUntilFitted;
	/// <summary>Where the bubble and the buttons rest, as laid out in the scene.</summary>
	private float _speechTop;
	private float _buttonsTop;

	private CustomerView _customer;
	private Control _speech;
	private Label _nameTab;
	private Label _lineLabel;
	private Control _morePages;
	private TextureRect _reaction;
	private Control _coinTab;
	private Budget _budget;
	private Control _deskButtons;
	private Button _acceptButton;
	private Button _declineButton;
	private ButtonNote _noFlowers;
	private Label _clockLabel;
	private TopBar _topBar;
	private Control _effects;
	private QuestionPrompt _closeShopPrompt;
	private QuestionPrompt _putAwayPrompt;
	private QuestionPrompt _leavePrompt;
	private Crafting _crafting;

	public override void _Ready()
	{
		_customer = GetNode<CustomerView>("%Customer");
		_speech = GetNode<Control>("%Speech");
		_nameTab = GetNode<Label>("%NameTab");
		_lineLabel = GetNode<Label>("%LineLabel");
		_morePages = GetNode<Control>("%MorePages");
		_reaction = GetNode<TextureRect>("%Reaction");
		_coinTab = GetNode<Control>("%CoinTab");
		_budget = GetNode<Budget>("%Budget");
		_deskButtons = GetNode<Control>("%DeskButtons");
		_acceptButton = GetNode<Button>("%AcceptButton");
		_declineButton = GetNode<Button>("%DeclineButton");
		_noFlowers = GetNode<ButtonNote>("%NoFlowers");
		_clockLabel = GetNode<Label>("%ClockLabel");
		_topBar = GetNode<TopBar>("%TopBar");
		_effects = GetNode<Control>("%Effects");
		_closeShopPrompt = GetNode<QuestionPrompt>("%CloseShopPrompt");
		_putAwayPrompt = GetNode<QuestionPrompt>("%PutAwayPrompt");
		_leavePrompt = GetNode<QuestionPrompt>("%LeavePrompt");
		_crafting = GetNode<Crafting>("%Crafting");
		_speechTop = _speech.Position.Y;
		_buttonsTop = _deskButtons.Position.Y;
		SetProcess(false);

		_topBar.BackPressed += GoBack;
		_acceptButton.Pressed += () => _crafting.Open(_day.Customer!.Value);
		_crafting.HandedOver += OnHandedOver;
		_crafting.MoneyMoved += OnCraftingMoneyMoved;
		_declineButton.Pressed += OnDeclinePressed;
		GetNode<Button>("%CloseShopButton").Pressed += _closeShopPrompt.Show;
		_closeShopPrompt.Confirmed += OnCloseShopConfirmed;
		_putAwayPrompt.Confirmed += _crafting.Cancel;

		_day = new ShopDay(GameState.Current);
		Arrive();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationWMGoBackRequest)
			GoBack();
	}

	/// <summary>A tap shows the next page of what's being said, or sends a customer who's saying goodbye off.</summary>
	public override void _GuiInput(InputEvent @event)
	{
		if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) return;
		if (HasMorePages)
			ShowPage(_page + 1);
		else if (_sayingGoodbye)
		{
			_walk.Kill();
			Leave();
		}
	}

	private void OnHandedOver(Bouquet bouquet)
	{
		var review = _day.Serve(bouquet);
		_topBar.HoldCoins(review.Payment);
		PayCoins(review);
		SayGoodbye(review.Feedback, _reactionFaces[(int)review.Reaction]);
	}

	/// <summary>
	/// The coins in the speech bubble fly to the wallet one by one, with one more for a tip; the wallet bounces and
	/// counts up as each lands, like the harvested flowers in the greenhouse.
	/// </summary>
	private void PayCoins(Review review)
	{
		if (review.Payment == 0) return;
		var wallet = Flight.CentreOn(_effects, _topBar.WalletCoin);
		var coins = _budget.Coins.ToList();
		if (review.Tip > 0)
			coins.Add(coins[^1]);
		int share = review.Payment / coins.Count;
		for (int i = 0; i < coins.Count; i++)
		{
			// The last coin also brings whatever the even shares leave over.
			int amount = i < coins.Count - 1 ? share : review.Payment - share * (coins.Count - 1);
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

	private void OnDeclinePressed() => SayGoodbye(Tr(_day.Decline()));

	/// <summary>Closing the shop is asked about first, so it isn't tapped by accident.</summary>
	private void OnCloseShopConfirmed()
	{
		_day.Close();
		GoToDayOver();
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
		_reaction.Hide();
		_nameTab.Text = customer.Name ?? "";
		_nameTab.Visible = _nameTab.Text != "";
		_budget.SetBudget(customer.CoinsOffered);
		_coinTab.Visible = customer.CoinsOffered > 0;
		bool hasFlowers = GameState.Current.InventoryCount > 0;
		_acceptButton.Visible = hasFlowers;
		_noFlowers.SetShown(!hasFlowers);
		_slide = SlideIn(_speech, _speechTop, 0f);
		_whenSaid = () => _buttonsSlide = SlideIn(_deskButtons, _buttonsTop, ButtonsSlideDelay);
		Say(customer.Line);
	}

	/// <summary>
	/// Puts the text in the speech bubble, to be fitted two frames later (containers lay out deferred), once the bubble
	/// is showing and the line has been given its width beside or without the reaction face: split into pages if it's
	/// long, each made smaller if need be. <see cref="_whenSaid"/> runs once the last page shows.
	/// </summary>
	private void Say(string text)
	{
		_lineLabel.Text = text;
		_pages.Clear();
		_page = 0;
		_morePages.Hide();
		_framesUntilFitted = 2;
		SetProcess(true);
	}

	public override void _Process(double delta)
	{
		if (--_framesUntilFitted > 0) return;
		SetProcess(false);
		_pages = _lineLabel.Pages(_lineLabel.Text, PageSpeech, SpeechHeight);
		ShowPage(0);
	}

	private bool HasMorePages => _page < _pages.Count - 1;

	private void ShowPage(int page)
	{
		_page = page;
		_lineLabel.Text = _pages[page];
		_lineLabel.ShrinkToFit(SmallestSpeech, SpeechHeight);
		_morePages.Visible = HasMorePages;
		if (HasMorePages) return;
		var whenSaid = _whenSaid;
		_whenSaid = null;
		whenSaid?.Invoke();
	}

	/// <summary>Shows the control sliding up from below into its place, fading in as it comes.</summary>
	private Tween SlideIn(Control control, float top, float delay)
	{
		control.Position = control.Position with { Y = top + SlideDistance };
		control.Modulate = Colors.Transparent;
		control.Show();
		var slide = CreateTween().SetParallel();
		slide.TweenProperty(control, TweenPaths.Position, control.Position with { Y = top }, SlideSeconds)
			.SetDelay(delay).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
		slide.TweenProperty(control, TweenPaths.ModulateAlpha, 1f, SlideSeconds / 2).SetDelay(delay);
		return slide;
	}

	/// <summary>
	/// The customer says goodbye, with a face showing how they liked their bouquet if they had one, and leaves once it's
	/// been read.
	/// </summary>
	private void SayGoodbye(string farewell, Texture2D face = null)
	{
		// A tap that lands while the bubble is still sliding in settles it at once.
		_slide?.Kill();
		_buttonsSlide?.Kill();
		_speech.Position = _speech.Position with { Y = _speechTop };
		_speech.Modulate = Colors.White;
		_deskButtons.Hide();
		_coinTab.Hide();
		_reaction.Texture = face;
		_reaction.Visible = face != null;
		_sayingGoodbye = true;
		_whenSaid = () =>
		{
			_walk = CreateTween();
			_walk.TweenInterval(FarewellSeconds);
			_walk.TweenCallback(Callable.From(Leave));
		};
		Say(farewell);
	}

	/// <summary>The customer walks out as their bubble slides away; then the next one comes in, or the day is over.</summary>
	private void Leave()
	{
		_sayingGoodbye = false;
		_whenSaid = null;
		Action next = _day.IsClosed ? GoToDayOver : Arrive;
		_walk = CreateTween();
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
		_buttonsSlide?.Kill();
		SceneChanger.GoTo(Scenes.DayOver);
	}

	private void UpdateClock() => _clockLabel.Text = $"{_day.Clock / 60}:{_day.Clock % 60:00}";

	/// <summary>
	/// Closes the inventory, then the workbench (the customer is still waiting), asking first if the bouquet would be
	/// lost; then asks before leaving for the menu, as the day will start over (GAMEPLAY.md §2).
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
			_leavePrompt.Show();
	}
}
