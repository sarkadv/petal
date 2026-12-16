using System;
using System.Collections.Generic;
using System.Linq;

namespace Petal;

/// <summary>
/// The game being played: day, money, greenhouse plots, seed and fertilizer stock, and today's inventory of
/// harvested stems (GAMEPLAY.md §4, §9), and how far each story character has got (§5.7). A game played from a save slot is saved there each morning (§2). Actions
/// return false when they aren't possible; screens listen to <see cref="Changed"/> to redraw.
/// </summary>
public class GameState
{
	private static GameState _current;

	/// <summary>Starts a new game if none is running, so any scene can be launched directly.</summary>
	public static GameState Current => _current ??= NewGame();

	/// <summary>Replaces the current game with a new one that isn't saved anywhere, with these stories or all of them.</summary>
	public static void StartNewGame(IEnumerable<StoryData> stories = null) => _current = NewGame(stories);

	/// <summary>Replaces the current game with a new one in a save slot, saved straight away.</summary>
	public static void StartNewGame(int slot)
	{
		_current = NewGame();
		_current.Slot = slot;
		_current.Autosave();
	}

	/// <summary>Replaces the current game with the morning saved in a slot; false if the slot is empty or unreadable.</summary>
	public static bool Continue(int slot)
	{
		if (SaveSlots.Read(slot) is not { } save) return false;
		_current = FromSave(save);
		_current.Slot = slot;
		return true;
	}

	public event Action Changed;

	/// <summary>The save slot this game is saved in; null for a game that isn't saved, as in tests.</summary>
	public int? Slot { get; private set; }
	public int Day { get; private set; } = 1;
	/// <summary>How the last day in the shop went; null before the first one.</summary>
	public DayResult? LastDay { get; private set; }
	public int Money { get; private set; }
	public IReadOnlyList<Plot> Plots => _plots;
	public Regulars Regulars { get; private set; }
	public int InventoryCount => _inventory.Values.Sum();

	private readonly List<Plot> _plots = new();
	private readonly Dictionary<Seed, int> _seeds = new();
	private readonly Dictionary<FertilizerKind, int> _fertilizers = new();
	private readonly Dictionary<Stem, int> _inventory = new();
	private readonly HashSet<FlowerKind> _unlockedFlowers = new();

	/// <summary>A new game with these stories, or all of them; tests pass none to meet only random townsfolk.</summary>
	public static GameState NewGame(IEnumerable<StoryData> stories = null)
	{
		var data = GameData.Instance;
		var game = new GameState { Money = data.StartingMoney, Regulars = new Regulars(stories ?? data.Stories) };
		for (int i = 0; i < data.StartingPlots; i++)
			game._plots.Add(new Plot());
		foreach (var (key, count) in data.StarterSeeds)
			game._seeds[Seed.Parse(key)] = count;
		foreach (var flower in data.Flowers.Where(f => f.UnlockedAtStart))
			game._unlockedFlowers.Add(flower.Kind);
		return game;
	}

	public GameSave ToSave() => new(
		SaveSlots.Version,
		DateTime.Now,
		Day,
		Money,
		LastDay,
		_plots.Select(p => p.ToSave()).ToList(),
		_seeds.Select(s => new SeedStock(s.Key.Kind, s.Key.Colour, s.Value)).ToList(),
		new Dictionary<FertilizerKind, int>(_fertilizers),
		_unlockedFlowers.ToList(),
		Regulars.ToSave());

	public static GameState FromSave(GameSave save)
	{
		var game = new GameState
		{
			Day = save.Day,
			Money = save.Money,
			LastDay = save.LastDay,
			Regulars = Regulars.FromSave(GameData.Instance.Stories, save.Stories),
		};
		game._plots.AddRange(save.Plots.Select(Plot.FromSave));
		foreach (var stock in save.Seeds)
			game._seeds[new Seed(stock.Flower, stock.Colour)] = stock.Count;
		foreach (var (fertilizer, count) in save.Fertilizers)
			game._fertilizers[fertilizer] = count;
		game._unlockedFlowers.UnionWith(save.UnlockedFlowers);
		return game;
	}

	/// <summary>Unlocked flowers in catalogue order.</summary>
	public IEnumerable<FlowerData> UnlockedFlowers =>
		GameData.Instance.Flowers.Where(f => _unlockedFlowers.Contains(f.Kind));

	/// <summary>Seeds in stock, in catalogue order.</summary>
	public IEnumerable<(Seed Seed, int Count)> Seeds =>
		_seeds.OrderBy(s => GameData.Instance.Flowers.IndexOf(s.Key.Flower))
			.ThenBy(s => s.Key.Colour)
			.Select(s => (s.Key, s.Value));

	/// <summary>Fertilizers in stock, in catalogue order.</summary>
	public IEnumerable<(FertilizerData Fertilizer, int Count)> Fertilizers =>
		GameData.Instance.Fertilizers
			.Select(f => (f, FertilizerCount(f.Kind)))
			.Where(f => f.Item2 > 0);

	/// <summary>Today's inventory (§4.5) in catalogue order, then colour order, then from the lowest quality.</summary>
	public IEnumerable<(Stem Stem, int Count)> Inventory =>
		_inventory.OrderBy(s => GameData.Instance.Flowers.IndexOf(s.Key.Flower))
			.ThenBy(s => s.Key.Colour)
			.ThenBy(s => s.Key.Quality)
			.Select(s => (s.Key, s.Value));

	public int SeedCount(Seed seed) => _seeds.GetValueOrDefault(seed);
	public int FertilizerCount(FertilizerKind fertilizer) => _fertilizers.GetValueOrDefault(fertilizer);
	public int StemCount(Stem stem) => _inventory.GetValueOrDefault(stem);

	public bool CanBuy(Seed seed) => Money >= seed.Flower.SeedPrice;
	public bool CanBuy(FertilizerKind fertilizer) => Money >= GameData.Instance.Fertilizer(fertilizer).Price;

	public bool BuySeed(Seed seed) => CanBuy(seed) && Buy(_seeds, seed, seed.Flower.SeedPrice);

	public bool BuyFertilizer(FertilizerKind fertilizer) =>
		CanBuy(fertilizer) && Buy(_fertilizers, fertilizer, GameData.Instance.Fertilizer(fertilizer).Price);

	public bool Plant(Plot plot, Seed seed)
	{
		if (!plot.CanPlant || SeedCount(seed) == 0) return false;
		Add(_seeds, seed, -1);
		plot.Plant(seed);
		return NotifyChanged();
	}

	public bool Water(Plot plot)
	{
		if (!plot.CanWater) return false;
		plot.Water();
		return NotifyChanged();
	}

	public bool Fertilize(Plot plot, FertilizerKind fertilizer)
	{
		if (!plot.CanFertilize || FertilizerCount(fertilizer) == 0) return false;
		Add(_fertilizers, fertilizer, -1);
		plot.Fertilize(fertilizer);
		return NotifyChanged();
	}

	/// <summary>Returns how many stems went into the inventory, 0 if the plot can't be harvested.</summary>
	public int Harvest(Plot plot)
	{
		if (!plot.CanHarvest) return 0;
		var (stem, count) = plot.Harvest();
		Add(_inventory, stem, count);
		NotifyChanged();
		return count;
	}

	public bool Clear(Plot plot)
	{
		if (!plot.CanClear) return false;
		plot.Clear();
		return NotifyChanged();
	}

	/// <summary>Gives a bouquet to a customer (§5.5): its stems leave the inventory. The wrap and decorations are already paid for.</summary>
	public bool HandOver(Bouquet bouquet)
	{
		if (!bouquet.CanHandOver) return false;
		foreach (var stem in bouquet.Stems)
			Add(_inventory, stem, -1);
		return NotifyChanged();
	}

	/// <summary>Pays for a wrap or decoration as it goes on a bouquet (§5.5); false if there isn't enough money.</summary>
	public bool Pay(int coins)
	{
		if (Money < coins) return false;
		Money -= coins;
		return NotifyChanged();
	}

	/// <summary>Gives back what was paid for a wrap or decoration taken off a bouquet.</summary>
	public void Refund(int coins)
	{
		Money += coins;
		NotifyChanged();
	}

	/// <summary>Money paid by a customer in the shop (§5.6).</summary>
	public void Earn(int coins)
	{
		Money += coins;
		NotifyChanged();
	}

	/// <summary>The shop has closed (§6): remembers how the day went, then ends it.</summary>
	public void EndDay(DayResult result)
	{
		LastDay = result;
		EndDay();
	}

	/// <summary>
	/// Today's inventory wilts (§4.5), the plots go through the night (§4.1) and the next morning starts and is saved
	/// (§2). There's no upgrade shop yet (§7), so the save comes straight after the shop closes.
	/// </summary>
	public void EndDay()
	{
		_inventory.Clear();
		foreach (var plot in _plots)
			plot.AdvanceNight();
		Day++;
		Autosave();
		NotifyChanged();
	}

	private void Autosave()
	{
		if (Slot is { } slot)
			SaveSlots.Write(slot, ToSave());
	}

	private bool Buy<T>(Dictionary<T, int> stock, T item, int price)
	{
		Money -= price;
		Add(stock, item, 1);
		return NotifyChanged();
	}

	private bool NotifyChanged()
	{
		Changed?.Invoke();
		return true;
	}

	private static void Add<T>(Dictionary<T, int> stock, T item, int amount)
	{
		int count = stock.GetValueOrDefault(item) + amount;
		if (count > 0)
			stock[item] = count;
		else
			stock.Remove(item);
	}
}
