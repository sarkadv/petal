using System;
using GdUnit4;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>
/// The shop day's rules (GAMEPLAY.md §5.1, §5.4, §6) on a fresh game with a harvest of daisies and no story characters
/// (StoryRulesTest has those), without any screen.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ShopRulesTest
{
	private GameState _game;
	private Stem _daisy;
	private ShopDay _day;

	[BeforeTest]
	public void Setup()
	{
		_game = GameState.NewGame(stories: []);
		_daisy = _game.HarvestDaisies();
		_day = new ShopDay(_game, new Random(1));
	}

	private Review ServeADaisy() => _day.ServeStems(_game, _daisy);

	[TestCase]
	public void TheFirstCustomerIsAtTheDeskHalfAnHourAfterOpening()
	{
		AssertThat(_day.Clock).IsEqual(9 * 60 + 30);
		AssertThat(_day.IsClosed).IsFalse();
		AssertThat(_day.Customer!.Value.Budget).IsBetween(1, Customer.MaxBudget);
	}

	[TestCase]
	public void ServingACustomerPaysWhatTheirReviewSays()
	{
		var review = ServeADaisy();

		AssertThat(review).IsNotNull();
		AssertThat(_game.Money).IsEqual(100 + review.Payment);
		AssertThat(_day.Earned).IsEqual(review.Payment);
		AssertThat(_day.CustomersServed).IsEqual(1);
	}

	[TestCase]
	public void ABouquetTakesAnHourAndTheNextCustomerHalfAnHour()
	{
		ServeADaisy();

		AssertThat(_day.Clock).IsEqual(11 * 60);
	}

	[TestCase]
	public void AnEmptyBouquetCantBeServed()
	{
		AssertThat(_day.Serve(new Bouquet(_game))).IsNull();

		AssertThat(_day.Clock).IsEqual(9 * 60 + 30);
		AssertThat(_day.CustomersServed).IsEqual(0);
		AssertThat(_game.Money).IsEqual(100);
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
			ServeADaisy();
		AssertThat(_day.IsClosed).IsFalse();
		AssertThat(_game.Day).IsEqual(2);

		ServeADaisy();

		AssertThat(_day.IsClosed).IsTrue();
		AssertThat(_day.Clock).IsEqual(17 * 60);
		AssertThat(_day.CustomersServed).IsEqual(5);
		AssertThat(_game.Day).IsEqual(3);
	}

	[TestCase]
	public void ClosingEarlyEndsTheDay()
	{
		ServeADaisy();

		_day.Close();

		AssertThat(ServeADaisy()).IsNull();
		AssertThat(_day.IsClosed).IsTrue();
		AssertThat(_day.CustomersServed).IsEqual(1);
		AssertThat(_day.Day).IsEqual(2);
		AssertThat(_game.Day).IsEqual(3);
	}

	[TestCase]
	public void ClosingWiltsTodaysFlowers()
	{
		AssertThat(_game.InventoryCount).IsGreater(0);

		_day.Close();

		AssertThat(_game.InventoryCount).IsEqual(0);
	}
}
