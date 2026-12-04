using System;
using GdUnit4;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>The shop day's rules (GAMEPLAY.md §5.1, §5.4, §6) on a fresh game, without any screen.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopRulesTest
{
	private GameState _game;
	private ShopDay _day;

	[BeforeTest]
	public void Setup()
	{
		_game = GameState.NewGame();
		_day = new ShopDay(_game, new Random(1));
	}

	[TestCase]
	public void TheFirstCustomerIsAtTheDeskHalfAnHourAfterOpening()
	{
		AssertThat(_day.Clock).IsEqual(9 * 60 + 30);
		AssertThat(_day.IsClosed).IsFalse();
		AssertThat(_day.Customer!.Value.Budget).IsBetween(1, Customer.MaxBudget);
	}

	[TestCase]
	public void ServingACustomerPaysTenCoinsPerBudgetCoin()
	{
		int budget = _day.Customer!.Value.Budget;

		_day.Serve();

		AssertThat(_game.Money).IsEqual(100 + budget * 10);
		AssertThat(_day.Earned).IsEqual(budget * 10);
		AssertThat(_day.CustomersServed).IsEqual(1);
	}

	[TestCase]
	public void ABouquetTakesAnHourAndTheNextCustomerHalfAnHour()
	{
		_day.Serve();

		AssertThat(_day.Clock).IsEqual(11 * 60);
	}

	[TestCase]
	public void DecliningTakesTenMinutesAndPaysNothing()
	{
		_day.Decline();

		AssertThat(_day.Clock).IsEqual(10 * 60 + 10);
		AssertThat(_game.Money).IsEqual(100);
		AssertThat(_day.CustomersServed).IsEqual(0);
	}

	[TestCase]
	public void FiveBouquetsFillTheDayAndThenTheShopCloses()
	{
		for (int i = 0; i < 4; i++)
			_day.Serve();
		AssertThat(_day.IsClosed).IsFalse();
		AssertThat(_game.Day).IsEqual(1);

		_day.Serve();

		AssertThat(_day.IsClosed).IsTrue();
		AssertThat(_day.Clock).IsEqual(17 * 60);
		AssertThat(_day.CustomersServed).IsEqual(5);
		AssertThat(_game.Day).IsEqual(2);
	}

	[TestCase]
	public void ClosingEarlyEndsTheDay()
	{
		_day.Serve();

		_day.Close();
		_day.Serve();

		AssertThat(_day.IsClosed).IsTrue();
		AssertThat(_day.CustomersServed).IsEqual(1);
		AssertThat(_day.Day).IsEqual(1);
		AssertThat(_game.Day).IsEqual(2);
	}

	[TestCase]
	public void ClosingWiltsTodaysFlowers()
	{
		var daisy = new Seed(FlowerKind.Daisy, FlowerColour.White);
		_game.Plant(_game.Plots[0], daisy);
		_game.Water(_game.Plots[0]);
		_game.EndDay();
		_game.Harvest(_game.Plots[0]);

		_day.Close();

		AssertThat(_game.InventoryCount).IsEqual(0);
	}
}
