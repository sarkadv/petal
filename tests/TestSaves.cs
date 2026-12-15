using System.IO;
using Godot;

namespace Petal.Tests;

/// <summary>Points the save slots at a folder of their own for a test, so real saves are never touched. Not a suite.</summary>
public static class TestSaves
{
	private const string Folder = "user://test_saves";

	public static void Use()
	{
		Remove();
		SaveSlots.Folder = Folder;
	}

	public static void Restore()
	{
		Remove();
		SaveSlots.Folder = SaveSlots.DefaultFolder;
	}

	private static void Remove()
	{
		string path = ProjectSettings.GlobalizePath(Folder);
		if (Directory.Exists(path))
			Directory.Delete(path, recursive: true);
	}
}
