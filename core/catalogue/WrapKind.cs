namespace Petal;

/// <summary>
/// Every wrap a bouquet can be tied in (GAMEPLAY.md §5.5); its details live in <see cref="WrapData"/>.
/// Data files store these as numbers, so never renumber an existing value.
/// </summary>
public enum WrapKind
{
	BrownPaper = 0,
	Cellophane = 1,
	FloralPaper = 2,
	Newspaper = 3,
	PinkTissue = 4,
	PolkaDot = 5,
	Striped = 6,
	GoldFoil = 7,
	SilverFoil = 8,
}
