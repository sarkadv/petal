using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>
/// The workbench for making a bouquet over the shop (GAMEPLAY.md §5.5, docs/CRAFTING.md), driven with taps and drags,
/// with a harvest of daisies in the bucket.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CraftingTest
{
	private ISceneRunner _runner;
	private Node _screen;
	private GameState _game;
	private Stem _daisy;
	private int _harvested;

	[BeforeTest]
	public async Task Setup()
	{
		TranslationServer.SetLocale("en");
		GameState.StartNewGame();
		_game = GameState.Current;
		_daisy = _game.HarvestDaisies();
		_harvested = _game.StemCount(_daisy);
		_runner = ISceneRunner.Load(Scenes.Shop, true);
		_runner.SetTimeFactor(5);
		_screen = _runner.Scene();
		await _runner.AwaitIdleFrame();
		await _runner.AwaitVisible(Get<Control>("%DeskButtons"));
		await OpenWorkbench();
	}

	[AfterTest]
	public void TearDown() => _runner.Dispose();

	private T Get<T>(string uniqueName) where T : Node => _screen.GetNode<T>(uniqueName);
	private Control Crafting => Get<Control>("%Crafting");
	private T[] Rail<T>() where T : Node => Get<Node>("%Crafting/%Rail").GetChildren().OfType<T>().ToArray();
	private PlacedPiece[] Flowers => Pieces("Flowers");
	private PlacedPiece[] Decorations => Pieces("Decorations");
	private PlacedPiece[] Pieces(string layer) =>
		Get<Node>($"%Crafting/%{layer}").GetChildren().OfType<PlacedPiece>().ToArray();
	private string Wallet => Get<Label>("%TopBar/%MoneyLabel").Text;
	private Button HandOver => Get<Button>("%Crafting/%HandOverButton");
	private Control PutAwayPrompt => Get<Control>("%PutAwayPrompt");

	private async Task OpenWorkbench()
	{
		await _runner.Tap(Get<Button>("%AcceptButton"));
		await _runner.AwaitIdleFrame();
	}

	[TestCase]
	public void AcceptingOpensTheWorkbenchOnTheWrapStepWithTheRequestAndBudget()
	{
		AssertThat(Crafting.Visible).IsTrue();
		var request = Get<RichTextLabel>("%Crafting/%RequestLabel").Text;
		int budget = _runner.BudgetShown();
		AssertThat(GameData.Instance.CustomerLines.Any(line => request.StartsWith($"“{line}”  [img"))).IsTrue();
		AssertThat(request.Split("[img").Length - 1).IsEqual(budget);
		AssertThat(Get<Button>("%Crafting/%WrapStep").ButtonPressed).IsTrue();
		var wraps = Rail<ChoiceCard>();
		AssertThat(wraps).HasSize(GameData.Instance.Wraps.Count);
		AssertThat(wraps[0].ButtonPressed).IsTrue();
		AssertThat(HandOver.Disabled).IsTrue();
	}

	[TestCase]
	public async Task ADraggedStemStaysWhereItWasDropped()
	{
		await _runner.DragFirstStemIn();

		AssertThat(Flowers).HasSize(1);
		AssertThat(Flowers[0].Centre.DistanceTo(Workbench.DropPoint)).IsLess(1f);
		AssertThat(Rail<BucketStem>()[0].GetNode<Label>("%Badge/%Count").Text).IsEqual($"×{_harvested - 1}");
		AssertThat(Rail<BucketStem>()[0].GetNode<Label>("%Caption").Text).IsEqual("Daisy");
		AssertThat(HandOver.Disabled).IsFalse();
		AssertThat(_game.StemCount(_daisy)).IsEqual(_harvested);
	}

	[TestCase]
	public async Task DraggingAFlowerOffTheBouquetPutsItBackInTheBucket()
	{
		await _runner.DragFirstStemIn();
		var flower = Flowers[0];
		var bucket = Get<Control>("%Crafting/%RailScroll");

		await _runner.Drag(flower, bucket.GetGlobalRect().GetCenter() - flower.GetGlobalRect().GetCenter());

		AssertThat(Flowers).IsEmpty();
		AssertThat(HandOver.Disabled).IsTrue();
	}

	[TestCase]
	public async Task HandingOverUsesUpTheStemsAndPaysForTheExtras()
	{
		int budget = _runner.BudgetShown();
		await _runner.DragIn("ExtrasStep", 0);
		await _runner.DragFirstStemIn();

		await _runner.Tap(HandOver);

		AssertThat(Crafting.Visible).IsFalse();
		AssertThat(_game.StemCount(_daisy)).IsEqual(_harvested - 1);
		AssertThat(_game.Money).IsEqual(100 - GameData.Instance.Decoration(DecorationKind.Ribbon).Price + budget * 10);
		AssertThat(Get<Label>("%LineLabel").Text).IsEqual("Thank you!");
	}

	[TestCase]
	public async Task DecorationsStayWhereTheyAreDroppedAndArePaidForAsTheyGoOn()
	{
		var ribbon = GameData.Instance.Decoration(DecorationKind.Ribbon);

		await _runner.DragIn("ExtrasStep", 0);
		await _runner.DragIn("ExtrasStep", 0);

		AssertThat(Decorations).HasSize(2);
		AssertThat(Decorations[1].Decoration).IsEqual(ribbon);
		AssertThat(Decorations[1].Centre.DistanceTo(Workbench.DropPoint)).IsLess(1f);
		AssertThat(_game.Money).IsEqual(100 - ribbon.Price * 2);
		AssertThat(Wallet).IsEqual($"{100 - ribbon.Price * 2}");

		var bucket = Get<Control>("%Crafting/%RailScroll");
		await _runner.Drag(Decorations[1], bucket.GetGlobalRect().GetCenter() - Decorations[1].GetGlobalRect().GetCenter());

		AssertThat(Decorations).HasSize(1);
		AssertThat(_game.Money).IsEqual(100 - ribbon.Price);
		// The refunded coins are only counted once they've flown back to the wallet.
		AssertThat(Wallet).IsEqual($"{100 - ribbon.Price * 2}");
		await _runner.AwaitMillis(1500);
		AssertThat(Wallet).IsEqual($"{100 - ribbon.Price}");
	}

	[TestCase]
	public async Task PuttingTheBouquetAwayPutsEverythingBackRefundsTheExtrasAndTheCustomerIsStillWaiting()
	{
		await _runner.DragIn("ExtrasStep", 0);
		await _runner.DragFirstStemIn();
		AssertThat(_game.Money).IsLess(100);

		_screen.Notification((int)Node.NotificationWMGoBackRequest);
		await _runner.AwaitIdleFrame();
		await _runner.Tap(Get<Button>("%PutAwayButton"));

		AssertThat(PutAwayPrompt.Visible).IsFalse();
		AssertThat(Crafting.Visible).IsFalse();
		AssertThat(Get<Control>("%DeskButtons").Visible).IsTrue();
		AssertThat(Get<Label>("%ClockLabel").Text).IsEqual("9:30");
		AssertThat(_game.StemCount(_daisy)).IsEqual(_harvested);
		AssertThat(_game.Money).IsEqual(100);

		await OpenWorkbench();
		AssertThat(Flowers).IsEmpty();
	}

	[TestCase]
	public void BackClosesAnUntouchedBouquetWithoutAsking()
	{
		_screen.Notification((int)Node.NotificationWMGoBackRequest);

		AssertThat(PutAwayPrompt.Visible).IsFalse();
		AssertThat(Crafting.Visible).IsFalse();
	}

	[TestCase]
	public async Task BackAsksBeforePuttingAStartedBouquetAwayAndKeepingOnChangesNothing()
	{
		await _runner.DragFirstStemIn();

		_screen.Notification((int)Node.NotificationWMGoBackRequest);
		AssertThat(PutAwayPrompt.Visible).IsTrue();

		await _runner.AwaitIdleFrame();
		await _runner.Tap(Get<Button>("%KeepMakingButton"));
		AssertThat(PutAwayPrompt.Visible).IsFalse();
		AssertThat(Crafting.Visible).IsTrue();
		AssertThat(Flowers).HasSize(1);

		_screen.Notification((int)Node.NotificationWMGoBackRequest);
		_screen.Notification((int)Node.NotificationWMGoBackRequest);
		AssertThat(PutAwayPrompt.Visible).IsFalse();
		AssertThat(Crafting.Visible).IsTrue();
		AssertThat(Flowers).HasSize(1);
	}

	[TestCase]
	public async Task ChoosingAnotherWrapCountsAsStartingTheBouquet()
	{
		await _runner.Tap(Rail<ChoiceCard>()[1]);

		_screen.Notification((int)Node.NotificationWMGoBackRequest);

		AssertThat(PutAwayPrompt.Visible).IsTrue();
	}

	[TestCase]
	public async Task WrapsAndExtrasThePlayerCantAffordAreGreyedOut()
	{
		_screen.Notification((int)Node.NotificationWMGoBackRequest);
		while (_game.BuyFertilizer(FertilizerKind.Growth)) { }
		await OpenWorkbench();

		var wraps = Rail<ChoiceCard>();
		AssertThat(wraps[0].Disabled).IsFalse();
		AssertThat(wraps.Skip(1).All(w => w.Disabled)).IsTrue();

		await _runner.ShowStep("ExtrasStep");
		AssertThat(Rail<ChoiceCard>().All(d => d.Disabled)).IsTrue();
	}

	[TestCase]
	public async Task LongFlowerNamesAreMadeSmallerToFitRatherThanCutShort()
	{
		TranslationServer.SetLocale("cs");
		await _runner.ShowStep("FlowersStep");

		var caption = Rail<BucketStem>()[0].GetNode<Label>("%Caption");
		var width = caption.GetThemeFont("font").GetStringSize(caption.Text, HorizontalAlignment.Left, -1,
			caption.GetThemeFontSize("font_size")).X;

		AssertThat(caption.Text).IsEqual("Sedmikráska");
		AssertThat(caption.HasThemeFontSizeOverride("font_size")).IsTrue();
		AssertThat(width).IsLessEqual(caption.Size.X);
		TranslationServer.SetLocale("en");
	}
}
