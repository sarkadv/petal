using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>The shop screen as described in docs/SHOP.md, driven with taps, with a harvest of daisies to sell.</summary>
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
		_game.HarvestDaisies();
		_runner = ISceneRunner.Load(Scenes.Shop, true);
		_runner.SetTimeFactor(5);
		_screen = _runner.Scene();
		await _runner.AwaitIdleFrame();
	}

	[AfterTest]
	public void TearDown()
	{
		SceneChanger.FinishSlide();
		// Closing the shop changes scene, which puts the day-over screen in the tree outside the runner.
		foreach (var dayOver in _screen.GetTree().Root.GetChildren().OfType<DayOver>())
			dayOver.Free();
		_runner.Dispose();
	}

	private T Get<T>(string uniqueName) where T : Node => _screen.GetNode<T>(uniqueName);
	private Control DeskButtons => Get<Control>("%DeskButtons");
	private string Line => Get<Label>("%LineLabel").Text;
	private string Clock => Get<Label>("%ClockLabel").Text;
	private string Money => Get<Label>("%TopBar/%MoneyLabel").Text;
	/// <summary>What stops taps while the screen slides (SceneChanger).</summary>
	private Control SlideBlocker => _screen.GetTree().Root.GetNode("SceneChanger").GetChild<Control>(1);
	private bool DayOverShown => _screen.GetTree().Root.GetChildren().OfType<DayOver>().Any();

	private async Task AwaitDayOver()
	{
		for (int i = 0; i < 100 && !DayOverShown; i++)
			await _runner.AwaitMillis(50);
		AssertThat(DayOverShown).IsTrue();
	}

	/// <summary>Waits until the next customer has walked up to the counter and the desk buttons are showing.</summary>
	private Task AwaitCustomerAtDesk() => _runner.AwaitVisible(DeskButtons);

	[TestCase]
	public async Task TheFirstCustomerWalksUpWithARequestAndABudget()
	{
		AssertThat(DeskButtons.Visible).IsFalse();

		await AwaitCustomerAtDesk();

		AssertThat(Get<Label>("%TopBar/%DayLabel").Text).IsEqual("Day 2");
		AssertThat(Clock).IsEqual("9:30");
		AssertThat(Get<Control>("%Speech").Visible).IsTrue();
		AssertThat(GameData.Instance.CustomerLines).Contains(Line);
		AssertThat(_runner.BudgetShown()).IsBetween(1, Customer.MaxBudget);
	}

	[TestCase]
	public async Task HandingOverABouquetSendsTheCoinsToTheWalletAndTheNextCustomerComesIn()
	{
		await AwaitCustomerAtDesk();
		int budget = _runner.BudgetShown();

		await _runner.ServeABouquet();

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
			await _runner.ServeABouquet();
		}

		await AwaitDayOver();

		AssertThat(_game.LastDay).IsEqual(new DayResult(2, 5, _game.Money - 100));
		AssertThat(_game.Day).IsEqual(3);
	}

	[TestCase]
	public async Task CloseShopAsksFirstAndKeepingItOpenChangesNothing()
	{
		await _runner.Tap(Get<Button>("%CloseShopButton"));
		AssertThat(Get<Control>("%CloseShopPrompt").Visible).IsTrue();

		await _runner.Tap(Get<Button>("%KeepOpenButton"));
		AssertThat(Get<Control>("%CloseShopPrompt").Visible).IsFalse();

		await _runner.Tap(Get<Button>("%CloseShopButton"));
		_screen.Notification((int)Node.NotificationWMGoBackRequest);
		AssertThat(Get<Control>("%CloseShopPrompt").Visible).IsFalse();
		await _runner.AwaitIdleFrame();
		AssertThat(DayOverShown).IsFalse();
		AssertThat(_game.Day).IsEqual(2);
	}

	[TestCase]
	public async Task ConfirmingCloseShopEndsTheDayAndSlidesToTheDayOverScreen()
	{
		await _runner.Tap(Get<Button>("%CloseShopButton"));
		await _runner.Tap(Get<Button>("%ConfirmCloseButton"));
		AssertThat(SlideBlocker.Visible).IsTrue();

		await AwaitDayOver();
		SceneChanger.FinishSlide();
		AssertThat(SlideBlocker.Visible).IsFalse();

		AssertThat(_game.LastDay).IsEqual(new DayResult(2, 0, 0));
		AssertThat(_game.Day).IsEqual(3);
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
