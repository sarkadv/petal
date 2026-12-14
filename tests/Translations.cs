using System.Linq;
using Godot;

namespace Petal.Tests;

/// <summary>Checks strings the game builds in code are in the translations. Not a suite.</summary>
public static class Translations
{
	public static bool HasCzech(string key) =>
		TranslationServer.FindTranslations("cs", true).Any(t => t.GetMessage(key).ToString() != "");
}
