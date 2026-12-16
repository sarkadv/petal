using System;
using System.IO;
using System.Text.Json;
using Godot;

namespace Petal;

/// <summary>
/// The three save slots (GAMEPLAY.md §2), one JSON file each. A slot whose file is missing or can't be read counts as
/// empty, and starting a new game there writes over it.
/// </summary>
public static class SaveSlots
{
	public const int Count = 3;
	public const int Version = 2;
	internal const string DefaultFolder = "user://saves";

	/// <summary>Where the slot files live; tests point it somewhere else so they never touch real saves.</summary>
	internal static string Folder { get; set; } = DefaultFolder;

	/// <summary>The game saved in a slot (1 to <see cref="Count"/>); null when it's empty or can't be read.</summary>
	public static GameSave Read(int slot)
	{
		string path = PathOf(slot);
		if (!File.Exists(path)) return null;
		try
		{
			var save = JsonSerializer.Deserialize(File.ReadAllText(path), GameSaveJson.Default.GameSave);
			if (save is { Version: Version, Plots: not null, Seeds: not null, Fertilizers: not null, UnlockedFlowers: not null, Stories: not null })
				return save;
			GD.PushWarning($"Save slot {slot} is incomplete or not version {Version}; shown as empty.");
		}
		catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
		{
			GD.PushWarning($"Couldn't read save slot {slot} ({e.Message}); shown as empty.");
		}
		return null;
	}

	/// <summary>Writes to a temporary file first, so a crash halfway through can't leave a broken save.</summary>
	public static void Write(int slot, GameSave save)
	{
		string path = PathOf(slot);
		string temp = path + ".tmp";
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(temp, JsonSerializer.Serialize(save, GameSaveJson.Default.GameSave));
			File.Move(temp, path, overwrite: true);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			GD.PushError($"Couldn't save to slot {slot} ({e.Message}).");
		}
	}

	public static void Delete(int slot)
	{
		try
		{
			File.Delete(PathOf(slot));
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			GD.PushError($"Couldn't delete save slot {slot} ({e.Message}).");
		}
	}

	internal static string PathOf(int slot) => ProjectSettings.GlobalizePath($"{Folder}/slot_{slot}.json");
}
