using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>
/// The shop screen as described in docs/SHOP.md, driven with taps, with a harvest of daisies to sell. Customers are
/// random townsfolk, except in the tests of story characters (GAMEPLAY.md §5.7), who are always the first customer.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopTest
{
	private ISceneRunner _runner;
	private Node _screen;
	private GameState _game;
	private int _storyArrivals;

	[BeforeTest]
	public async Task Setup()
	{
		TranslationServer.SetLocale("en");
		_storyArrivals = GameData.Instance.StoryArrivals;
		GameData.Instance.StoryArrivals = 1;
		await Open(stories: []);
	}

	/// <summary>Opens the shop on a new game with these stories, or all of them, the day after planting daisies.</summary>
	private async Task Open(IEnumerable<StoryData> stories = null)
	{
		_runner?.Dispose();
		GameState.StartNewGame(stories);
		_game = GameState.Current;
		_game.HarvestDaisies();
		_runner = ISceneRunner.Load(Scenes.Shop, true);
		_runner.SetTimeFactor(5);
		_screen = _runner.Scene();
		await _runner.AwaitIdleFrame();
	}

	[AfterTest]
	public void TearDown()
	{
		GameData.Instance.StoryArrivals = _storyArrivals;
		SceneChanger.FinishSlide();
		// Closing the shop changes scene, which puts the day-over screen in the tree outside the runner.
		Touch.FreeScreens<DayOver>();
		_runner.Dispose();
	}

	private T Get<T>(string uniqueName) where T : Node => _screen.GetNode<T>(uniqueName);
	private Control DeskButtons => Get<Control>("%DeskButtons");
	private string Line => Get<Label>("%LineLabel").Text;
	private Label NameTab => Get<Label>("%NameTab");
	private Control MorePages => Get<Control>("%MorePages");
	private string Clock => Get<Label>("%ClockLabel").Text;
	private string Money => Get<Label>("%TopBar/%MoneyLabel").Text;
	/// <summary>What stops taps while the screen slides (SceneChanger).</summary>
	private Control SlideBlocker => _screen.GetTree().Root.GetNode("SceneChanger").GetChild<Control>(1);
	/// <summary>Waits until the next customer has walked up to the counter and the desk buttons are showing.</summary>
	private Task AwaitCustomerAtDesk() => _runner.AwaitVisible(DeskButtons);

	/// <summary>Waits until what's said has been fitted to the bubble, a couple of frames after Shop.Say.</summary>
	private async Task AwaitSpeechFitted()
	{
		for (int i = 0; i < 3; i++)
			await _runner.AwaitIdleFrame();
	}

	/// <summary>Waits until the customer has started talking.</summary>
	private async Task AwaitTalking()
	{
		await _runner.AwaitVisible(Get<Control>("%Speech"));
		await AwaitSpeechFitted();
	}

	/// <summary>Waits until the customer has started talking, then taps through every page; returns them in order.</summary>
	private async Task<List<string>> ReadEveryPage()
	{
		await AwaitTalking();
		var pages = new List<string> { Line };
		while (MorePages.Visible)
		{
			await _runner.Tap(Get<Control>("%Speech"));
			pages.Add(Line);
		}
		return pages;
	}

	[TestCase]
	public async Task TheFirstCustomerWalksUpWithARequestAndABudget()
	{
		AssertThat(DeskButtons.Visible).IsFalse();

		await AwaitCustomerAtDesk();

		AssertThat(Get<Label>("%TopBar/%DayLabel").Text).IsEqual("Day 2");
		AssertThat(Clock).IsEqual("9:30");
		AssertThat(Get<Control>("%Speech").Visible).IsTrue();
		AssertThat(Line).IsNotEmpty();
		AssertThat(Line).NotContains("{");
		AssertThat(Get<Control>("%Reaction").Visible).IsFalse();
		AssertThat(_runner.BudgetShown()).IsBetween(1, Customer.MaxBudget);
	}

	/// <summary>The longest thing a customer can ask for: a specific request with a wish, in Czech.</summary>
	private static string LongestRequest()
	{
		var data = GameData.Instance;
		var requests = Requests.EverySpecific(data.MaxSpecificStems)
			.Concat(data.VibeLines.Select(Request.Vibe))
			.SelectMany(r => r.WithEachWish());
		TranslationServer.SetLocale("cs");
		string longest = requests.Select(r => r.Text).MaxBy(text => text.Length);
		TranslationServer.SetLocale("en");
		return longest;
	}

	[TestCase]
	public async Task ALongRequestGetsSmallerTextToFitOnePageOfTheBubbleAboveTheButtons()
	{
		await AwaitCustomerAtDesk();
		// Let the bubble and buttons finish sliding in.
		await _runner.AwaitMillis(400);
		var line = Get<Label>("%LineLabel");

		await Say(LongestRequest());

		AssertThat(MorePages.Visible).IsFalse();
		AssertThat(line.HasThemeFontSizeOverride("font_size")).IsTrue();
		var bubble = Get<Control>("%Speech").GetNode<Control>("Bubble").GetGlobalRect();
		AssertThat(bubble.End.Y).IsLessEqual(DeskButtons.GetGlobalRect().Position.Y);

		await Say("Something wild, like a meadow.");

		AssertThat(line.HasThemeFontSizeOverride("font_size")).IsFalse();
	}

	/// <summary>Puts a line in the bubble as the shop does, and waits until it has been fitted and laid out.</summary>
	private async Task Say(string text)
	{
		_screen.Call("Say", text);
		await AwaitSpeechFitted();
	}

	[TestCase]
	public async Task HandingOverABouquetShowsTheReactionSendsTheCoinsToTheWalletAndTheNextCustomerComesIn()
	{
		await AwaitCustomerAtDesk();
		int budget = _runner.BudgetShown();
		string request = Line;

		await _runner.ServeABouquet();

		int earned = _game.Money - 100;
		AssertThat(earned).IsGreater(0);
		// A one-daisy bouquet is too small for a tip, so only the budget's coins fly.
		AssertThat(Get<Node>("%Effects").GetChildCount()).IsEqual(budget);
		AssertThat(Money).IsEqual("100");
		AssertThat(Get<Control>("%Reaction").Visible).IsTrue();
		AssertThat(Line).IsNotEqual(request);
		AssertThat(DeskButtons.Visible).IsFalse();

		await AwaitCustomerAtDesk();
		AssertThat(Get<Control>("%Reaction").Visible).IsFalse();
		AssertThat(Money).IsEqual($"{100 + earned}");
		AssertThat(Get<Node>("%Effects").GetChildCount()).IsEqual(0);
		AssertThat(Clock).IsEqual("11:00");
	}

	[TestCase]
	public async Task WithNoFlowersOnlyDeclineIsOfferedAndTheNoteSaysWhy()
	{
		_game.EndDay();

		await AwaitCustomerAtDesk();

		AssertThat(_game.InventoryCount).IsEqual(0);
		AssertThat(Get<Control>("%AcceptButton").Visible).IsFalse();
		AssertThat(Get<Control>("%NoFlowers").Visible).IsTrue();
		AssertThat(Get<Control>("%DeclineButton").Size.X).IsEqual(DeskButtons.Size.X);
	}

	[TestCase]
	public async Task DecliningSendsTheCustomerOffWithoutPaying()
	{
		await AwaitCustomerAtDesk();

		await _runner.Tap(Get<Button>("%DeclineButton"));

		AssertThat(Line).IsEqual("Maybe next time!");
		AssertThat(Get<Control>("%Reaction").Visible).IsFalse();
		AssertThat(Money).IsEqual("100");

		await AwaitCustomerAtDesk();
		AssertThat(Clock).IsEqual("10:10");
	}

	[TestCase]
	public async Task TappingDuringTheGoodbyeSendsTheCustomerOffAtOnce()
	{
		await AwaitCustomerAtDesk();
		var customer = Get<Control>("%Customer");
		float desk = customer.Position.X;
		await _runner.Tap(Get<Button>("%DeclineButton"));
		AssertThat(customer.Position.X).IsEqual(desk);

		await _runner.Tap(Get<Control>("%Speech"));

		AssertThat(customer.Position.X).IsGreater(desk);
		await AwaitCustomerAtDesk();
	}

	[TestCase]
	public async Task TheShopClosesAfterFiveBouquetsAndSumsUpTheDay()
	{
		for (int i = 0; i < 5; i++)
		{
			await AwaitCustomerAtDesk();
			await _runner.ServeABouquet();
		}

		await _runner.AwaitScreen<DayOver>();

		AssertThat(_game.LastDay).IsEqual(new DayResult(2, 5, _game.Money - 100));
		AssertThat(_game.Day).IsEqual(3);
	}

	[TestCase]
	public async Task CloseShopAsksFirstAndKeepingItOpenChangesNothing()
	{
		await _runner.Tap(Get<Button>("%CloseShopButton"));
		AssertThat(Get<Control>("%CloseShopPrompt").Visible).IsTrue();

		await _runner.Tap(Get<Button>("%CloseShopPrompt/%CancelButton"));
		AssertThat(Get<Control>("%CloseShopPrompt").Visible).IsFalse();

		await _runner.Tap(Get<Button>("%CloseShopButton"));
		_screen.Notification((int)Node.NotificationWMGoBackRequest);
		AssertThat(Get<Control>("%CloseShopPrompt").Visible).IsFalse();
		await _runner.AwaitIdleFrame();
		AssertThat(Touch.ScreenShown<DayOver>()).IsFalse();
		AssertThat(_game.Day).IsEqual(2);
	}

	[TestCase]
	public async Task ConfirmingCloseShopEndsTheDayAndSlidesToTheDayOverScreen()
	{
		await _runner.Tap(Get<Button>("%CloseShopButton"));
		await _runner.Tap(Get<Button>("%CloseShopPrompt/%ConfirmButton"));
		AssertThat(SlideBlocker.Visible).IsTrue();

		await _runner.AwaitScreen<DayOver>();
		SceneChanger.FinishSlide();
		AssertThat(SlideBlocker.Visible).IsFalse();

		AssertThat(_game.LastDay).IsEqual(new DayResult(2, 0, 0));
		AssertThat(_game.Day).IsEqual(3);
	}

	[TestCase]
	public async Task BackAsksBeforeLeavingForTheMenuAndStayingChangesNothing()
	{
		var prompt = Get<Control>("%LeavePrompt");
		_screen.Notification((int)Node.NotificationWMGoBackRequest);
		AssertThat(prompt.Visible).IsTrue();

		await _runner.AwaitIdleFrame();
		await _runner.Tap(Get<Button>("%LeavePrompt/%CancelButton"));
		AssertThat(prompt.Visible).IsFalse();
		AssertThat(_screen.IsInsideTree()).IsTrue();
		AssertThat(_game.Day).IsEqual(2);
	}

	[TestCase]
	public async Task TheInventoryButtonOpensTodaysFlowersAndBackClosesThem()
	{
		await _runner.Tap(Get<Button>("%TopBar/%InventoryButton"));
		AssertThat(Get<Control>("%Inventory").Visible).IsTrue();

		_screen.Notification((int)Node.NotificationWMGoBackRequest);

		AssertThat(Get<Control>("%Inventory").Visible).IsFalse();
	}

	[TestCase]
	public async Task RandomCustomersHaveNoNameTab()
	{
		await AwaitCustomerAtDesk();

		AssertThat(NameTab.Visible).IsFalse();
	}

	[TestCase]
	public async Task AStoryCharacterHasTheirNameOnATabAndTalksAPageAtATime()
	{
		await Open();
		var ellie = _game.Regulars.Stories[0].Story;

		await AwaitTalking();
		AssertThat(NameTab.Visible).IsTrue();
		AssertThat(NameTab.Text).IsEqual("Ellie");
		AssertThat(MorePages.Visible).IsTrue();
		AssertThat(DeskButtons.Visible).IsFalse();
		AssertThat(Get<Control>("%CoinTab").Visible).IsTrue();
		var bubble = Get<Control>("%Speech").GetNode<Control>("Bubble").GetGlobalRect();
		AssertThat(NameTab.GetGlobalRect().End.Y).IsLessEqual(bubble.Position.Y);

		var pages = await ReadEveryPage();

		AssertThat(pages.Count).IsGreater(1);
		AssertThat(string.Join(" ", pages)).IsEqual(Language.Translate(ellie.Beats[0].Line));
		await AwaitCustomerAtDesk();
		AssertThat(Get<Control>("%CoinTab").Visible).IsTrue();
		AssertThat(Get<Control>("%CoinTab").GetGlobalRect().End.Y).IsLessEqual(bubble.Position.Y + 3);
		AssertThat(_runner.BudgetShown()).IsEqual(ellie.Budget);
	}

	[TestCase]
	public async Task ServingAStoryCharacterShowsTheirReply()
	{
		await Open();
		var beat = _game.Regulars.Stories[0].Beat;
		await ReadEveryPage();
		await AwaitCustomerAtDesk();

		await _runner.ServeABouquet();

		AssertThat(Line).IsEqual(Language.Translate(beat.GoodReply));
		AssertThat(Get<Control>("%Reaction").Visible).IsTrue();
		AssertThat(_game.Regulars.Stories[0].Beat.Id).IsEqual(beat.Next);
	}

	[TestCase]
	public async Task DecliningAStoryCharacterShowsTheirReply()
	{
		await Open();
		var beat = _game.Regulars.Stories[0].Beat;
		await ReadEveryPage();
		await AwaitCustomerAtDesk();

		await _runner.Tap(Get<Button>("%DeclineButton"));

		AssertThat(Line).IsEqual(Language.Translate(beat.DeclinedReply));
	}

	[TestCase]
	public async Task ACharacterWhoCantPayShowsNoCoinsAndNoneFly()
	{
		await Open([Stories.Story("gus", budget: 0)]);
		await ReadEveryPage();
		await AwaitCustomerAtDesk();
		AssertThat(_runner.BudgetShown()).IsEqual(0);
		AssertThat(Get<Control>("%CoinTab").Visible).IsFalse();

		await _runner.ServeABouquet();

		AssertThat(Get<Node>("%Effects").GetChildCount()).IsEqual(0);
		AssertThat(Money).IsEqual("100");
		AssertThat(_game.Money).IsEqual(100);
	}
}
