using System;
using System.Collections.Generic;
using System.Linq;

namespace Petal;

public enum Reaction { Delighted, Happy, Okay, Disappointed }

/// <summary>
/// How a customer likes the bouquet they were handed (GAMEPLAY.md §5.6). Three yes/no checks: does it fit the
/// request, is it big enough for the budget, are the stems good quality. Each check passed lifts the reaction a step,
/// and so does a loved decoration. The reaction sets the payment and tip, and the customer says one line: about a
/// loved decoration, a missed wish, the first check that failed, or else praise.
/// </summary>
public sealed class Review
{
	private static GameData Data => GameData.Instance;

	public bool Fits { get; }
	public bool BigEnough { get; }
	public bool GoodQuality { get; }
	public Reaction Reaction { get; }
	/// <summary>
	/// What the customer pays, tip included; at least a coin, except from a story character who can't pay or pays a
	/// fixed amount (§5.7).
	/// </summary>
	public int Payment { get; }
	public int Tip { get; }
	/// <summary>The translation key of what the customer says about the bouquet; "{0}! How lovely!" takes the loved decoration's name.</summary>
	public string FeedbackLine { get; private set; }
	private DecorationData _loved;

	/// <summary>What the customer says about the bouquet, translated.</summary>
	public string Feedback => _loved == null
		? Language.Translate(FeedbackLine)
		: string.Format(Language.Translate(FeedbackLine), Language.Translate(_loved.Name));

	public Review(Customer customer, Bouquet bouquet)
	{
		var request = customer.Request;
		Fits = request.WishMet(bouquet) && FlowersFit(request, bouquet.Stems);
		BigEnough = bouquet.Value >= customer.BudgetCap * Data.FullSizeShare;
		GoodQuality = bouquet.Stems.Count > 0 && bouquet.Stems.Average(s => s.Quality) >= Data.GoodQualityStars;

		bool loved = customer.FavouriteDecoration is { } favourite && bouquet.Decorations.Contains(favourite);
		int steps = new[] { Fits, BigEnough, GoodQuality, loved }.Count(passed => passed);
		Reaction = (Reaction)Math.Max(0, (int)Reaction.Disappointed - steps);

		var reaction = Data.Reaction(Reaction);
		float tipShare = reaction.TipShare * (request.Kind == RequestKind.Surprise ? Data.SurpriseTipFactor : 1);
		float worth = Math.Min(bouquet.Value, customer.BudgetCap);
		if (customer.FixedPay is { } fixedPay)
			Payment = fixedPay;
		else
		{
			Tip = Round(worth * tipShare);
			Payment = Math.Max(1, Round(worth * reaction.Multiplier) + Tip);
		}

		if (loved && Reaction is Reaction.Delighted or Reaction.Happy)
		{
			_loved = customer.FavouriteDecoration;
			FeedbackLine = "{0}! How lovely!";
		}
		else if (!request.WishMet(bouquet))
			FeedbackLine = "Something's missing…";
		else if (!Fits)
			FeedbackLine = "That's not quite what I asked for…";
		else if (!BigEnough)
			FeedbackLine = "It's a little small…";
		else if (!GoodQuality)
			FeedbackLine = "Some of these look a bit tired.";
		else
			FeedbackLine = "It's just what I wanted!";
	}

	/// <summary>A story character says their own reply instead (§5.7), a translation key.</summary>
	public void ReplyWith(string reply)
	{
		FeedbackLine = reply;
		_loved = null;
	}

	/// <summary>
	/// Whether the flowers suit the request; greenery is left out. A vibe needs more than half the flowers to suit it,
	/// a specific request at least the stems asked for, and a surprise takes anything.
	/// </summary>
	private static bool FlowersFit(Request request, IReadOnlyList<Stem> stems)
	{
		if (request.Kind == RequestKind.Surprise) return true;
		var flowers = stems.Where(s => !s.Flower.IsFiller).ToList();
		int wanted = flowers.Count(request.Wants);
		return request.Kind == RequestKind.Specific ? wanted >= request.Count : wanted * 2 > flowers.Count;
	}

	private static int Round(float value) => (int)MathF.Round(value, MidpointRounding.AwayFromZero);
}
