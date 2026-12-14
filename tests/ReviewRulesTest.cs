using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>
/// How customers judge and pay for a bouquet (GAMEPLAY.md §5.6), on a fresh game with a harvest of two-star white
/// daisies (cheerful, wild; worth 2.5 each), without any screen.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class ReviewRulesTest
{
	private GameState _game;
	private Bouquet _bouquet;
	private Stem _daisy;

	private static readonly Stem RedTulip = new(FlowerKind.Tulip, FlowerColour.Red, 2);
	private static readonly Stem Fern = new(FlowerKind.Fern, FlowerColour.Green, 2);
	private static readonly Request Wild = Vibe("Something wild, like a meadow.", "wild");
	private static readonly Request Romantic = Vibe("It's our anniversary tonight.", "romantic");

	private static Request Vibe(string line, string tag) => Request.Vibe(new VibeLineData { Line = line, Tags = new[] { tag } });
	private static DecorationData Ribbon => GameData.Instance.Decoration(DecorationKind.Ribbon);

	[BeforeTest]
	public void Setup()
	{
		TranslationServer.SetLocale("en");
		_game = GameState.NewGame();
		_daisy = _game.HarvestDaisies();
		_bouquet = new Bouquet(_game);
	}

	private void HarvestLateDaisies()
	{
		_game = GameState.NewGame();
		_daisy = _game.HarvestDaisies(late: true);
		_bouquet = new Bouquet(_game);
	}

	private Review Judge(Request request, int budget = 1, DecorationData favourite = null) =>
		new(new Customer(request, budget, favourite, 0), _bouquet);

	[TestCase]
	public void AVibeFitsWhenItsFlowersHaveItsTags()
	{
		_bouquet.AddStems(_daisy, 5);

		AssertThat(Judge(Wild).Fits).IsTrue();
		AssertThat(Judge(Romantic).Fits).IsFalse();
	}

	[TestCase]
	public void GreeneryNeitherHelpsNorHurtsTheFit()
	{
		_game = GameState.NewGame();
		_game.Grow(new Seed(FlowerKind.Daisy, FlowerColour.White), new Seed(FlowerKind.Fern, FlowerColour.Green));
		_bouquet = new Bouquet(_game);
		_bouquet.AddStems(_daisy, 2);
		_bouquet.AddStems(Fern, 2);

		AssertThat(Judge(Wild).Fits).IsTrue();
		AssertThat(Judge(Romantic).Fits).IsFalse();
	}

	[TestCase]
	public void ASpecificRequestNeedsTheStemsAskedFor()
	{
		var fiveDaisies = Request.Specific(FlowerKind.Daisy, FlowerColour.White, 5);
		_bouquet.AddStems(_daisy, 3);
		AssertThat(Judge(fiveDaisies).Fits).IsFalse();

		_bouquet.AddStems(_daisy, 4);
		AssertThat(Judge(fiveDaisies).Fits).IsTrue();
	}

	[TestCase]
	public void StemsNotAskedForDontSpoilASpecificRequest()
	{
		_game = GameState.NewGame();
		var redTulip = new Seed(FlowerKind.Tulip, FlowerColour.Red);
		var daisy = new Seed(FlowerKind.Daisy, FlowerColour.White);
		_game.Grow(redTulip, redTulip, daisy, daisy);
		_bouquet = new Bouquet(_game);
		_bouquet.AddStems(RedTulip, 5);
		_bouquet.AddStems(_daisy, 5);

		AssertThat(Judge(Request.Specific(FlowerKind.Tulip, FlowerColour.Red, 5)).Fits).IsTrue();
	}

	[TestCase]
	public void AMissedWishMeansItDoesntFitAndTheCustomerSaysSo()
	{
		_bouquet.AddStems(_daisy, 5);
		var wildWithARibbon = Wild with { WishedDecoration = Ribbon };

		var review = Judge(wildWithARibbon);
		AssertThat(review.Fits).IsFalse();
		AssertThat(review.Feedback).IsEqual("Something's missing…");
		AssertThat(Translations.HasCzech(review.FeedbackLine)).IsTrue();

		_bouquet.Add(Ribbon);
		AssertThat(Judge(wildWithARibbon).Fits).IsTrue();
	}

	[TestCase]
	public void ASurpriseFitsAnythingButAMissedWish()
	{
		_bouquet.AddStems(_daisy, 5);
		var cellophane = GameData.Instance.Wrap(WrapKind.Cellophane);
		var surprise = Request.Surprise() with { WishedWrap = cellophane };

		AssertThat(Judge(Request.Surprise()).Fits).IsTrue();
		AssertThat(Judge(surprise).Fits).IsFalse();

		_bouquet.Use(cellophane);
		AssertThat(Judge(surprise).Fits).IsTrue();
	}

	[TestCase]
	public void BigEnoughIsThreeQuartersOfTheBudgetCap()
	{
		_bouquet.AddStems(_daisy, 4);
		AssertThat(Judge(Wild, budget: 1).BigEnough).IsFalse();

		_bouquet.AddStems(_daisy, 1);
		AssertThat(Judge(Wild, budget: 1).BigEnough).IsTrue();
		AssertThat(Judge(Wild, budget: 3).BigEnough).IsFalse();
	}

	[TestCase]
	public void DecorationsAddToTheValue()
	{
		_bouquet.AddStems(_daisy, 4);
		_bouquet.Add(Ribbon);

		AssertThat(Judge(Wild, budget: 1).BigEnough).IsTrue();
	}

	[TestCase]
	public void GoodQualityNeedsTwoStarsOnAverage()
	{
		_bouquet.AddStems(_daisy, 5);
		AssertThat(Judge(Wild).GoodQuality).IsTrue();

		HarvestLateDaisies();
		_bouquet.AddStems(_daisy, 5);
		AssertThat(Judge(Wild).GoodQuality).IsFalse();
	}

	[TestCase]
	public void PassingEveryCheckDelightsTheCustomerWhoTips()
	{
		_bouquet.AddStems(_daisy, 5);

		var review = Judge(Wild);

		AssertThat(review.Reaction).IsEqual(Reaction.Delighted);
		AssertThat(review.Tip).IsEqual(3);
		AssertThat(review.Payment).IsEqual(14 + 3);
		AssertThat(review.Feedback).IsEqual("It's just what I wanted!");
		AssertThat(Translations.HasCzech(review.FeedbackLine)).IsTrue();
	}

	[TestCase]
	public void EachFailedCheckTakesTheReactionDownAStep()
	{
		_bouquet.AddStems(_daisy, 5);

		var happy = Judge(Romantic, budget: 1);
		AssertThat(happy.Reaction).IsEqual(Reaction.Happy);
		AssertThat(happy.Tip).IsEqual(0);
		AssertThat(happy.Payment).IsEqual(13);

		var okay = Judge(Romantic, budget: 3);
		AssertThat(okay.Reaction).IsEqual(Reaction.Okay);
		AssertThat(okay.Payment).IsEqual(10);
	}

	[TestCase]
	public void ABouquetBeyondTheBudgetIsPaidOnlyUpToIt()
	{
		_bouquet.AddStems(_daisy, 18);

		AssertThat(Judge(Wild, budget: 2).Payment).IsEqual(33 + 6);
	}

	[TestCase]
	public void APoorBouquetStillEarnsSomethingAndTheCustomerSaysWhatsWrong()
	{
		HarvestLateDaisies();
		_bouquet.AddStems(_daisy, 1);

		var review = Judge(Romantic, budget: 3);

		AssertThat(review.Reaction).IsEqual(Reaction.Disappointed);
		AssertThat(review.Tip).IsEqual(0);
		AssertThat(review.Payment).IsEqual(1);
		AssertThat(review.Feedback).IsEqual("That's not quite what I asked for…");
		AssertThat(Translations.HasCzech(review.FeedbackLine)).IsTrue();
	}

	[TestCase]
	public void TheFirstFailedCheckIsMentioned()
	{
		_bouquet.AddStems(_daisy, 1);
		var small = Judge(Wild, budget: 3);
		AssertThat(small.Feedback).IsEqual("It's a little small…");
		AssertThat(Translations.HasCzech(small.FeedbackLine)).IsTrue();

		HarvestLateDaisies();
		_bouquet.AddStems(_daisy, 6);
		var tired = Judge(Wild, budget: 1);
		AssertThat(tired.Feedback).IsEqual("Some of these look a bit tired.");
		AssertThat(Translations.HasCzech(tired.FeedbackLine)).IsTrue();
	}

	[TestCase]
	public void ASurpriseDoublesTheTip()
	{
		_bouquet.AddStems(_daisy, 5);

		var review = Judge(Request.Surprise());

		AssertThat(review.Reaction).IsEqual(Reaction.Delighted);
		AssertThat(review.Tip).IsEqual(5);
		AssertThat(review.Payment).IsEqual(14 + 5);
	}

	[TestCase]
	public void ALovedDecorationLiftsTheReactionAStepAndTheCustomerSaysSo()
	{
		_bouquet.AddStems(_daisy, 5);
		_bouquet.Add(Ribbon);
		var card = GameData.Instance.Decoration(DecorationKind.Card);

		AssertThat(Judge(Romantic).Reaction).IsEqual(Reaction.Happy);
		AssertThat(Judge(Romantic, favourite: card).Reaction).IsEqual(Reaction.Happy);

		var review = Judge(Romantic, favourite: Ribbon);
		AssertThat(review.Reaction).IsEqual(Reaction.Delighted);
		AssertThat(review.Feedback).IsEqual("Ribbon! How lovely!");
		TranslationServer.SetLocale("cs");
		AssertThat(review.Feedback).IsEqual("Stuha! To je krása!");
	}
}
