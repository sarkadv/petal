# Petal — Bouquet Crafting

> Making a bouquet for the customer at the desk (GAMEPLAY.md §5.5). GAMEPLAY.md has the rules; this doc describes the
> screen as it is now: wrap, flowers and extras with costs and limits; the customer judges the result (§5.6). The
> agreed mockup is option C on the [crafting canvas](https://claude.ai/artifact/HxDhRDALFFTFPjo2cuVy34).

---

## 1. Look and layout

A florist's workbench in soft morning light (GAMEPLAY.md §1.1), shown over the shop when the player taps **Accept**
at the counter (GAMEPLAY.md §5.4). It uses the shop's 720×1280 stage and keeps the shop's top bar (Back, day, inventory, wallet) above it.

| Where | What |
|---|---|
| Top | The shop's top bar |
| Under it | The request strip: the customer's face in a round frame and what they asked for, in quotes (for a story character, their request in a few words: *Pink tulips, Mum's favourite.*), and their budget as one to three gold coins at the strip's right end |
| Left, most of the screen | The workbench: a cream wall with a shaft of light, a wooden table with a spool of twine and scissors, and the bouquet standing on it (§2) |
| Right | The rail: a scrolling column whose cards depend on the step (§3) |
| Under both | The three steps: **Wrap**, **Flowers**, **Extras** |
| Bottom | **Hand over** |

## 2. The bouquet

- The **wrap** is a paper cone with its stems tied by twine. All wraps have the same shape and differ in colour and
  pattern: brown paper, see-through cellophane, floral paper, newspaper, pink tissue paper, polka-dot paper, striped
  paper, gold foil and silver foil.
- **Flowers** stay where the player drops them, anywhere in the space above the wrap; a drop outside that space moves
  the flower to its nearest edge. Each flower has its own drawing (daisy, tulip, carnation, fern; other flowers use a
  generic bloom), tinted to its colour. A green stem is drawn from every flower down to the twine tie, behind the wrap.
  The flower dropped last is on top.
- **Decorations** (ribbon, little card, glitter, lace, paper butterfly, pearls) are placed freely too, as many of each
  as the player likes, anywhere on the bouquet, wrap included, in front of the flowers and the wrap.
- Whatever was dropped or moved last is on top of its layer.

## 3. Steps and the rail

The steps can be switched freely, in any order; the workbench opens on **Wrap** with brown paper chosen.

- **Wrap:** a card per wrap with its picture, name and price (*Free* for brown paper).
  Tapping one chooses it.
- **Flowers:** today's inventory, as in the inventory window: one item per flower, colour and quality, with
  how many are left. Each item is captioned with the flower's name; its colour shows in the picture. A stem is **dragged sideways** out of the inventory onto the bouquet; dragging up or down scrolls the
  inventory. A placed flower can be dragged to another spot, or dropped anywhere off the bouquet to put it back.
- **Extras:** a card per decoration with its picture, name and price.
  Like stems, a decoration is dragged sideways off its card onto the bouquet, and dropped off the bouquet to take it
  back.

Wraps and extras the player can't pay for are greyed out (a wrap counts the current one as refunded). Inventory items are
greyed out once they're all in the bouquet.

## 4. Rules

- A bouquet can hold any number of stems, whatever the wrap.
- The wrap and each decoration are **paid for the moment they're chosen or placed**, and the wallet in the top bar
  shows it straight away. Changing the wrap refunds the old one; taking a decoration off refunds it.
- Paying sends up to three coins flying from the wallet into the bouquet, with a red *−2* under the wallet as it
  bounces. A refund flies back the other way and is counted when it lands, with a green *+2*.
- Stems aren't used up while the bouquet is being made. **Hand over** is possible once there's at least one stem;
  until then it's greyed out and reads *Hand over ⓘ Add a flower first* / *Předat ⓘ Nejdřív přidejte květinu*. Then
  the stems leave the inventory and the shop goes on as in SHOP.md §3 (the
  customer reacts, pays as much as they like it and leaves; the clock moves on an hour).
- Prices are in `data/game_data.tres` (placeholders: newspaper 2, pink tissue paper 2, cellophane 3, polka-dot and
  striped paper 4, floral paper 5, gold and silver foil 7; ribbon 2, card 1,
  glitter 2, lace 3, paper butterfly 2, pearls 4). Each decoration on the bouquet
  is paid for, and taking one off refunds it.

## 5. Back

Back closes the inventory if it's open. Otherwise, once the bouquet has a stem, a decoration or a wrap other than brown
paper, it asks first: *Put the bouquet away?* (*The flowers go back in your inventory and the wrap and extras are refunded.
The customer will keep waiting.*) with **Keep making** and **Put away**; Back or a tap outside the card also keeps
making. An untouched bouquet is put away without asking.

Putting it away closes the workbench without using anything up, and everything paid for the wrap and decorations is
refunded. The customer is
still at the counter, no time has passed, and the next **Accept** starts again from an empty bouquet.

---

## Implementation

| File | What |
|---|---|
| `scenes/shop/crafting/crafting.tscn`, `Crafting.cs` | The screen, placed inside `shop.tscn`: request strip, steps, rail, Hand over |
| `scenes/shop/shop.tscn` (`PutAwayPrompt`), `Shop.cs` | The *Put the bouquet away?* question Back asks (§5) |
| `scenes/shop/crafting/BouquetView.cs` | The bouquet on the workbench: dropping and moving flowers and decorations, stems, wrap |
| `scenes/shop/crafting/bucket_stem.tscn`, `BucketStem.cs` | An inventory item for a stem, dragged sideways onto the bouquet |
| `scenes/shop/crafting/PlacedPiece.cs` | A flower or decoration on the bouquet, and the picture carried under the finger |
| `core/ui/SidewaysDrag.cs` | Picking something up out of a scrolling column with a sideways drag |
| `scenes/shop/crafting/choice_card.tscn`, `ChoiceCard.cs` | A wrap card (tapped) or decoration card (dragged) on the rail |
| `scenes/shop/crafting/art/` | Placeholder SVGs: workbench, wraps, decorations, the frame behind the customer's face |
| `scenes/shared/art/flowers/` | Placeholder flower heads, white so they can be tinted; also used by the inventory |
| `core/game/Bouquet.cs` | The bouquet's rules: what's left in the inventory, what can be afforded, cost |
| `core/game/GameState.cs`, `ShopDay.cs` | `Pay` / `Refund` for the wrap and decorations, `HandOver` uses the stems; `Serve` hands the bouquet to the customer |
| `core/catalogue/WrapData.cs`, `DecorationData.cs` | Wraps and decorations, listed in `data/game_data.tres` |
| `scenes/shared/budget.tscn`, `Budget.cs` | The budget's coins at the end of the request strip, shared with the shop's speech bubble tab |
| `scenes/shared/button_note.tscn`, `ButtonNote.cs` | *Hand over ⓘ Add a flower first* over the greyed-out button, shared with the shop's Decline |
| `ui/petal_theme.tres` | `RequestPanel` (the request strip), `CardButton` (the rail's cards), `MoneyLossLabel` and `MoneyGainLabel` (the −2 / +2 by the wallet) |

## Open points

- **Diagonal drags:** a stem or decoration leaves the rail only when the finger moves more sideways than up or down. Check on a
  phone that dragging towards the bouquet feels natural; press-and-hold to pick up is the alternative.
- **Premium wraps** (Premium wrap supplier, GAMEPLAY.md §7) don't exist yet, so every wrap is available.
- **Arrangement** isn't kept after Hand over; the bouquet album (GAMEPLAY.md §8.3) will need the flowers' positions.
