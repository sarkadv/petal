using Godot;

namespace Petal;

/// <summary>
/// One visit in a story (GAMEPLAY.md §5.7): what the character says and asks for, how long after their last visit
/// they come, and where each outcome leads. <c>Next</c> fields hold a beat id or an ending id. Reply fields left empty
/// use the shared reply (<see cref="GameData.PoorReply"/>, <see cref="GameData.WaitReply"/>).
/// </summary>
[GlobalClass]
public partial class StoryBeatData : Resource
{
	/// <summary>Like <c>ellie.3</c>.</summary>
	[Export] public string Id { get; set; } = "";

	/// <summary>Who's talking if it isn't the character (<c>Ellie's mum</c>); empty for the character.</summary>
	[Export] public string Speaker { get; set; } = "";

	/// <summary>What they say at the counter.</summary>
	[Export] public string Line { get; set; } = "";

	/// <summary>The request in a few words, for the workbench.</summary>
	[Export] public string Ask { get; set; } = "";

	[Export] public StoryRequest Request { get; set; }

	/// <summary>Days after their last visit before this beat is due; the first beat's is ignored.</summary>
	[Export] public int GapDays { get; set; }

	/// <summary>Comes before any other due beat, and can't wait: declining takes <see cref="DeclinedNext"/>.</summary>
	[Export] public bool Urgent { get; set; }

	/// <summary>Coins offered; -1 for the story's <see cref="StoryData.Budget"/>, 0 for none (§5.6 exceptions).</summary>
	[Export] public int Budget { get; set; } = -1;

	/// <summary>When above 0, paid instead of what the review says, whatever the bouquet.</summary>
	[Export] public int FixedPay { get; set; }

	/// <summary>After a bouquet that fits the request.</summary>
	[Export] public string Next { get; set; } = "";
	[Export] public string GoodReply { get; set; } = "";

	/// <summary>After a bouquet that doesn't fit; an empty <see cref="PoorNext"/> goes where a good one goes.</summary>
	[Export] public string PoorReply { get; set; } = "";
	[Export] public string PoorNext { get; set; } = "";

	/// <summary>After Decline; an empty <see cref="DeclinedNext"/> means the beat waits for another day.</summary>
	[Export] public string DeclinedReply { get; set; } = "";
	[Export] public string DeclinedNext { get; set; } = "";
}
