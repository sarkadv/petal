using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Petal;

/// <summary>
/// A game as written to a save slot at the start of a day (GAMEPLAY.md §2). Today's inventory isn't kept: it wilts
/// overnight, so a morning never has one.
/// </summary>
public record GameSave(
	int Version,
	DateTime SavedAt,
	int Day,
	int Money,
	DayResult? LastDay,
	List<PlotSave> Plots,
	List<SeedStock> Seeds,
	Dictionary<FertilizerKind, int> Fertilizers,
	List<FlowerKind> UnlockedFlowers,
	List<StorySave> Stories);

/// <summary>One greenhouse plot; <see cref="Flower"/> is null when nothing is planted.</summary>
public record PlotSave(
	PlotStage Stage,
	FlowerKind? Flower,
	FlowerColour Colour,
	bool Watered,
	FertilizerKind? Fertilizer,
	int DaysLeft,
	int DaysReady,
	int Blooms);

/// <summary>A <see cref="StoryProgress"/> as it's saved, with beats and endings by id.</summary>
public record StorySave(string Story, string Beat, string Ending, int LastVisit, List<string> Passed);

/// <summary>How many seeds of one flower and colour are in stock (GAMEPLAY.md §4.3).</summary>
public record SeedStock(FlowerKind Flower, FlowerColour Colour, int Count);

/// <summary>Enums are written by name, so reordering them doesn't change what old saves mean.</summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(GameSave))]
internal partial class GameSaveJson : JsonSerializerContext;
