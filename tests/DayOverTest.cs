using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>The day-over screen (GAMEPLAY.md §6, docs/SHOP.md §4) after a day in the shop, driven with taps.</summary>
[TestSuite]
[RequireGodotRuntime]
public class DayOverTest
{
	private ISceneRunner _runner;
	private Node _screen;

	[BeforeTest]
	public async Task Setup()
	{
		TranslationServer.SetLocale("en");
		GameState.StartNewGame();
		var day = new ShopDay(GameState.Current);
		day.Close();
		_runner = ISceneRunner.Load(Scenes.DayOver, true);
		_screen = _runner.Scene();
		await _runner.AwaitIdleFrame();
	}

	[AfterTest]
	public void TearDown() => _runner.Dispose();

	private string Text(string uniqueName) => _screen.GetNode<Label>(uniqueName).Text;

	[TestCase]
	public void ItShowsHowTheDayThatJustEndedWent()
	{
		AssertThat(Text("%SummaryTitle")).IsEqual("Day 1 is over");
		AssertThat(Text("%ServedLabel")).IsEqual("Customers served: 0");
		AssertThat(Text("%EarnedLabel")).IsEqual("0");
		AssertThat(GameState.Current.Day).IsEqual(2);
	}
}
