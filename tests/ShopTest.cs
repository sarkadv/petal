using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>The shop screen as described in docs/SHOP.md, driven with taps.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopTest
{
	private ISceneRunner _runner;
	private Node _screen;
	private GameState _game;

	[BeforeTest]
	public async Task Setup()
	{
		TranslationServer.SetLocale("en");
		GameState.StartNewGame();
		_game = GameState.Current;
		_runner = ISceneRunner.Load(Scenes.Shop, true);
		_runner.SetTimeFactor(5);
		_screen = _runner.Scene();
		await _runner.AwaitIdleFrame();
	}

	[AfterTest]
	public void TearDown() => _runner.Dispose();

	private T Get<T>(string uniqueName) where T : Node => _screen.GetNode<T>(uniqueName);
	private Control DeskButtons => Get<Control>("%DeskButtons");
	private string Line => Get<Label>("%LineLabel").Text;
	private string Clock => Get<Label>("%ClockLabel").Text;
	private string Money => Get<Label>("%TopBar/%MoneyLabel").Text;
	private Control Summary => Get<Control>("%Summary");
	private int CoinsShown => Get<Node>("%Budget").GetChildren().Cast<CanvasItem>().Count(c => c.Visible);

	private async Task AwaitVisible(Control control)
	{
		for (int i = 0; i < 100 && !control.Visible; i++)
			await _runner.AwaitMillis(50);
		AssertThat(control.Visible).IsTrue();
	}

	/// <summary>Waits until the next customer has walked up to the counter and the desk buttons are showing.</summary>
	private Task AwaitCustomerAtDesk() => AwaitVisible(DeskButtons);

	[TestCase]
	public async Task TheFirstCustomerWalksUpWithARequestAndABudget()
	{
		AssertThat(DeskButtons.Visible).IsFalse();

		await AwaitCustomerAtDesk();

		AssertThat(Get<Label>("%TopBar/%DayLabel").Text).IsEqual("Day 1");
		AssertThat(Clock).IsEqual("9:30");
		AssertThat(Get<Control>("%Speech").Visible).IsTrue();
		AssertThat(GameData.Instance.CustomerLines).Contains(Line);
		AssertThat(CoinsShown).IsBetween(1, Customer.MaxBudget);
	}

	[TestCase]
	public async Task CreatingABouquetSendsTheCoinsToTheWalletAndTheNextCustomerComesIn()
	{
		await AwaitCustomerAtDesk();
		int budget = CoinsShown;

		await _runner.Tap(Get<Button>("%BouquetButton"));

		AssertThat(_game.Money).IsEqual(100 + budget * 10);
		AssertThat(Get<Node>("%Effects").GetChildCount()).IsEqual(budget);
		AssertThat(Money).IsEqual("100");
		AssertThat(Line).IsEqual("Thank you!");
		AssertThat(DeskButtons.Visible).IsFalse();

		await AwaitCustomerAtDesk();
		AssertThat(Money).IsEqual($"{100 + budget * 10}");
		AssertThat(Get<Node>("%Effects").GetChildCount()).IsEqual(0);
		AssertThat(Clock).IsEqual("11:00");
	}

	[TestCase]
	public async Task DecliningSendsTheCustomerOffWithoutPaying()
	{
		await AwaitCustomerAtDesk();

		await _runner.Tap(Get<Button>("%DeclineButton"));

		AssertThat(Line).IsEqual("Maybe next time!");
		AssertThat(Money).IsEqual("100");

		await AwaitCustomerAtDesk();
		AssertThat(Clock).IsEqual("10:10");
	}

	[TestCase]
	public async Task TheShopClosesAfterFiveBouquetsAndSumsUpTheDay()
	{
		for (int i = 0; i < 5; i++)
		{
			await AwaitCustomerAtDesk();
			await _runner.Tap(Get<Button>("%BouquetButton"));
		}

		await AwaitVisible(Summary);

		AssertThat(Clock).IsEqual("17:00");
		AssertThat(Get<Label>("%ServedLabel").Text).IsEqual("Customers served: 5");
		AssertThat(Get<Label>("%EarnedLabel").Text).IsEqual($"{_game.Money - 100}");
		AssertThat(_game.Day).IsEqual(2);
	}

	[TestCase]
	public async Task CloseShopEndsTheDayStraightAway()
	{
		await _runner.Tap(Get<Button>("%CloseShopButton"));

		AssertThat(Summary.Visible).IsTrue();
		AssertThat(Get<Label>("%SummaryTitle").Text).IsEqual("Day 1 is over");
		AssertThat(DeskButtons.Visible).IsFalse();
		AssertThat(Get<Label>("%ServedLabel").Text).IsEqual("Customers served: 0");
		AssertThat(Get<Label>("%EarnedLabel").Text).IsEqual("0");
		AssertThat(_game.Day).IsEqual(2);

		await _runner.AwaitMillis(1000);
		AssertThat(DeskButtons.Visible).IsFalse();
	}

	[TestCase]
	public async Task TheInventoryButtonOpensTodaysFlowersAndBackClosesThem()
	{
		await _runner.Tap(Get<Button>("%TopBar/%InventoryButton"));
		AssertThat(Get<Control>("%Inventory").Visible).IsTrue();

		_screen.Notification((int)Node.NotificationWMGoBackRequest);

		AssertThat(Get<Control>("%Inventory").Visible).IsFalse();
	}
}
