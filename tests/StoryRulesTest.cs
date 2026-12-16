using System;
using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>Story characters and regulars (GAMEPLAY.md §5.7) on made-up stories, without any screen.</summary>
[TestSuite]
[RequireGodotRuntime]
public class StoryRulesTest
{
	private static GameData Data => GameData.Instance;
	private float _regularVisitChance;
	private GameState _game;

	[BeforeTest]
	public void Setup()
	{
		TranslationServer.SetLocale("en");
		_regularVisitChance = Data.RegularVisitChance;
	}

	[AfterTest]
	public void TearDown() => Data.RegularVisitChance = _regularVisitChance;

	private Regulars Regulars => _game.Regulars;

	private void Start(params StoryData[] stories) => _game = GameState.NewGame(stories);

	private StoryVisit Visitor => Regulars.Visitor(_game);

	/// <summary>Today's story character gets the outcome; returns their reply.</summary>
	private string Visit(StoryOutcome outcome) => Regulars.Resolve(Visitor, outcome, _game.Day);

	/// <summary>Today's story character gets a good bouquet, then the night passes.</summary>
	private void GoodDay()
	{
		Visit(StoryOutcome.Good);
		_game.EndDay();
	}

	private StoryProgress Of(StoryData story) => Regulars.Of(story);

	/// <summary>A shop day on a harvest of daisies, which are cheerful, with today's story character at the desk.</summary>
	private (ShopDay Day, Stem Daisy) OpenShopWithDaisies()
	{
		var daisy = _game.HarvestDaisies();
		var day = new ShopDay(_game, new Random(1));
		while (day.Customer!.Value.Visit?.Beat == null)
			day.Decline();
		return (day, daisy);
	}

	/// <summary>Declines every customer of a new day; returns which arrivals, from 0, were story characters.</summary>
	private List<int> StoryArrivalsOfADay(int seed)
	{
		Start(Stories.Story("a"), Stories.Story("b"));
		var day = new ShopDay(_game, new Random(seed));
		var arrivals = new List<int>();
		for (int i = 0; !day.IsClosed; i++)
		{
			if (day.Customer!.Value.Visit?.Beat != null)
				arrivals.Add(i);
			day.Decline();
		}
		return arrivals;
	}

	[TestCase]
	public void OneStoryCharacterComesInADayAtRandomAmongTheFirstFourCustomers()
	{
		var arrivals = Enumerable.Range(0, 40).Select(StoryArrivalsOfADay).ToList();

		AssertThat(arrivals.All(a => a.Count == 1)).IsTrue();
		AssertThat(arrivals.Select(a => a[0]).Distinct().Order()).ContainsExactly(0, 1, 2, 3);
	}

	[TestCase]
	public void AStoryCharacterSaysTheirLineAndOthersDont()
	{
		var a = Stories.Story("a");
		Start(a);
		var (day, _) = OpenShopWithDaisies();

		AssertThat(day.Customer!.Value.Name).IsEqual("a");
		AssertThat(day.Customer!.Value.Line).IsEqual("a says line 1.");
		AssertThat(day.Customer!.Value.Ask).IsEqual("a asks 1.");

		day.Decline();
		AssertThat(day.Customer!.Value.Visit).IsNull();
		AssertThat(day.Customer!.Value.Name).IsNull();
	}

	[TestCase]
	public void ABeatIsNotDueUntilItsGapHasPassed()
	{
		var a = Stories.Story("a");
		a.At(2).GapDays = 2;
		Start(a);
		GoodDay();

		AssertThat(Visitor).IsNull();
		_game.EndDay();
		AssertThat(Visitor.Beat).IsEqual(a.At(2));
	}

	[TestCase]
	public void UrgentBeatsComeFirstThenWhoeverHasWaitedLongest()
	{
		StoryData a = Stories.Story("a"), b = Stories.Story("b"), c = Stories.Story("c");
		a.At(2).GapDays = 3;
		b.At(2).GapDays = 2;
		Start(a, b, c);
		GoodDay();
		GoodDay();
		GoodDay();
		AssertThat(Of(c).HasStarted).IsTrue();

		AssertThat(Visitor.Story).IsEqual(a);
		b.At(2).Urgent = true;
		AssertThat(Visitor.Story).IsEqual(b);
	}

	[TestCase]
	public void ANewCharacterComesInOnlyWhenNobodyIsDue()
	{
		StoryData a = Stories.Story("a", 3), b = Stories.Story("b");
		a.At(3).GapDays = 2;
		Start(a, b);

		GoodDay();
		AssertThat(Visitor.Beat).IsEqual(a.At(2));
		GoodDay();
		AssertThat(Visitor.Beat).IsEqual(b.At(1));
	}

	[TestCase]
	public void CharactersOnlyComeInOnceTheirGateIsOpen()
	{
		var a = Stories.Story("a", 1);
		var late = Stories.Story("late");
		late.EarliestDay = 2;
		var crossover = Stories.Story("crossover", 1);
		crossover.AfterBeat = "a.1";
		var sunflowers = Stories.Story("sunflowers");
		sunflowers.NeedsFlowers.Add(FlowerKind.Sunflower);
		Start(sunflowers, crossover, late, a);

		AssertThat(Visitor.Story).IsEqual(a);
		GoodDay();
		AssertThat(Visitor.Story).IsEqual(crossover);
		GoodDay();
		AssertThat(Visitor.Story).IsEqual(late);
		for (int i = 0; i < 8; i++)
			GoodDay();
		AssertThat(Of(sunflowers).HasStarted).IsFalse();
	}

	[TestCase]
	public void AFittingBouquetFollowsTheGoodBranchEvenIfItsSmall()
	{
		var a = Stories.Story("a", 3);
		a.At(1).PoorNext = "a.3";
		Start(a);
		var (day, daisy) = OpenShopWithDaisies();

		var review = day.ServeStems(_game, daisy);

		AssertThat(review.Fits).IsTrue();
		AssertThat(review.BigEnough).IsFalse();
		AssertThat(review.FeedbackLine).IsEqual("a likes 1.");
		AssertThat(Of(a).Beat).IsEqual(a.At(2));
	}

	[TestCase]
	public void APoorBouquetFollowsThePoorBranchWithTheSharedReply()
	{
		var a = Stories.Story("a", 3);
		a.At(1).Request = new StoryRequest { Kind = RequestKind.Vibe, Tags = new[] { "romantic" } };
		a.At(1).PoorNext = "a.3";
		Start(a);
		var (day, daisy) = OpenShopWithDaisies();

		var review = day.ServeStems(_game, daisy, 5);

		AssertThat(review.FeedbackLine).IsEqual(Data.PoorReply);
		AssertThat(Of(a).Beat).IsEqual(a.At(3));
	}

	[TestCase]
	public void DecliningABeatThatCanWaitBringsItBackTheNextDay()
	{
		var a = Stories.Story("a");
		Start(a);
		GoodDay();

		AssertThat(Visit(StoryOutcome.Declined)).IsEqual(Data.WaitReply);
		_game.EndDay();

		AssertThat(Visitor.Beat).IsEqual(a.At(2));
	}

	[TestCase]
	public void ADeclinedReplyWithNoNextBeatStillWaits()
	{
		var a = Stories.Story("a");
		a.At(1).DeclinedReply = "Never mind.";
		Start(a);

		AssertThat(Visit(StoryOutcome.Declined)).IsEqual("Never mind.");

		AssertThat(Of(a).Beat).IsEqual(a.At(1));
	}

	[TestCase]
	public void DecliningAnUrgentBeatFollowsItsDeclinedOutcome()
	{
		var a = Stories.Story("a", 3);
		a.At(1).Urgent = true;
		a.At(1).DeclinedNext = "a.3";
		a.At(1).DeclinedReply = "Then I'll go elsewhere.";
		Start(a);

		AssertThat(Visit(StoryOutcome.Declined)).IsEqual("Then I'll go elsewhere.");

		AssertThat(Of(a).Beat).IsEqual(a.At(3));
	}

	[TestCase]
	public void ClosingWithAStoryCharacterAtTheDeskCountsAsDeclined()
	{
		var a = Stories.Story("a");
		a.At(1).Urgent = true;
		a.At(1).DeclinedNext = "a.gone";
		Start(a);
		var (day, _) = OpenShopWithDaisies();

		day.Close();

		AssertThat(Of(a).Ending.Id).IsEqual("a.gone");
	}

	[TestCase]
	public void ClosingBeforeTheStoryCharacterComesInCountsAsDeclined()
	{
		var a = Stories.Story("a");
		a.At(1).Urgent = true;
		a.At(1).DeclinedNext = "a.gone";
		Start(a);
		var day = Enumerable.Range(0, 10).Select(seed => new ShopDay(_game, new Random(seed)))
			.First(d => d.Customer!.Value.Visit == null);

		day.Close();

		AssertThat(Of(a).Ending.Id).IsEqual("a.gone");
	}

	[TestCase]
	public void AGoneCharacterNeverComesBack()
	{
		var a = Stories.Story("a");
		a.At(1).DeclinedNext = "a.gone";
		Start(a);
		Visit(StoryOutcome.Declined);
		Data.RegularVisitChance = 1;

		for (int i = 0; i < 5; i++)
		{
			_game.EndDay();
			AssertThat(Visitor).IsNull();
			AssertThat(Regulars.DropIn(_game.Day, new Random(i))).IsNull();
		}
	}

	[TestCase]
	public void FinishedCharactersDropInWithTheirEndingsLinesButNotTwoDaysRunning()
	{
		var a = Stories.Story("a", 1);
		Start(a);
		GoodDay();
		AssertThat(Of(a).IsRegular).IsTrue();
		AssertThat(Visitor).IsNull();
		Data.RegularVisitChance = 1;

		var visit = Regulars.DropIn(_game.Day, new Random(1));
		AssertThat(visit).IsNull();
		_game.EndDay();
		visit = Regulars.DropIn(_game.Day, new Random(1));
		AssertThat(Regulars.DropIn(_game.Day + 1, new Random(1))).IsNull();

		var customer = Customer.Random(_game, new Random(1), visit);
		AssertThat(customer.Name).IsEqual("a");
		AssertThat(customer.Look).IsEqual(a.Look);
		AssertThat(customer.Line).IsEqual($"a is a regular. {customer.Request.Text}");
		AssertThat(customer.Ask).IsEqual(customer.Request.Text);
	}

	[TestCase]
	public void ACharacterWhoCantPayIsJudgedAsOfferingACoinButPaysNothing()
	{
		Start(Stories.Story("a", budget: 0));
		var (day, daisy) = OpenShopWithDaisies();
		AssertThat(day.Customer!.Value.BudgetCap).IsEqual(Data.BudgetCaps[0]);

		var review = day.ServeStems(_game, daisy, 8);

		AssertThat(review.Reaction).IsEqual(Reaction.Delighted);
		AssertThat(review.Payment).IsEqual(0);
		AssertThat(_game.Money).IsEqual(Data.StartingMoney);
	}

	[TestCase]
	public void AFixedPaymentIsPaidWhateverTheBouquet()
	{
		var a = Stories.Story("a");
		a.At(1).Request = new StoryRequest { Kind = RequestKind.Vibe, Tags = new[] { "romantic" } };
		a.At(1).FixedPay = 1000;
		Start(a);
		var (day, daisy) = OpenShopWithDaisies();

		var review = day.ServeStems(_game, daisy);

		AssertThat(review.Fits).IsFalse();
		AssertThat(review.Payment).IsEqual(1000);
		AssertThat(review.Tip).IsEqual(0);
	}

	/// <summary>Every beat and ending id a beat can lead to.</summary>
	private static IEnumerable<string> Nexts(StoryBeatData beat) =>
		new[] { beat.Next, beat.PoorNext, beat.DeclinedNext }.Where(n => n != "");

	/// <summary>Every translation key of a story.</summary>
	private static IEnumerable<string> Keys(StoryData story) =>
		new[] { story.Name }
			.Concat(story.Beats.SelectMany(b => new[] { b.Speaker, b.Line, b.Ask, b.GoodReply, b.PoorReply, b.DeclinedReply }))
			.Concat(story.Endings.SelectMany(e => e.RegularLines))
			.Where(k => k != "");

	[TestCase]
	public void EveryStoryIsComplete()
	{
		AssertThat(Data.Stories.Count).IsGreater(0);
		AssertThat(Data.Stories.Select(s => s.Id).Distinct().Count()).IsEqual(Data.Stories.Count);
		foreach (var story in Data.Stories)
		{
			var ids = story.Beats.Select(b => b.Id).Concat(story.Endings.Select(e => e.Id)).ToList();
			AssertThat(ids.Distinct().Count()).OverrideFailureMessage($"{story.Id}: ids repeat").IsEqual(ids.Count);

			foreach (var beat in story.Beats)
			{
				foreach (var next in Nexts(beat))
					AssertThat(ids).OverrideFailureMessage($"{beat.Id} leads to {next}").Contains(next);
				AssertThat(beat.Next).OverrideFailureMessage($"{beat.Id} has no next").IsNotEmpty();
				if (beat.Urgent)
					AssertThat(beat.DeclinedNext).OverrideFailureMessage($"{beat.Id} is urgent but can wait").IsNotEmpty();
				AssertThat(beat.Request).OverrideFailureMessage($"{beat.Id} has no request").IsNotNull();
				if (beat.Request.Kind == RequestKind.Specific)
				{
					var flower = Data.Flower(beat.Request.Flower);
					AssertThat(flower.UnlockedAtStart || story.NeedsFlowers.Contains(flower.Kind))
						.OverrideFailureMessage($"{beat.Id} asks for {flower.Name}, which may not be unlocked").IsTrue();
				}
			}

			var reached = new HashSet<string> { story.Beats[0].Id };
			var toVisit = new Queue<StoryBeatData>(new[] { story.Beats[0] });
			while (toVisit.TryDequeue(out var beat))
				foreach (var next in Nexts(beat).Where(reached.Add))
					if (story.Beat(next) is { } nextBeat)
						toVisit.Enqueue(nextBeat);
			AssertThat(ids.Except(reached)).OverrideFailureMessage($"{story.Id}: some beats and endings can't be reached")
				.IsEmpty();

			foreach (var key in Keys(story))
			{
				AssertThat(Language.Translate(key)).OverrideFailureMessage($"{key} has no English").IsNotEqual(key);
				AssertThat(Translations.HasCzech(key)).OverrideFailureMessage($"{key} has no Czech").IsTrue();
			}
		}
	}
}
