using System;
using System.Collections.Generic;
using System.Linq;

namespace Petal;

/// <summary>
/// The story characters and how far each has got (GAMEPLAY.md §5.7). Each day one character comes in: one whose beat
/// is due, urgent ones first, then whoever has waited longest; with none due, the next character whose gate is open
/// comes in for the first time. How the bouquet goes, or declining, moves their story on. Once a story ends well the
/// character is a regular, and any other customer may be one of them dropping in.
/// </summary>
public class Regulars
{
	private readonly List<StoryProgress> _stories;

	private static GameData Data => GameData.Instance;

	public Regulars(IEnumerable<StoryData> stories) => _stories = stories.Select(s => new StoryProgress(s)).ToList();

	private Regulars(List<StoryProgress> stories) => _stories = stories;

	public IReadOnlyList<StoryProgress> Stories => _stories;

	public StoryProgress Of(StoryData story) => _stories.First(p => p.Story == story);

	/// <summary>The story character who comes in today; null if there's none.</summary>
	public StoryVisit Visitor(GameState game)
	{
		var progress = _stories
				.Where(p => p.HasStarted && !p.IsOver && game.Day - p.LastVisit >= p.Beat.GapDays)
				.OrderByDescending(p => p.Beat.Urgent)
				.ThenBy(p => p.LastVisit)
				.FirstOrDefault()
			?? _stories.FirstOrDefault(p => !p.HasStarted && GateIsOpen(p.Story, game));
		return progress == null ? null : new StoryVisit(progress.Story, progress.Beat);
	}

	private bool GateIsOpen(StoryData story, GameState game) =>
		game.Day >= story.EarliestDay
		&& story.NeedsFlowers.All(f => game.UnlockedFlowers.Any(u => u.Kind == f))
		&& (story.AfterBeat == "" || _stories.Any(p => p.HasPassed(story.AfterBeat)));

	/// <summary>Sometimes a regular drops in, though never two days running; null when nobody does.</summary>
	public StoryVisit DropIn(int day, Random random)
	{
		var regulars = _stories.Where(p => p.IsRegular && p.LastVisit < day - 1 && p.Ending.RegularLines.Length > 0)
			.ToList();
		if (regulars.Count == 0 || random.NextDouble() >= Data.RegularVisitChance) return null;
		var regular = random.Pick(regulars);
		regular.LastVisit = day;
		return new StoryVisit(regular.Story, Remark: random.Pick(regular.Ending.RegularLines));
	}

	/// <summary>
	/// Moves the story on after a beat: to the outcome's next beat or ending, or nowhere if the beat waits for another
	/// day. Returns the character's reply, a translation key; null for a visit that isn't a beat, or a good bouquet
	/// with no reply of its own.
	/// </summary>
	public string Resolve(StoryVisit visit, StoryOutcome outcome, int day)
	{
		if (visit?.Beat is not { } beat) return null;
		var (next, reply) = outcome switch
		{
			StoryOutcome.Good => (beat.Next, beat.GoodReply),
			StoryOutcome.Poor => (Or(beat.PoorNext, beat.Next), Or(beat.PoorReply, Data.PoorReply)),
			_ => (beat.DeclinedNext, Or(beat.DeclinedReply, Data.WaitReply)),
		};
		if (next != "")
			Of(visit.Story).MoveOn(next, day);
		return reply == "" ? null : reply;
	}

	private static string Or(string value, string otherwise) => value == "" ? otherwise : value;

	public List<StorySave> ToSave() => _stories.Select(p => p.ToSave()).ToList();

	/// <summary>Stories not in the save haven't started.</summary>
	public static Regulars FromSave(IEnumerable<StoryData> stories, List<StorySave> saves) =>
		new(stories.Select(s => saves.Find(save => save.Story == s.Id) is { } save
			? StoryProgress.FromSave(s, save)
			: new StoryProgress(s)).ToList());
}
