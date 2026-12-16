using System.Collections.Generic;
using System.Linq;

namespace Petal;

/// <summary>
/// How far one character has got in their story (GAMEPLAY.md §5.7): the beat they come with next, or the ending they
/// reached, the day they last came in, and the beats they're past.
/// </summary>
public class StoryProgress
{
	private readonly HashSet<string> _passed = new();

	public StoryProgress(StoryData story)
	{
		Story = story;
		Beat = story.Beats[0];
	}

	public StoryData Story { get; }
	/// <summary>The beat they come with next; null once the story has ended.</summary>
	public StoryBeatData Beat { get; private set; }
	public StoryEndingData Ending { get; private set; }
	/// <summary>The day of their last visit that moved the story on, or of their last drop-in as a regular.</summary>
	public int LastVisit { get; set; }

	public bool HasStarted => _passed.Count > 0;
	public bool IsOver => Ending != null;
	public bool IsRegular => Ending is { Gone: false };
	public bool HasPassed(string beat) => _passed.Contains(beat);

	/// <summary>Leaves the current beat for another beat or an ending, by its id.</summary>
	public void MoveOn(string next, int day)
	{
		_passed.Add(Beat.Id);
		LastVisit = day;
		Beat = Story.Beat(next);
		Ending = Beat == null ? Story.Ending(next) : null;
	}

	public StorySave ToSave() => new(Story.Id, Beat?.Id, Ending?.Id, LastVisit, _passed.ToList());

	/// <summary>A beat or ending that's no longer in the story starts it again from the beginning.</summary>
	public static StoryProgress FromSave(StoryData story, StorySave save)
	{
		var progress = new StoryProgress(story) { LastVisit = save.LastVisit };
		progress.Ending = story.Ending(save.Ending);
		progress.Beat = story.Beat(save.Beat) ?? (progress.Ending == null ? story.Beats[0] : null);
		progress._passed.UnionWith(save.Passed);
		return progress;
	}
}
