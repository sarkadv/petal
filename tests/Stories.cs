namespace Petal.Tests;

/// <summary>Small made-up stories for tests, so they don't depend on the wording of real ones. Not a suite.</summary>
public static class Stories
{
	/// <summary>
	/// A story with beats <c>id.1</c> to <c>id.n</c> one after another, each asking for something cheerful (daisies
	/// fit) and due the day after the last visit. It ends well in <c>id.end</c>; <c>id.gone</c> is there to send it to.
	/// </summary>
	public static StoryData Story(string id, int beats = 2, int budget = 2)
	{
		var story = new StoryData { Id = id, Name = id, Look = 7, Budget = budget };
		for (int i = 1; i <= beats; i++)
			story.Beats.Add(new StoryBeatData
			{
				Id = $"{id}.{i}",
				Line = $"{id} says line {i}.",
				Ask = $"{id} asks {i}.",
				Request = new StoryRequest { Kind = RequestKind.Vibe, Tags = new[] { "cheerful" } },
				GapDays = 1,
				Next = i < beats ? $"{id}.{i + 1}" : $"{id}.end",
				GoodReply = $"{id} likes {i}.",
			});
		story.Endings.Add(new StoryEndingData { Id = $"{id}.end", RegularLines = new[] { $"{id} is a regular." } });
		story.Endings.Add(new StoryEndingData { Id = $"{id}.gone", Gone = true });
		return story;
	}

	/// <summary>The story's beat by its number, from 1.</summary>
	public static StoryBeatData At(this StoryData story, int beat) => story.Beats[beat - 1];
}
