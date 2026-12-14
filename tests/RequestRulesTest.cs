using System;
using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>What customers ask for (GAMEPLAY.md §5.3), on a fresh game with a harvest of daisies, without any screen.</summary>
[TestSuite]
[RequireGodotRuntime]
public class RequestRulesTest
{
	private GameState _game;

	private static GameData Data => GameData.Instance;

	[BeforeTest]
	public void Setup()
	{
		TranslationServer.SetLocale("en");
		_game = GameState.NewGame();
		_game.HarvestDaisies();
	}

	[AfterTest]
	public void TearDown() => TranslationServer.SetLocale("en");

	private List<Request> ManyRequests(RequestKind? kind = null)
	{
		var random = new Random(1);
		return Enumerable.Range(0, 1000).Select(_ => Request.Random(_game, random))
			.Where(r => kind == null || r.Kind == kind).ToList();
	}

	[TestCase]
	public void MostCustomersAskForAVibe()
	{
		var requests = ManyRequests();

		AssertThat(requests.Count(r => r.Kind == RequestKind.Vibe)).IsGreater(600);
		AssertThat(requests.Count(r => r.Kind == RequestKind.Specific)).IsGreater(50);
		AssertThat(requests.Count(r => r.Kind == RequestKind.Surprise)).IsGreater(50);
	}

	[TestCase]
	public void SpecificRequestsNameFiveToSevenOfAnUnlockedFlowerButNeverGreenery()
	{
		var unlocked = _game.UnlockedFlowers.Where(f => !f.IsFiller).Select(f => f.Kind).ToList();

		foreach (var request in ManyRequests(RequestKind.Specific))
		{
			AssertThat(unlocked).Contains(request.Flower);
			AssertThat(Data.Flower(request.Flower).Colours).Contains(request.Colour);
			AssertThat(request.Count).IsBetween(5, 7);
		}
	}

	[TestCase]
	public void MostSpecificRequestsAreForTodaysFlowers()
	{
		var requests = ManyRequests(RequestKind.Specific);

		AssertThat(requests.Count(r => r.Flower == FlowerKind.Daisy)).IsGreater(requests.Count * 6 / 10);
	}

	[TestCase]
	public void SpecificRequestsOnlyAskForStemCountsTheyCanSay()
	{
		AssertThat(Data.MinSpecificStems).IsGreaterEqual(Request.FewestStems);
		AssertThat(Data.MaxSpecificStems).IsBetween(Data.MinSpecificStems, Request.MostStems);
	}

	[TestCase]
	public void VibesAreOnesThatUnlockedFlowersCanSuit()
	{
		var tags = _game.UnlockedFlowers.SelectMany(f => f.Tags).ToHashSet();
		var vibes = ManyRequests(RequestKind.Vibe);

		AssertThat(vibes.All(r => r.Tags.Any(tags.Contains))).IsTrue();
		AssertThat(vibes.Any(r => r.Line == "Something calm and soothing.")).IsFalse();
	}

	[TestCase]
	public void RequestsReadAsSentencesInEitherLanguage()
	{
		var tulips = Request.Specific(FlowerKind.Tulip, FlowerColour.Red, 6);
		var daisies = Request.Specific(FlowerKind.Daisy, FlowerColour.White, 5);

		AssertThat(tulips.Text).IsEqual("Six red tulips, please.");
		AssertThat(daisies.Text).IsEqual("Five daisies, please.");
		TranslationServer.SetLocale("cs");
		AssertThat(tulips.Text).IsEqual("Šest červených tulipánů, prosím.");
		AssertThat(daisies.Text).IsEqual("Pět kopretin, prosím.");
		AssertThat(Request.Surprise().Text).IsEqual("Překvapte mě!");
	}

	[TestCase]
	public void HalfOfCustomersAddAWishForANicerWrapOrADecoration()
	{
		var wishes = ManyRequests().Where(r => r.HasWish).ToList();

		AssertThat(wishes.Count).IsBetween(400, 600);
		AssertThat(wishes.Any(r => r.WishedWrap != null)).IsTrue();
		AssertThat(wishes.Any(r => r.WishedDecoration != null)).IsTrue();
		AssertThat(wishes.Any(r => r.WishedWrap is { IsFree: true })).IsFalse();
	}

	[TestCase]
	public void AWishIsSaidAfterTheRequest()
	{
		var meadow = Data.VibeLines.First(l => l.Line == "Something wild, like a meadow.");
		var request = Request.Vibe(meadow) with { WishedWrap = Data.Wrap(WrapKind.Newspaper) };

		AssertThat(request.Text).IsEqual("Something wild, like a meadow. Newspaper, if you can.");
		TranslationServer.SetLocale("cs");
		AssertThat(request.Text).IsEqual("Něco divokého, jako louka. Noviny, jestli to jde.");
	}

	[TestCase]
	public void EveryRequestIsInCzech()
	{
		var everyRequest = Requests.EverySpecific(Data.MinSpecificStems)
			.Concat(Data.VibeLines.Select(Request.Vibe))
			.Concat(Request.Surprise().WithEachWish());
		foreach (var key in everyRequest.SelectMany(r => r.TranslationKeys))
			AssertThat(Translations.HasCzech(key)).OverrideFailureMessage(key).IsTrue();

		var everyCount = Enumerable.Range(Data.MinSpecificStems, Data.MaxSpecificStems - Data.MinSpecificStems + 1)
			.Select(count => Request.Specific(FlowerKind.Daisy, FlowerColour.White, count)).ToList();
		var english = everyCount.Select(r => r.Text).ToList();
		TranslationServer.SetLocale("cs");
		AssertThat(everyCount.Select(r => r.Text).Intersect(english)).IsEmpty();
	}
}
