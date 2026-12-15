using System;
using System.Collections.Generic;
using Godot;

namespace Petal;

/// <summary>
/// The save-slot screen Play opens in the main menu (GAMEPLAY.md §2): an empty slot starts a new game, a saved one is
/// continued from its last morning or deleted after asking. Back raises <see cref="BackRequested"/>; the menu decides
/// where it goes.
/// </summary>
public partial class SaveSlotsScreen : Control
{
	public event Action BackRequested;

	[Export] private PackedScene _cardScene;

	private readonly List<SaveSlotCard> _cards = new();
	private QuestionPrompt _deletePrompt;
	private int _slotToDelete;

	public override void _Ready()
	{
		_deletePrompt = GetNode<QuestionPrompt>("%DeletePrompt");
		var slots = GetNode<Container>("%Slots");
		for (int slot = 1; slot <= SaveSlots.Count; slot++)
		{
			int thisSlot = slot;
			var card = _cardScene.Instantiate<SaveSlotCard>();
			slots.AddChild(card);
			card.NewGamePressed += () => StartNewGame(thisSlot);
			card.ContinuePressed += () => Continue(thisSlot);
			card.DeletePressed += () => AskToDelete(thisSlot);
			_cards.Add(card);
		}

		_deletePrompt.Confirmed += Delete;
		GetNode<Button>("%BackButton").Pressed += () => BackRequested?.Invoke();
		VisibilityChanged += () =>
		{
			if (Visible) Refresh();
		};
		if (Visible) Refresh();
	}

	private void Refresh()
	{
		for (int i = 0; i < _cards.Count; i++)
			_cards[i].ShowSave(SaveSlots.Read(i + 1));
	}

	private static void StartNewGame(int slot)
	{
		GameState.StartNewGame(slot);
		SceneChanger.GoTo(Scenes.Greenhouse);
	}

	/// <summary>The save may have gone or broken since the slots were shown; then the slot just shows as empty.</summary>
	private void Continue(int slot)
	{
		if (GameState.Continue(slot))
			SceneChanger.GoTo(Scenes.Greenhouse);
		else
			Refresh();
	}

	private void AskToDelete(int slot)
	{
		_slotToDelete = slot;
		_deletePrompt.Show();
	}

	private void Delete()
	{
		SaveSlots.Delete(_slotToDelete);
		Refresh();
	}
}
