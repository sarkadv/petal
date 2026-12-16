using System.IO;
using System.Text.Json;
using GdUnit4;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>Saving and loading games in the save slots (GAMEPLAY.md §2), without any screen.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SaveRulesTest
{
	private static readonly Seed Daisy = new(FlowerKind.Daisy, FlowerColour.White);
	private static readonly Seed RedTulip = new(FlowerKind.Tulip, FlowerColour.Red);

	[BeforeTest]
	public void Setup() => TestSaves.Use();

	[AfterTest]
	public void TearDown() => TestSaves.Restore();

	/// <summary>The save as JSON, without the time it was made, to compare two games.</summary>
	private static string Snapshot(GameState game) =>
		JsonSerializer.Serialize(game.ToSave() with { SavedAt = default }, GameSaveJson.Default.GameSave);

	/// <summary>A game a few days in, with something in every part of the save.</summary>
	private static void PlayAFewDays(GameState game)
	{
		var plots = game.Plots;
		game.Plant(plots[0], Daisy);
		game.Water(plots[0]);
		game.BuyFertilizer(FertilizerKind.Bloom);
		game.BuyFertilizer(FertilizerKind.Bloom);
		game.Fertilize(plots[0], FertilizerKind.Bloom);
		game.Plant(plots[1], RedTulip);
		game.Water(plots[1]);
		game.Fertilize(plots[1], FertilizerKind.Bloom);
		game.BuySeed(RedTulip);
		game.EndDay(new DayResult(game.Day, 2, 31));
		game.Water(plots[1]);
		game.EndDay();
	}

	[TestCase]
	public void ASavedGameLoadsBackTheSame()
	{
		var game = GameState.NewGame();
		PlayAFewDays(game);

		var loaded = GameState.FromSave(game.ToSave());

		AssertThat(Snapshot(loaded)).IsEqual(Snapshot(game));
		AssertThat(loaded.Plots[0].BaseQuality).IsEqual(game.Plots[0].BaseQuality);
		AssertThat(loaded.Plots[0].BloomStarChance).IsEqual(game.Plots[0].BloomStarChance);
	}

	[TestCase]
	public void StoryProgressIsSavedAndLoaded()
	{
		var game = GameState.NewGame();
		game.EndDay();
		var visit = game.Regulars.Visitor(game);
		AssertThat(visit).IsNotNull();
		game.Regulars.Resolve(visit, StoryOutcome.Good, game.Day);

		var loaded = GameState.FromSave(game.ToSave()).Regulars.Of(visit.Story);

		AssertThat(loaded.Beat.Id).IsEqual(visit.Beat.Next);
		AssertThat(loaded.LastVisit).IsEqual(2);
		AssertThat(loaded.HasPassed(visit.Beat.Id)).IsTrue();
		AssertThat(Snapshot(GameState.FromSave(game.ToSave()))).IsEqual(Snapshot(game));
	}

	[TestCase]
	public void ANewGameInASlotIsSavedStraightAway()
	{
		GameState.StartNewGame(2);

		var save = SaveSlots.Read(2);
		AssertThat(save).IsNotNull();
		AssertThat(save.Day).IsEqual(1);
		AssertThat(save.Money).IsEqual(100);
		AssertThat(SaveSlots.Read(1)).IsNull();
	}

	[TestCase]
	public void AGameInASlotIsSavedEachMorning()
	{
		GameState.StartNewGame(1);
		var game = GameState.Current;
		PlayAFewDays(game);

		AssertThat(SaveSlots.Read(1).Day).IsEqual(3);
		AssertThat(GameState.Continue(1)).IsTrue();
		AssertThat(Snapshot(GameState.Current)).IsEqual(Snapshot(game));
		AssertThat(GameState.Current.Slot).IsEqual(1);
	}

	[TestCase]
	public void ContinuingGoesBackToTheMorning()
	{
		GameState.StartNewGame(1);
		GameState.Current.BuySeed(RedTulip);
		GameState.Current.Plant(GameState.Current.Plots[0], Daisy);

		GameState.Continue(1);

		AssertThat(GameState.Current.Money).IsEqual(100);
		AssertThat(GameState.Current.SeedCount(RedTulip)).IsEqual(2);
		AssertThat(GameState.Current.Plots[0].Stage).IsEqual(PlotStage.Empty);
	}

	[TestCase]
	public void AGameNotInASlotIsNeverSaved()
	{
		GameState.StartNewGame();
		GameState.Current.EndDay();

		for (int slot = 1; slot <= SaveSlots.Count; slot++)
			AssertThat(SaveSlots.Read(slot)).IsNull();
	}

	[TestCase]
	public void AnUnreadableSaveCountsAsEmpty()
	{
		GameState.StartNewGame(1);
		File.WriteAllText(SaveSlots.PathOf(1), "{ \"Version\": 1, \"Day\": \"soon\"");

		AssertThat(SaveSlots.Read(1)).IsNull();
		AssertThat(GameState.Continue(1)).IsFalse();
	}

	[TestCase]
	public void ASaveFromAnotherVersionCountsAsEmpty()
	{
		var game = GameState.NewGame();
		SaveSlots.Write(1, game.ToSave() with { Version = SaveSlots.Version + 1 });

		AssertThat(SaveSlots.Read(1)).IsNull();
	}

	[TestCase]
	public void DeletingASlotEmptiesIt()
	{
		GameState.StartNewGame(3);

		SaveSlots.Delete(3);

		AssertThat(SaveSlots.Read(3)).IsNull();
		AssertThat(GameState.Continue(3)).IsFalse();
	}
}
