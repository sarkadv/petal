# Petal — Shop Screen

> The shop phase of the daily loop (GAMEPLAY.md §3, §5). GAMEPLAY.md §5 has the rules; this doc describes the
> screen as it is now: customers coming and going and bouquets made for them ([CRAFTING.md](CRAFTING.md)), but no
> requests or scoring yet.

---

## 1. Look

The inside of the cottage shop, seen from the front, in warm afternoon light (GAMEPLAY.md §1.1):

- A sage-green wall under dark rafters with a string of fairy lights, and a long plant shelf with pots and ivy trailing
  down at both ends.
- A window with a short café curtain, looking out on the **greenhouse** in the garden, with a soft shaft of sunlight
  falling from it across the wall and floor.
- Green wainscot, a wooden floor, and a bucket of flowers, a jug of sunflowers and a potted plant along the wall.
- An arched wooden door with a round window on the right, where customers come in.
- A wide, dark wooden **counter** with carved panels across the front of the screen, with a vase, a bell and a roll of
  brown paper on top; the customer stands behind it.
- The middle of the wall, behind the customer, is kept calm so the customer, clock and sign stand out.

Everything that never changes is one static SVG background, with the counter as a second SVG drawn over the customer.

### Layout

The same fixed **720×1280 stage**, centred, as the greenhouse. Extra space around it is plain dark wood.

| Where | What |
|---|---|
| Top | Back button, day chalkboard, inventory button, money pill (as in the greenhouse) |
| On a small shelf between the window and the door | The shop clock (§2) |
| Hanging on the door | The **Close Shop** sign (§4) |
| Behind the counter | The customer (§3) |
| On the front of the counter | The customer's speech bubble, then **Decline** and **Accept** under it (§3) |

## 2. Clock

A little peach alarm clock with two bells shows the shop's time in large, rounded dark digits (Fredoka) on a pale screen (*9:30*). The shop opens at 9:00 and closes at 17:00, and the
clock only moves on actions (GAMEPLAY.md §5.1): a customer coming in takes 30 min, a bouquet 60 min, a decline 10 min.
The next customer only comes in if they'd reach the counter before 17:00, so serving everyone fits **5 customers** in a
day. The times and hours are in `data/game_data.tres`.

## 3. Customers

- One customer at a time walks in through the door and up to the counter. Customers are placeholder townsfolk built
  from tinted parts (skin tone, short or long hair and its colour, clothes colour), so they look different.
- At the counter a speech bubble under them, as wide as the two buttons below it and with its tail pointing up at
  them, shows what they say (a placeholder line such as *Something nice, please!*) and their
  budget as 1–3 gold coins. **Decline** and **Accept** appear on the counter. Once the customer reaches
  the counter, the bubble slides up from below into place, fading in, and the buttons follow it a moment later.
- **Accept** opens the workbench over the shop (GAMEPLAY.md §5.5, [CRAFTING.md](CRAFTING.md)). Once the
  bouquet is handed over they pay **10 coins per budget coin** (placeholder until satisfaction scoring, §5.6), say
  *Thank you!* and walk out. Closing the workbench with Back leaves them waiting at the counter. The coins in the
  speech bubble fly one by one along a curve up to the money pill, which bounces and counts up as each lands, like the
  harvested flowers flying to the basket in the greenhouse.
- With no flowers in the inventory a bouquet can't be made, so **Accept** isn't shown: **Decline** is the only
  button, as wide as both, and after its label a grey ⓘ and *You have no flowers*.
- **Decline** sends them off without paying; they say *Maybe next time!* and walk out.
- After saying goodbye the customer walks back out of the door (about half a second) while their bubble slides back
  down and fades away.
- Then the next customer comes in, or the day ends (§4).

## 4. End of the day

The day ends when the clock reaches closing time, or when the player taps the **Close Shop** sign
(always available, GAMEPLAY.md §5.1): a cream board with green lettering hanging on two strings from a nail on the
door, centred on the door. So it isn't tapped by accident, the sign first asks *Close the shop?* (*The day will end
and no more customers will come in today.*) with **Keep open** and **Close**; Back or a tap outside the card also
keeps the shop open. Today's harvested flowers wilt and the night passes (GAMEPLAY.md §4.5, §6).
The shop then gives way to a separate **day-over screen** filling the whole screen in the cream of the
cards (no shop behind it), showing *Day 1 is over* / *Den 1 je u konce* (the day just played), how many customers were served and the coins earned, a
placeholder picture of a bouquet, and **Next day**
to go to the greenhouse for the next morning.

## 5. Back

Back closes the inventory if it's open, then the workbench (CRAFTING.md §5); otherwise it returns to the main menu, as
in the greenhouse.

---

## Implementation

| File | What |
|---|---|
| `scenes/shop/shop.tscn`, `Shop.cs` | The screen: stage, customer walking in and out, speech bubble, coins flying to the wallet, desk buttons, Close Shop question |
| `scenes/day_over/day_over.tscn`, `DayOver.cs` | The day-over screen: the *Day N is over* card and **Next day** (Back does the same) |
| `core/game/DayResult.cs` | How a shop day went, kept on `GameState.LastDay` for the day-over screen |
| `scenes/shop/crafting/` | The workbench for making the bouquet, shown over the shop (see CRAFTING.md) |
| `scenes/shared/top_bar.tscn`, `TopBar.cs` | The top bar, shared with the greenhouse: Back, day, inventory basket, wallet; coins count in the wallet once they land |
| `core/ui/Flight.cs` | The curved flight of the coins, shared with the greenhouse's harvest |
| `scenes/shop/customer/customer.tscn`, `CustomerView.cs` | A customer from placeholder parts, with the colour palettes they're tinted from |
| `scenes/shop/art/`, `scenes/shop/customer/art/` | Placeholder SVG art: background (with the sign's strings and nail), counter, clock, bubble tail, customer parts |
| `ui/petal_theme.tres` | `ClockLabel` (the clock's digits) and `HangingSignButton` (the Close Shop sign) |
| `scenes/shared/inventory/inventory.tscn`, `scenes/shared/count_badge.tscn` | The inventory window and badge, shared with the greenhouse |
| `core/game/ShopDay.cs` | One day of the shop: clock, customer at the desk, serving a bouquet, declining, closing |
| `core/game/Customer.cs` | A customer: their line, budget and look |
| `data/game_data.tres` | Opening hours, minutes per action, payment per budget coin, customer lines |

## Open points

- **Placeholders:** requests (§5.3), accept/decline hints (§5.4) and satisfaction (§5.6) don't exist yet; the
  customer lines and the payment are stand-ins.
- **Leaving mid-day:** Back to the menu and Play again goes to the same morning's greenhouse, keeping the money
  already earned, so the shop can be opened twice in one day. Saves (GAMEPLAY.md §2) will send the player back to the
  morning autosave instead.
- **Summary:** leftover flowers and journal entries (GAMEPLAY.md §6) aren't listed yet, and there's no upgrade shop
  (§7) between the summary and the next morning.
- **Close Shop sign:** in Czech (*Zavřít obchod*) the sign is wider than the door; it stays centred on it and just fits
  on the 720-wide stage.
