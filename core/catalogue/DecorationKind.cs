namespace Petal;

/// <summary>
/// Every decoration a bouquet can have (GAMEPLAY.md §5.5); its details live in <see cref="DecorationData"/>.
/// Data files store these as numbers, so never renumber an existing value.
/// </summary>
public enum DecorationKind
{
	Ribbon = 0,
	Card = 1,
	Glitter = 3,
	Lace = 4,
	Butterfly = 6,
	Pearls = 7,
}
