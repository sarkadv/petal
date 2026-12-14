using System;
using System.Collections.Generic;
using System.Linq;

namespace Petal;

public enum RequestKind { Vibe, Specific, Surprise }

/// <summary>
/// What a customer asks for (GAMEPLAY.md §5.3). Most ask for a <see cref="RequestKind.Vibe"/>, a mood or occasion
/// matched by flower tags; some ask for a number of one flower in one colour; some just want a surprise. Customers
/// only name flowers the player has unlocked, and mostly ones in today's inventory. Some add a wish for a particular
/// wrap or decoration.
/// </summary>
public sealed record Request(RequestKind Kind, string Line, string[] Tags = null, FlowerKind Flower = default,
	FlowerColour Colour = default, int Count = 0, WrapData WishedWrap = null, DecorationData WishedDecoration = null)
{
	/// <summary>Numbers are written out in specific requests; five or more, so Czech needs no agreement with the flower.</summary>
	private static readonly string[] Numbers = { "Five", "Six", "Seven", "Eight", "Nine" };

	/// <summary>The fewest and most stems a specific request can ask for: the numbers it has words for.</summary>
	public const int FewestStems = 5;
	public static int MostStems => FewestStems + Numbers.Length - 1;

	private static GameData Data => GameData.Instance;

	public static Request Vibe(VibeLineData line) => new(RequestKind.Vibe, line.Line, line.Tags);

	public static Request Surprise() => new(RequestKind.Surprise, Data.SurpriseLine);

	/// <summary>
	/// "Six red tulips, please." Put together from translated parts: the sentence ("{0} {1}, please."), the number,
	/// the colour ("red {0}") and the flower's plural ("tulips"). The colour and plural keys hold the form that follows
	/// five or more (<i>pět červených tulipánů</i>). A flower that comes in one colour isn't named by it.
	/// </summary>
	public static Request Specific(FlowerKind flower, FlowerColour colour, int count) =>
		new(RequestKind.Specific, "{0} {1}, please.", Flower: flower, Colour: colour, Count: count);

	/// <summary>What the customer says, translated, with their wish after it.</summary>
	public string Text
	{
		get
		{
			string said = Kind == RequestKind.Specific ? SpecificText() : Language.Translate(Line);
			return Wish == null ? said : $"{said} {string.Format(Language.Translate(WishLine), Language.Translate(Wish))}";
		}
	}

	private string SpecificText()
	{
		string flowers = Language.Translate(Data.Flower(Flower).Plural);
		if (ColourKey != null)
			flowers = string.Format(Language.Translate(ColourKey), flowers);
		return string.Format(Language.Translate(Line), Language.Translate(NumberKey), flowers);
	}

	private string NumberKey => Numbers[Count - FewestStems];

	private string ColourKey => Data.Flower(Flower).ComesInColours ? $"{Colour.ToString().ToLowerInvariant()} {{0}}" : null;

	/// <summary>Every translation key <see cref="Text"/> is put together from.</summary>
	public IEnumerable<string> TranslationKeys
	{
		get
		{
			yield return Line;
			if (Kind == RequestKind.Specific)
			{
				yield return NumberKey;
				yield return Data.Flower(Flower).Plural;
				if (ColourKey != null)
					yield return ColourKey;
			}
			if (Wish != null)
			{
				yield return WishLine;
				yield return Wish;
			}
		}
	}

	/// <summary>What the customer adds to the request for their wish: "Newspaper, if you can."</summary>
	private const string WishLine = "{0}, if you can.";

	/// <summary>The name of the wrap or decoration the customer wishes for, a translation key; null if they have none.</summary>
	public string Wish => WishedWrap?.Name ?? WishedDecoration?.Name;

	public bool HasWish => WishedWrap != null || WishedDecoration != null;

	/// <summary>This request with each wish a customer can add: any wrap but the free one, or any decoration.</summary>
	public IEnumerable<Request> WithEachWish() =>
		Data.Wraps.Where(w => !w.IsFree).Select(w => this with { WishedWrap = w })
			.Concat(Data.Decorations.Select(d => this with { WishedDecoration = d }));

	public bool WishMet(Bouquet bouquet) =>
		(WishedWrap == null || bouquet.Wrap == WishedWrap)
		&& (WishedDecoration == null || bouquet.Decorations.Contains(WishedDecoration));

	public bool Wants(Stem stem) => Kind switch
	{
		RequestKind.Specific => stem.Kind == Flower && stem.Colour == Colour,
		RequestKind.Vibe => stem.Flower.Tags.Intersect(Tags).Any(),
		_ => true,
	};

	public static Request Random(GameState game, Random random)
	{
		var request = RandomRequest(game, random);
		return random.NextDouble() < Data.WishChance ? random.Pick(request.WithEachWish().ToList()) : request;
	}

	private static Request RandomRequest(GameState game, Random random)
	{
		double roll = random.NextDouble();
		if (roll < Data.SurpriseRequestChance)
			return Surprise();
		if (roll < Data.SurpriseRequestChance + Data.SpecificRequestChance)
			return RandomSpecific(game, random);
		return RandomVibe(game, random) ?? Surprise();
	}

	private static Request RandomSpecific(GameState game, Random random)
	{
		var unlocked = game.UnlockedFlowers.Where(f => !f.IsFiller)
			.SelectMany(f => f.Colours.Select(c => (f.Kind, Colour: c)));
		var inStock = game.Inventory.Where(s => !s.Stem.Flower.IsFiller).Select(s => (s.Stem.Kind, s.Stem.Colour));
		var (flower, colour) = random.Pick(FromStockOrAll(random, inStock, unlocked).ToList());
		return Specific(flower, colour, random.Next(Data.MinSpecificStems, Data.MaxSpecificStems + 1));
	}

	/// <summary>A line that unlocked flowers can suit, and more often one that today's flowers suit; null if none can.</summary>
	private static Request RandomVibe(GameState game, Random random)
	{
		var unlocked = game.UnlockedFlowers.SelectMany(f => f.Tags).ToHashSet();
		var inStock = game.Inventory.SelectMany(s => s.Stem.Flower.Tags).ToHashSet();
		var suitable = Data.VibeLines.Where(l => l.Tags.Any(unlocked.Contains));
		var fromStock = suitable.Where(l => l.Tags.Any(inStock.Contains));
		var lines = FromStockOrAll(random, fromStock, suitable).ToList();
		return lines.Count > 0 ? Vibe(random.Pick(lines)) : null;
	}

	private static IEnumerable<T> FromStockOrAll<T>(Random random, IEnumerable<T> inStock, IEnumerable<T> all) =>
		inStock.Any() && random.NextDouble() < Data.RequestFromStockChance ? inStock : all;
}
