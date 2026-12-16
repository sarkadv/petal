# Petal — Shop Screen

> The shop phase of the daily loop (GAMEPLAY.md §3, §5). GAMEPLAY.md §5 has the rules; this doc describes the
> screen as it is now: customers coming in with requests, bouquets made for them ([CRAFTING.md](CRAFTING.md)) and
> their reaction and payment.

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
| Hanging on the door | The **Close shop** sign (§4) |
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
  them, shows their request (GAMEPLAY.md §5.3: *Something wild, like a meadow.*, *Six red tulips, please.*,
  *Surprise me!*), sometimes with a wish for a wrap or decoration after it (*Newspaper, if you can.*). Their budget,
  1–3 gold coins, is on a tab at the bubble's top right, grown out of it: the bubble's border runs up and round the
  coins, curving out of the edge at the tab's bottom corners. **Decline** and **Accept** appear on the counter. Once the customer reaches
  the counter, the bubble slides up from below into place, fading in, and the buttons follow it a moment later.
- **Accept** opens the workbench over the shop (GAMEPLAY.md §5.5, [CRAFTING.md](CRAFTING.md)).
- Once the bouquet is handed over, the customer judges it (GAMEPLAY.md §5.6): a face showing their reaction appears
  in the bubble beside their one line of feedback (*It's just what I wanted!*), and they pay and walk out. Closing
  the workbench with Back leaves them waiting at the counter. The coins on the bubble's tab fly one by one along a
  curve up to the money pill, with one more coin for a tip, and the pill bounces and counts up as each lands, like
  the harvested flowers flying to the basket in the greenhouse.
- With no flowers in the inventory a bouquet can't be made, so **Accept** isn't shown: **Decline** is the only
  button, as wide as both, and after its label a grey ⓘ and *You have no flowers*.
- **Decline** sends them off without paying; they say *Maybe next time!* and walk out.
- **Story characters** (GAMEPLAY.md §5.7) come in as one of the first four customers of the day. Their name is on a small rose tab standing on the
  bubble's top edge at its left: straight along the bottom, rounded at the top, its bottom corners curving out into
  the bubble's edge (random customers have none), they say their beat's line instead of a request, and after the bouquet
  or Decline they say their own reply instead of the feedback or *Maybe next time!*. One who can't pay has no coin tab.
  Each always looks the same (a fixed look until they get their own art).
- **Long lines** come a page at a time: text that wouldn't fit the bubble at 20 px is split at sentence ends into pages
  that do, with a small down arrow at the bubble's bottom right while there's more; a tap anywhere shows the next
  page. The coin tab is there from the first page; Decline and Accept come up with the last page, and a goodbye's two seconds start with its last page. Random
  customers' requests always fit on one page.
- The goodbye stays for two seconds so it can be read, or until the player taps the screen. Then the customer walks
  back out of the door (about half a second) while their bubble slides back down and fades away.
- Then the next customer comes in, or the day ends (§4).

## 4. End of the day

The day ends when the clock reaches closing time, or when the player taps the **Close shop** sign
(always available, GAMEPLAY.md §5.1): a cream board with green lettering hanging on two strings from a nail on the
door, centred on the door. So it isn't tapped by accident, the sign first asks *Close the shop?* (*The day will end
and no more customers will come in today.*) with **Keep open** and **Close**; Back or a tap outside the card also
keeps the shop open. Today's harvested flowers wilt and the night passes (GAMEPLAY.md §4.5, §6).
The shop then gives way to a separate **day-over screen** filling the whole screen in the cream of the
cards (no shop behind it): *Day 1 is over* / *Den 1 je u konce* (the day just played), then a paper card with a
placeholder picture of a bouquet over two figures side by side, how many customers were served and the coins earned,
each with a small grey caption under it, and **Next day** under the card to go to the greenhouse for the next morning.

## 5. Back

Back closes the inventory if it's open, then the workbench (CRAFTING.md §5); otherwise it asks *Leave for the menu?*
(*Today's progress will be lost.*) with **Stay** and **Leave**, as in the greenhouse (GAMEPLAY.md §2).

---

## Implementation

| File | What |
|---|---|
| `scenes/shop/shop.tscn`, `Shop.cs` | The screen: stage, customer walking in and out, speech bubble, coins flying to the wallet, desk buttons, Close shop question |
| `scenes/day_over/day_over.tscn`, `DayOver.cs` | The day-over screen: the *Day N is over* card and **Next day** (Back does the same) |
| `core/game/DayResult.cs` | How a shop day went, kept on `GameState.LastDay` for the day-over screen |
| `scenes/shop/crafting/` | The workbench for making the bouquet, shown over the shop (see CRAFTING.md) |
| `scenes/shared/question_prompt.tscn`, `QuestionPrompt.cs` | The *Close the shop?* and *Put the bouquet away?* questions, shared with the greenhouse and the save slots |
| `scenes/shared/leave_prompt.tscn`, `LeavePrompt.cs` | The *Leave for the menu?* question, shared with the greenhouse |
| `scenes/shared/top_bar.tscn`, `TopBar.cs` | The top bar, shared with the greenhouse: Back, day, inventory basket, wallet; coins count in the wallet once they land |
| `core/ui/Flight.cs` | The curved flight of the coins, shared with the greenhouse's harvest |
| `scenes/shop/customer/customer.tscn`, `CustomerView.cs` | A customer from placeholder parts, with the colour palettes they're tinted from |
| `scenes/shop/art/`, `scenes/shop/customer/art/` | Placeholder SVG art: background (with the sign's strings and nail), counter, clock, bubble tail, reaction faces (`reactions/`), customer parts |
| `scenes/shared/budget.tscn`, `Budget.cs` | The budget's coins on the speech bubble's tab, shared with the workbench's request strip |
| `scenes/shared/button_note.tscn`, `ButtonNote.cs` | *Decline ⓘ You have no flowers*, shared with the workbench's Hand over |
| `ui/petal_theme.tres` | `NameTabLabel` (a story character's name tab), `ClockLabel` (the clock's digits), `HangingSignButton` (the Close shop sign), `PopoverPanel` (the speech bubble, as the greenhouse's popovers), `SpeechTabPanel` (the coin tab grown out of the bubble), `PaperPanel` (the day-over card) |
| `scenes/shared/inventory/inventory.tscn`, `scenes/shared/count_badge.tscn` | The inventory window and badge, shared with the greenhouse |
| `core/game/ShopDay.cs` | One day of the shop: clock, customer at the desk, serving a bouquet, declining, closing |
| `core/game/Customer.cs` | A customer: their request, budget, favourite decoration and look, and for a story character their visit, name, line and short ask |
| `core/game/Regulars.cs`, `StoryProgress.cs`, `StoryVisit.cs` | Story characters (GAMEPLAY.md §5.7): who comes first today, how each outcome moves a story on, regulars dropping in |
| `core/catalogue/StoryData.cs`, `StoryBeatData.cs`, `StoryEndingData.cs`, `StoryRequest.cs`, `data/stories/` | A story: its gate, beats with their requests and replies, and endings, one file per character |
| `core/ui/LabelExtensions.cs` | Shrinking a line to fit the bubble and splitting it into pages |
| `localization/stories.csv` | Story lines, keyed by id (`story.ellie.1.line`) rather than by their English |
| `core/game/Request.cs` | What a customer asks for (GAMEPLAY.md §5.3), and its text |
| `core/game/Review.cs` | How a customer likes the bouquet: the three checks, reaction, payment, tip and feedback (§5.6) |
| `core/catalogue/VibeLineData.cs` | A vibe request's line and the tags that suit it |
| `core/catalogue/ReactionData.cs` | One row of the reaction table: its payment multiplier and tip |
| `data/game_data.tres` | Opening hours, minutes per action, vibe lines, request chances, budget caps, the size and quality lines and the reaction table (multipliers, tips) |
| `localization/translations.csv` | Request lines. Specific requests are put together from parts: one sentence, the number words, a phrase per colour (`red {0}`) and each flower's plural, the last two in the form that follows five or more |

## Open points

- **Story characters' art:** each has a fixed placeholder look for now. Children (Ellie, Finn) and pairs (Albert &
  Edith, Ellie & her mum) need art the placeholder parts don't have; until then a child is the same figure, and a
  pair is shown as whoever speaks. Only Ellie's story is in the game so far.

- **Numbers:** the request mix, budget caps, check lines and tips are first guesses, to tune by playing.
- **Specific requests** only ask for 5–9 stems: from five up Czech uses the same form for every flower and colour
  (*pět červených tulipánů*), so one translation per flower and one per colour fit any count without grammar code.
  Smaller counts would need more forms per flower and colour. `RequestRulesTest` fails if `game_data.tres` asks for
  counts outside 5–9.
- **Bubble size:** a request with a wish is two sentences; check by eye that the longest (a Czech specific request
  with a wrap wish) fits in the bubble without pushing it into the buttons.
- **Summary:** leftover flowers and journal entries (GAMEPLAY.md §6) aren't listed yet, and there's no upgrade shop
  (§7) between the summary and the next morning.
- **Close shop sign:** in Czech (*Zavřít obchod*) the sign is wider than the door; it stays centred on it and just fits
  on the 720-wide stage.
