using System;
using Godot;

namespace Petal;

/// <summary>
/// A customer drawn from placeholder parts (GAMEPLAY.md §1.1, SHOP.md §3): light SVGs tinted with a skin tone, hair
/// colour and clothes colour, with short or long hair, all picked from the customer's <see cref="Customer.Look"/>.
/// </summary>
public partial class CustomerView : Control
{
	[Export] private Color[] _skinTones = Array.Empty<Color>();
	[Export] private Color[] _hairColours = Array.Empty<Color>();
	[Export] private Color[] _clothesColours = Array.Empty<Color>();

	private CanvasItem _head;
	private CanvasItem _body;
	private CanvasItem _hairFront;
	private CanvasItem _hairBack;

	public override void _Ready()
	{
		_head = GetNode<CanvasItem>("%Head");
		_body = GetNode<CanvasItem>("%Body");
		_hairFront = GetNode<CanvasItem>("%HairFront");
		_hairBack = GetNode<CanvasItem>("%HairBack");
	}

	public void ShowCustomer(Customer customer)
	{
		var random = new Random(customer.Look);
		var hair = random.Pick(_hairColours);
		_head.SelfModulate = random.Pick(_skinTones);
		_body.SelfModulate = random.Pick(_clothesColours);
		_hairFront.SelfModulate = hair;
		_hairBack.SelfModulate = hair;
		_hairBack.Visible = random.Next(2) == 0;
	}
}
