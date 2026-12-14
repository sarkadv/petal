using System;

namespace Petal;

/// <summary>
/// One day in the shop (GAMEPLAY.md §5): customers come to the desk one at a time until closing, and the clock only
/// moves on actions (§5.1). When the shop closes the day ends (§6). A customer is served a bouquet (§5.5) and pays for
/// it as much as they like it (§5.6).
/// </summary>
public class ShopDay
{
	private readonly GameState _game;
	private readonly Random _random;
	private readonly int _closingTime;

	/// <summary>The game day this shop day belongs to, which stays the same once the day has ended.</summary>
	public int Day { get; }
	/// <summary>Minutes since midnight.</summary>
	public int Clock { get; private set; }
	/// <summary>The customer at the desk; null once the shop has closed.</summary>
	public Customer? Customer { get; private set; }
	public bool IsClosed => Customer is null;
	public int CustomersServed { get; private set; }
	public int Earned { get; private set; }

	private static GameData Data => GameData.Instance;

	public ShopDay(GameState game, Random random = null)
	{
		_game = game;
		_random = random ?? Random.Shared;
		Day = game.Day;
		Clock = Data.ShopOpensAt * 60;
		_closingTime = Data.ShopClosesAt * 60;
		NextCustomer();
	}

	/// <summary>Hands the bouquet to the customer at the desk, who pays what their review of it says; null if it can't be served.</summary>
	public Review Serve(Bouquet bouquet)
	{
		if (Customer is not { } customer || !_game.HandOver(bouquet)) return null;
		var review = new Review(customer, bouquet);
		_game.Earn(review.Payment);
		Earned += review.Payment;
		CustomersServed++;
		PassTime(Data.BouquetMinutes);
		NextCustomer();
		return review;
	}

	public void Decline()
	{
		if (IsClosed) return;
		PassTime(Data.DeclineMinutes);
		NextCustomer();
	}

	/// <summary>Closing early is always allowed (§5.1).</summary>
	public void Close()
	{
		if (!IsClosed)
			Shut();
	}

	/// <summary>The next customer comes in if they'd reach the desk before closing time; otherwise the shop closes.</summary>
	private void NextCustomer()
	{
		if (Clock + Data.ArrivalMinutes < _closingTime)
		{
			Clock += Data.ArrivalMinutes;
			Customer = Petal.Customer.Random(_game, _random);
		}
		else
		{
			Clock = _closingTime;
			Shut();
		}
	}

	private void Shut()
	{
		Customer = null;
		_game.EndDay(new DayResult(Day, CustomersServed, Earned));
	}

	private void PassTime(int minutes) => Clock = Math.Min(Clock + minutes, _closingTime);
}
