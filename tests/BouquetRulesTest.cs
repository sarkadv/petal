using GdUnit4;
using static GdUnit4.Assertions;

namespace Petal.Tests;

/// <summary>
/// Making a bouquet (GAMEPLAY.md §5.5, docs/CRAFTING.md §4) on a fresh game with a harvest of daisies, without any
/// screen.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BouquetRulesTest
{
	private GameState _game;
	private Stem _daisy;
	private Bouquet _bouquet;

	private static WrapData Wrap(WrapKind kind) => GameData.Instance.Wrap(kind);
	private static DecorationData Decoration(DecorationKind kind) => GameData.Instance.Decoration(kind);

	[BeforeTest]
	public void Setup()
	{
		_game = GameState.NewGame();
		_daisy = _game.HarvestDaisies();
		_bouquet = new Bouquet(_game);
	}

	private void AddDaisies(int count)
	{
		for (int i = 0; i < count; i++)
			AssertThat(_bouquet.Add(_daisy)).IsTrue();
	}

	/// <summary>Spends money on fertilizer until only <paramref name="coins"/> are left.</summary>
	private void SpendDownTo(int coins)
	{
		while (_game.Money - GameData.Instance.Fertilizer(FertilizerKind.Growth).Price >= coins)
			_game.BuyFertilizer(FertilizerKind.Growth);
		AssertThat(_game.Money).IsEqual(coins);
	}

	[TestCase]
	public void ABouquetStartsEmptyInFreeBrownPaper()
	{
		AssertThat(_bouquet.Wrap).IsEqual(Wrap(WrapKind.BrownPaper));
		AssertThat(_bouquet.Stems).IsEmpty();
		AssertThat(_bouquet.Cost).IsEqual(0);
		AssertThat(_bouquet.CanHandOver).IsFalse();
	}

	[TestCase]
	public void EveryStemInTheBucketCanGoInWhateverTheWrap()
	{
		int harvested = _game.StemCount(_daisy);

		AddDaisies(harvested);

		AssertThat(_bouquet.Stems).HasSize(harvested);
		AssertThat(_bouquet.Add(_daisy)).IsFalse();
		AssertThat(_bouquet.Use(Wrap(WrapKind.Newspaper))).IsTrue();
		AssertThat(_bouquet.Use(Wrap(WrapKind.BrownPaper))).IsTrue();
	}

	[TestCase]
	public void OnlyStemsStillInTheBucketGoIn()
	{
		int harvested = _game.StemCount(_daisy);

		AddDaisies(2);

		AssertThat(_bouquet.Left(_daisy)).IsEqual(harvested - 2);
		AssertThat(_game.StemCount(_daisy)).IsEqual(harvested);
		AssertThat(_bouquet.Add(new Stem(FlowerKind.Tulip, FlowerColour.Red, 2))).IsFalse();
	}

	[TestCase]
	public void TakingAStemOutPutsItBackInTheBucket()
	{
		AddDaisies(2);

		AssertThat(_bouquet.Remove(_daisy)).IsTrue();

		AssertThat(_bouquet.Stems).HasSize(1);
		AssertThat(_bouquet.Left(_daisy)).IsEqual(_game.StemCount(_daisy) - 1);
	}

	[TestCase]
	public void WrapsAndExtrasThePlayerCantAffordCantBeChosen()
	{
		SpendDownTo(5);

		AssertThat(_bouquet.Use(Wrap(WrapKind.Cellophane))).IsTrue();
		AssertThat(_bouquet.CanAdd(Decoration(DecorationKind.Lace))).IsFalse();
		AssertThat(_bouquet.Add(Decoration(DecorationKind.Ribbon))).IsTrue();

		AssertThat(_bouquet.Cost).IsEqual(5);
		AssertThat(_game.Money).IsEqual(0);
		AssertThat(_bouquet.CanAdd(Decoration(DecorationKind.Card))).IsFalse();
		AssertThat(_bouquet.CanUse(Wrap(WrapKind.FloralPaper))).IsFalse();
		AssertThat(_bouquet.CanUse(Wrap(WrapKind.BrownPaper))).IsTrue();
	}

	[TestCase]
	public void ADecorationCanGoOnMoreThanOnceAndEachOneIsPaidForStraightAway()
	{
		var butterfly = Decoration(DecorationKind.Butterfly);

		AssertThat(_bouquet.Add(butterfly)).IsTrue();
		AssertThat(_bouquet.Add(butterfly)).IsTrue();

		AssertThat(_bouquet.Count(butterfly)).IsEqual(2);
		AssertThat(_bouquet.Cost).IsEqual(butterfly.Price * 2);
		AssertThat(_game.Money).IsEqual(100 - butterfly.Price * 2);

		_bouquet.Remove(butterfly);

		AssertThat(_bouquet.Cost).IsEqual(butterfly.Price);
		AssertThat(_game.Money).IsEqual(100 - butterfly.Price);
	}

	[TestCase]
	public void ChangingTheWrapRefundsTheOldOneAndPaysForTheNewOne()
	{
		_bouquet.Use(Wrap(WrapKind.FloralPaper));
		AssertThat(_game.Money).IsEqual(100 - 5);

		_bouquet.Use(Wrap(WrapKind.Cellophane));
		AssertThat(_game.Money).IsEqual(100 - 3);

		_bouquet.Use(Wrap(WrapKind.BrownPaper));
		AssertThat(_game.Money).IsEqual(100);
	}

	[TestCase]
	public void GivingUpABouquetRefundsEverythingAndKeepsTheStems()
	{
		int harvested = _game.StemCount(_daisy);
		_bouquet.Use(Wrap(WrapKind.FloralPaper));
		_bouquet.Add(Decoration(DecorationKind.Pearls));
		AddDaisies(2);

		_bouquet.Cancel();

		AssertThat(_game.Money).IsEqual(100);
		AssertThat(_game.StemCount(_daisy)).IsEqual(harvested);
		AssertThat(_bouquet.Stems).IsEmpty();
	}

	[TestCase]
	public void TakingADecorationOffIsAlwaysAllowed()
	{
		_bouquet.Add(Decoration(DecorationKind.Glitter));

		AssertThat(_bouquet.Remove(Decoration(DecorationKind.Glitter))).IsTrue();

		AssertThat(_bouquet.Count(Decoration(DecorationKind.Glitter))).IsEqual(0);
		AssertThat(_bouquet.Cost).IsEqual(0);
	}

	[TestCase]
	public void HandingOverUsesUpTheStemsAndKeepsTheWrapAndExtrasPaidFor()
	{
		int harvested = _game.StemCount(_daisy);
		_bouquet.Use(Wrap(WrapKind.FloralPaper));
		_bouquet.Add(Decoration(DecorationKind.Card));
		AddDaisies(3);
		AssertThat(_game.StemCount(_daisy)).IsEqual(harvested);

		AssertThat(_game.HandOver(_bouquet)).IsTrue();

		AssertThat(_game.StemCount(_daisy)).IsEqual(harvested - 3);
		AssertThat(_game.Money).IsEqual(100 - 5 - 1);
	}

	[TestCase]
	public void AnEmptyBouquetCantBeHandedOver()
	{
		_bouquet.Add(Decoration(DecorationKind.Ribbon));

		AssertThat(_game.HandOver(_bouquet)).IsFalse();

		AssertThat(_game.Money).IsEqual(100 - Decoration(DecorationKind.Ribbon).Price);
	}
}
