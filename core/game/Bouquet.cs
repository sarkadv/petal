using System;
using System.Collections.Generic;
using System.Linq;

namespace Petal;

/// <summary>
/// A bouquet being made for a customer (GAMEPLAY.md §5.5): a wrap, any number of stems from today's inventory,
/// and decorations, as many of each as the player likes and can pay for. The wrap and decorations are paid for as soon
/// as they're chosen and refunded when they're taken off or the bouquet is given up (<see cref="Cancel"/>); the stems
/// only leave the inventory when it's handed over (<see cref="GameState.HandOver"/>).
/// </summary>
public class Bouquet
{
	private readonly GameState _game;
	private readonly List<Stem> _stems = new();
	private readonly List<DecorationData> _decorations = new();

	public event Action Changed;

	public Bouquet(GameState game)
	{
		_game = game;
		Wrap = GameData.Instance.Wraps[0];
		_game.Pay(Wrap.Price);
	}

	public WrapData Wrap { get; private set; }
	public IReadOnlyList<Stem> Stems => _stems;
	public IReadOnlyList<DecorationData> Decorations => _decorations;

	/// <summary>What has been paid for the wrap and decorations.</summary>
	public int Cost => Wrap.Price + _decorations.Sum(d => d.Price);

	/// <summary>What the bouquet is worth to a customer (§5.6): its stems plus what was paid for the wrap and decorations.</summary>
	public float Value => _stems.Sum(s => s.Value) + Cost;

	public bool CanHandOver => _stems.Count > 0;

	/// <summary>Still as it started: no stems or decorations, in the first wrap.</summary>
	public bool IsUntouched => _stems.Count == 0 && _decorations.Count == 0 && Wrap == GameData.Instance.Wraps[0];

	/// <summary>How many of these stems are still in the bucket, not yet in the bouquet.</summary>
	public int Left(Stem stem) => _game.StemCount(stem) - _stems.Count(s => s == stem);

	public bool CanAdd(Stem stem) => Left(stem) > 0;

	/// <summary>The current wrap, or another the player can afford once the current one is refunded.</summary>
	public bool CanUse(WrapData wrap) => wrap == Wrap || _game.Money + Wrap.Price >= wrap.Price;

	/// <summary>How many of this decoration are on the bouquet; each one is paid for.</summary>
	public int Count(DecorationData decoration) => _decorations.Count(d => d == decoration);

	public bool CanAdd(DecorationData decoration) => _game.Money >= decoration.Price;

	public bool Add(Stem stem)
	{
		if (!CanAdd(stem)) return false;
		_stems.Add(stem);
		return NotifyChanged();
	}

	/// <summary>Puts one of these stems back in the bucket.</summary>
	public bool Remove(Stem stem) => _stems.Remove(stem) && NotifyChanged();

	public bool Use(WrapData wrap)
	{
		if (!CanUse(wrap)) return false;
		_game.Refund(Wrap.Price);
		_game.Pay(wrap.Price);
		Wrap = wrap;
		return NotifyChanged();
	}

	public bool Add(DecorationData decoration)
	{
		if (!_game.Pay(decoration.Price)) return false;
		_decorations.Add(decoration);
		return NotifyChanged();
	}

	/// <summary>Takes one of this decoration off and refunds it.</summary>
	public bool Remove(DecorationData decoration)
	{
		if (!_decorations.Remove(decoration)) return false;
		_game.Refund(decoration.Price);
		return NotifyChanged();
	}

	/// <summary>Gives the bouquet up for good: everything paid for it is refunded and the stems stay in the inventory.</summary>
	public void Cancel()
	{
		_game.Refund(Cost);
		_stems.Clear();
		_decorations.Clear();
	}

	private bool NotifyChanged()
	{
		Changed?.Invoke();
		return true;
	}
}
