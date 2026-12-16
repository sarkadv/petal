namespace Petal;

public enum StoryOutcome { Good, Poor, Declined }

/// <summary>
/// A story character at the counter (GAMEPLAY.md §5.7): with a beat of their story, or as a regular dropping in with a
/// remark about how it ended.
/// </summary>
public sealed record StoryVisit(StoryData Story, StoryBeatData Beat = null, string Remark = null)
{
	/// <summary>Who's talking, a translation key.</summary>
	public string Speaker => Beat is { Speaker: not "" } ? Beat.Speaker : Story.Name;
}
