using System;

namespace Petal;

/// <summary>
/// One day in the shop (GAMEPLAY.md §5): customers come to the desk one at a time until closing, and the clock only
/// moves on actions (§5.1). When the shop closes the day ends (§6). A customer is served a bouquet (§5.5) and pays for
/// it as much as they like it (§5.6). One of the first customers may be a story character (§5.7), whose story moves on
/// with how the bouquet fits, or with Decline.
/// </summary>
public class ShopDay
{
	private readonly GameState _game;
	private readonly Random _random;
	private readonly int _closingTime;
	/// <summary>Today's story character until their story has moved on or waited, and which arrival they are, from 0.</summary>
	private StoryVisit _story;
	private readonly int _storyArrival;
	private int _arrivals;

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
		_story = game.Regulars.Visitor(game);
		_storyArrival = _random.Next(Data.StoryArrivals);
		NextCustomer();
	}

	/// <summary>
	/// Hands the bouquet to the customer at the desk, who pays what their review of it says, a story character replying
	/// in their own words; null if it can't be served.
	/// </summary>
	public Review Serve(Bouquet bouquet)
	{
		if (Customer is not { } customer || !_game.HandOver(bouquet)) return null;
		var review = new Review(customer, bouquet);
		_game.Earn(review.Payment);
		Earned += review.Payment;
		CustomersServed++;
		if (Resolve(customer, review.Fits ? StoryOutcome.Good : StoryOutcome.Poor) is { } reply)
			review.ReplyWith(reply);
		PassTime(Data.BouquetMinutes);
		NextCustomer();
		return review;
	}

	/// <summary>Sends the customer at the desk off; returns what they say as they go, a translation key.</summary>
	public string Decline()
	{
		if (Customer is not { } customer) return null;
		string farewell = Resolve(customer, StoryOutcome.Declined) ?? "Maybe next time!";
		PassTime(Data.DeclineMinutes);
		NextCustomer();
		return farewell;
	}

	/// <summary>Closing early is always allowed (§5.1).</summary>
	public void Close()
	{
		if (!IsClosed)
			Shut();
	}

	/// <summary>Moves today's story on if this is the story character; returns their reply.</summary>
	private string Resolve(Customer customer, StoryOutcome outcome)
	{
		if (customer.Visit != _story) return null;
		_story = null;
		return _game.Regulars.Resolve(customer.Visit, outcome, Day);
	}

	/// <summary>
	/// The next customer comes in if they'd reach the desk before closing time: today's story character on their
	/// arrival, otherwise someone random. If not, the shop closes.
	/// </summary>
	private void NextCustomer()
	{
		if (Clock + Data.ArrivalMinutes < _closingTime)
		{
			Clock += Data.ArrivalMinutes;
			Customer = _arrivals++ == _storyArrival && _story != null
				? Petal.Customer.ForBeat(_story)
				: Petal.Customer.Random(_game, _random, _game.Regulars.DropIn(Day, _random));
		}
		else
		{
			Clock = _closingTime;
			Shut();
		}
	}

	/// <summary>A story character still at the desk, or yet to come in, counts as declined, without a word.</summary>
	private void Shut()
	{
		_game.Regulars.Resolve(_story, StoryOutcome.Declined, Day);
		_story = null;
		Customer = null;
		_game.EndDay(new DayResult(Day, CustomersServed, Earned));
	}

	private void PassTime(int minutes) => Clock = Math.Min(Clock + minutes, _closingTime);
}
