using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>The save-slot screen Play opens in the main menu (GAMEPLAY.md §2), driven with taps.</summary>
[TestSuite]
[RequireGodotRuntime]
public class SaveSlotsTest
{
	private ISceneRunner _runner;
	private Node _menu;
	private Control _saveSlots;

	[BeforeTest]
	public async Task Setup()
	{
		TranslationServer.SetLocale("en");
		TestSaves.Use();
		var game = GameState.NewGame();
		game.BuySeed(new Seed(FlowerKind.Daisy, FlowerColour.White));
		game.EndDay();
		SaveSlots.Write(2, game.ToSave() with { SavedAt = new DateTime(2026, 3, 7, 18, 5, 0) });

		_runner = ISceneRunner.Load(Scenes.MainMenu, true);
		_menu = _runner.Scene();
		_saveSlots = _menu.GetNode<Control>("%SaveSlots");
		var play = _menu.GetNode<Button>("%PlayButton");
		await _runner.AwaitLaidOut(play);
		await _runner.Tap(play);
		await _runner.AwaitLaidOut(_saveSlots.GetNode<Control>("%Slots"));
	}

	[AfterTest]
	public void TearDown()
	{
		SceneChanger.FinishSlide();
		// Starting a game changes scene, which puts the greenhouse in the tree outside the runner.
		Touch.FreeScreens<Greenhouse>();
		_runner.Dispose();
		TestSaves.Restore();
	}

	private Node Card(int slot) => _saveSlots.GetNode("%Slots").GetChild(slot - 1);
	private T InCard<T>(int slot, string uniqueName) where T : Node => Card(slot).GetNode<T>(uniqueName);
	private Control DeletePrompt => _saveSlots.GetNode<Control>("%DeletePrompt");
	/// <summary>Taps Delete on a slot and waits for the question to be laid out.</summary>
	private async Task TapDelete(int slot)
	{
		await _runner.Tap(InCard<Button>(slot, "%DeleteButton"));
		await _runner.AwaitIdleFrame();
	}

	[TestCase]
	public void PlayShowsThreeSlots()
	{
		AssertThat(_saveSlots.Visible).IsTrue();
		AssertThat(_menu.GetNode<Control>("%Home").Visible).IsFalse();
		AssertThat(_saveSlots.GetNode("%Slots").GetChildCount()).IsEqual(3);
	}

	[TestCase]
	public void AnEmptySlotOffersANewGame()
	{
		AssertThat(InCard<Control>(1, "%NewGameButton").Visible).IsTrue();
		AssertThat(InCard<Control>(1, "%Card").Visible).IsFalse();
	}

	[TestCase]
	public void ASavedSlotShowsItsDayMoneyAndWhenItWasPlayed()
	{
		AssertThat(InCard<Control>(2, "%NewGameButton").Visible).IsFalse();
		AssertThat(InCard<Control>(2, "%Card").Visible).IsTrue();
		AssertThat(InCard<Label>(2, "%DayLabel").Text).IsEqual("2");
		AssertThat(InCard<Label>(2, "%MoneyLabel").Text).IsEqual("98");
		AssertThat(InCard<Label>(2, "%PlayedLabel").Text).IsEqual("Last played 7\u00a0March,\u00a018:05");
	}

	[TestCase]
	public async Task NewGameStartsOnDayOneAndSavesInThatSlot()
	{
		await _runner.Tap(InCard<Button>(3, "%NewGameButton"));
		await _runner.AwaitScreen<Greenhouse>();

		AssertThat(GameState.Current.Slot).IsEqual(3);
		AssertThat(GameState.Current.Day).IsEqual(1);
		AssertThat(SaveSlots.Read(3)?.Day).IsEqual(1);
	}

	[TestCase]
	public async Task ContinueGoesToTheSavedMorning()
	{
		await _runner.Tap(InCard<Button>(2, "%ContinueButton"));
		await _runner.AwaitScreen<Greenhouse>();

		AssertThat(GameState.Current.Slot).IsEqual(2);
		AssertThat(GameState.Current.Day).IsEqual(2);
		AssertThat(GameState.Current.Money).IsEqual(98);
	}

	[TestCase]
	public async Task OnlyThePlayButtonContinuesTheGame()
	{
		await _runner.Tap(InCard<Control>(2, "%DayLabel"));
		await _runner.Tap(InCard<Control>(2, "%PlayedLabel"));
		await _runner.AwaitMillis(200);

		AssertThat(Touch.ScreenShown<Greenhouse>()).IsFalse();
		AssertThat(_saveSlots.Visible).IsTrue();
	}

	[TestCase]
	public async Task DeleteAsksFirstAndKeepingChangesNothing()
	{
		await TapDelete(2);
		AssertThat(DeletePrompt.Visible).IsTrue();

		await _runner.Tap(_saveSlots.GetNode<Button>("%DeletePrompt/%CancelButton"));

		AssertThat(DeletePrompt.Visible).IsFalse();
		AssertThat(SaveSlots.Read(2)).IsNotNull();
		AssertThat(InCard<Control>(2, "%Card").Visible).IsTrue();
	}

	[TestCase]
	public async Task ConfirmingDeleteEmptiesTheSlot()
	{
		await TapDelete(2);
		await _runner.Tap(_saveSlots.GetNode<Button>("%DeletePrompt/%ConfirmButton"));

		AssertThat(SaveSlots.Read(2)).IsNull();
		AssertThat(InCard<Control>(2, "%NewGameButton").Visible).IsTrue();
	}

	[TestCase]
	public async Task AndroidBackClosesTheDeleteQuestionThenLeavesTheSlots()
	{
		await TapDelete(2);

		_menu.Notification((int)Node.NotificationWMGoBackRequest);
		AssertThat(DeletePrompt.Visible).IsFalse();
		AssertThat(_saveSlots.Visible).IsTrue();

		_menu.Notification((int)Node.NotificationWMGoBackRequest);
		AssertThat(_saveSlots.Visible).IsFalse();
		AssertThat(_menu.GetNode<Control>("%Home").Visible).IsTrue();
	}

	[TestCase]
	public async Task BackButtonReturnsHome()
	{
		await _runner.Tap(_saveSlots.GetNode<Button>("%BackButton"));

		AssertThat(_saveSlots.Visible).IsFalse();
		AssertThat(_menu.GetNode<Control>("%Home").Visible).IsTrue();
	}

	[TestCase]
	public void SlotTextBuiltInCodeHasCzech()
	{
		string[] keys =
		{
			"Last played {0} {1}, {2}", "January", "February", "March", "April", "May", "June", "July",
			"August", "September", "October", "November", "December",
		};
		foreach (var key in keys)
			AssertThat(Translations.HasCzech(key)).OverrideFailureMessage($"No Czech for \"{key}\"").IsTrue();
	}
}
