using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Petal;

/// <summary>
/// The workbench where a bouquet is made for the customer at the desk (GAMEPLAY.md §5.5, docs/CRAFTING.md), shown
/// over the shop, with their request and budget at the top. Three steps choose what the rail beside the bouquet holds: wraps, the bucket of today's stems, and
/// extras. Stems and extras are dragged from the rail onto the bouquet. The wrap and extras are paid for as they're
/// chosen; the stems are only used up at Hand over, and closing it puts everything back and refunds what was paid.
/// </summary>
public partial class Crafting : Control
{
	private enum Step { Wrap, Flowers, Extras }

	public event Action<Bouquet> HandedOver;
	/// <summary>Coins paid for the wrap or decorations (positive) or refunded (negative), and the bouquet they went to or came from.</summary>
	public event Action<int, Control> MoneyMoved;

	[Export] private PackedScene _bucketStemScene;
	[Export] private PackedScene _choiceCardScene;
	[Export] private Texture2D _coin;

	private const int BudgetCoinSize = 30;

	private GameState _game;
	private Bouquet _bouquet;
	/// <summary>What the bouquet had cost at the last refresh, to tell when money was paid or refunded.</summary>
	private int _paid;
	private readonly Dictionary<Step, Button> _steps = new();
	/// <summary>Brings each item on the rail up to date with the bouquet.</summary>
	private readonly List<Action> _railRefresh = new();

	private BouquetView _view;
	private CustomerView _face;
	private RichTextLabel _request;
	private ScrollContainer _railScroll;
	private Container _rail;
	private Button _handOver;
	private Control _wrap;

	public override void _Ready()
	{
		_view = GetNode<BouquetView>("%Bouquet");
		_face = GetNode<CustomerView>("%Face");
		_request = GetNode<RichTextLabel>("%RequestLabel");
		_railScroll = GetNode<ScrollContainer>("%RailScroll");
		_rail = GetNode<Container>("%Rail");
		_handOver = GetNode<Button>("%HandOverButton");
		_wrap = GetNode<Control>("%Wrap");

		_steps[Step.Wrap] = GetNode<Button>("%WrapStep");
		_steps[Step.Flowers] = GetNode<Button>("%FlowersStep");
		_steps[Step.Extras] = GetNode<Button>("%ExtrasStep");
		foreach (var (step, button) in _steps)
			button.Pressed += () => ShowStep(step);
		_handOver.Pressed += OnHandOverPressed;
	}

	/// <summary>Starts a new bouquet for the customer, on the Wrap step.</summary>
	public void Open(Customer customer)
	{
		_game = GameState.Current;
		_face.ShowCustomer(customer);
		// The budget's coins follow straight after the text, wrapping with it.
		var line = string.Format(Tr("“{0}”"), customer.Request.Text).Replace("[", "[lb]");
		var coin = $"[img={BudgetCoinSize}x{BudgetCoinSize} valign=center]{_coin.ResourcePath}[/img]";
		_request.Text = $"{line}  {string.Concat(Enumerable.Repeat(coin, customer.Budget))}";
		_bouquet = new Bouquet(_game);
		_paid = _bouquet.Cost;
		_bouquet.Changed += Refresh;
		_view.Arrange(_bouquet);
		ShowStep(Step.Wrap);
		Show();
	}

	/// <summary>Nothing has been done to the bouquet yet, so closing the workbench loses nothing.</summary>
	public bool IsUntouched => _bouquet.IsUntouched;

	/// <summary>Closes the workbench without handing over: the stems go back to the bucket and the money is refunded.</summary>
	public void Cancel()
	{
		_bouquet.Cancel();
		Hide();
		if (_paid > 0)
			MoneyMoved?.Invoke(-_paid, _wrap);
	}

	private void OnHandOverPressed()
	{
		if (!_bouquet.CanHandOver) return;
		Hide();
		HandedOver?.Invoke(_bouquet);
	}

	private void ShowStep(Step step)
	{
		foreach (var (each, button) in _steps)
			button.SetPressedNoSignal(each == step);

		_rail.ClearChildren();
		_railRefresh.Clear();
		switch (step)
		{
			case Step.Wrap:
				FillWraps();
				break;
			case Step.Flowers:
				FillBucket();
				break;
			case Step.Extras:
				FillExtras();
				break;
		}
		_railScroll.ScrollVertical = 0;
		Refresh();
	}

	private void FillWraps()
	{
		var group = new ButtonGroup();
		foreach (var wrap in GameData.Instance.Wraps)
		{
			var card = AddCard(wrap.Picture, wrap.Name, wrap.Price);
			card.ButtonGroup = group;
			card.Pressed += () => _bouquet.Use(wrap);
			_railRefresh.Add(() => card.Refresh(_bouquet.Wrap == wrap, _bouquet.CanUse(wrap)));
		}
	}

	private void FillBucket()
	{
		foreach (var (stem, _) in _game.Inventory)
		{
			var item = _bucketStemScene.Instantiate<BucketStem>();
			_rail.AddChild(item);
			item.SetStem(stem);
			_railRefresh.Add(() => item.Refresh(_bouquet.Left(stem), _bouquet.CanAdd(stem)));
		}
	}

	private void FillExtras()
	{
		foreach (var decoration in GameData.Instance.Decorations)
		{
			var card = AddCard(decoration.Picture, decoration.Name, decoration.Price);
			card.MakeDraggable(decoration, () => PlacedPiece.DragPreview(decoration));
			_railRefresh.Add(() => card.Refresh(false, _bouquet.CanAdd(decoration)));
		}
	}

	private ChoiceCard AddCard(Texture2D picture, string name, int price)
	{
		var card = _choiceCardScene.Instantiate<ChoiceCard>();
		_rail.AddChild(card);
		card.SetChoice(picture, Tr(name), price);
		return card;
	}

	private void Refresh()
	{
		_handOver.Disabled = !_bouquet.CanHandOver;
		if (_bouquet.Cost != _paid)
			MoneyMoved?.Invoke(_bouquet.Cost - _paid, _wrap);
		_paid = _bouquet.Cost;
		_view.Refresh();
		foreach (var refresh in _railRefresh)
			refresh();
	}
}
