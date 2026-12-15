# Petal — Gameplay Loop Design

> Status: draft v0.3 · Engine: Godot 4.7 (Mobile renderer) · Target: touch-first, also playable with mouse · Art: 2D, Ghibli-inspired

You run a small florist shop. Every day you grow flowers in your greenhouse and turn them into bouquets for the people of your little town. The money you earn buys upgrades, new seeds and themes. There's no way to lose and no end goal: the game is meant to be played at your own pace, as long as you like.

---

## 1. Design Pillars

1. **Chill, always.** There are no running costs, no debt and no game over. Nothing in the greenhouse runs on a timer, and you can close the shop whenever you like.
2. **Plan ahead, sell today.** Flowers take days to grow but wilt one day after harvest. The fun is matching what you grow to who walks in.
3. **Creative bouquets, readable scoring.** Players get to express themselves, and the game always explains why a customer was happy or not.
4. **Collect and decorate, not chase numbers.** Long-term motivation comes from unlocking flowers, filling a flower journal and making the shop your own. There are no ratings or scores.

---

## 1.1 Art Direction

**2D, inspired by Studio Ghibli's look** (our own original art, not copied characters or scenes):

- Soft hand-painted backgrounds with watercolour textures and visible brush strokes.
- Warm, natural light: morning sun in the greenhouse, golden late-afternoon light in the shop, a cosy lamp-lit evening for the summary.
- Lush, detailed plants against simple, clean character shapes with gentle expressions.
- Small living details: dust in sunbeams, leaves swaying, a cat asleep on the windowsill, steam from a teacup on the desk.
- A palette of muted greens, creams and sky blues, with the flowers as the brightest, most saturated things on screen so the bouquets stand out.
- Customers are illustrated townsfolk drawn from a mix-and-match set of parts (faces, hair, clothes) so customers look varied.
- Money is shown as a gold coin icon next to the amount, never with a currency symbol. (`$` figures in this doc are just shorthand for coins.)

---

## 2. Main Menu

| Button | Behaviour |
|---|---|
| **Play** | Opens a save-slot screen with 3 slots. An empty slot starts a new game; a filled slot shows the day and the money (gold coin + amount), and can be continued or deleted. |
| **Settings** | Language

The shop is always called **Petal**. A new game goes straight into a short tutorial day (see §10).

An empty slot is a dashed outline reading **+ New game**. A filled slot is a card: the day on a small chalkboard, the
money, when it was last played (*Last played 14 December, 18:05*) and a round green play button, the only part of the
card that continues the game. A round button with a red bin on the card's corner deletes it, asking first (*Delete this
game?*). A save that can't be read (damaged, or from another version of the game) shows as an empty slot, and starting
a new game there writes over it.

**Saving:** the game autosaves at the **start of each day** (after the upgrade shop). Quitting mid-day sends you back to that morning,
so Back from the greenhouse or the shop asks first (*Leave for the menu? Today's progress will be lost.*).
Until the upgrade shop exists, the autosave happens as soon as the shop closes.

---

## 3. The Daily Loop

```
 ┌──────────────┐   ┌──────────────┐   ┌──────────────┐   ┌──────────────┐
 │  1. MORNING  │──▶│  2. SHOP     │──▶│  3. EVENING  │──▶│ 4. UPGRADES  │──┐
 │  Greenhouse  │   │  Customers   │   │  Closing &   │   │  Spend money │  │
 │  (untimed)   │   │  (clock runs)│   │  day summary │   │              │  │
 └──────────────┘   └──────────────┘   └──────────────┘   └──────────────┘  │
		▲                                                                    │
		└───────────────────────────── next day ─────────────────────────────┘
```

**Why players won't just skip days:** there's no punishment for it. A day with the shop closed is simply a day with no income, so waiting a week for an orchid means missing a week of earnings. On top of that, advance orders (§8) come with a day they're needed by, so it pays to keep the shop open.

---

## 4. Phase 1 — Morning: The Greenhouse

The greenhouse is a grid of **plots**, drawn as round pots (start: 6 plots, 2×3). No time limit; go through the **Open shop** door when you're done. How the screen looks and is used is in [GREENHOUSE.md](GREENHOUSE.md).

### 4.1 Plot states

```
EMPTY ──plant──▶ SEEDLING ──(days)──▶ GROWING ──(days)──▶ READY ──harvest──▶ EMPTY
					│                     │                   │
					└──── not watered ────┘                   └── not harvested for 2 days ──▶ WITHERED
							   │
							   ▼
							 DEAD
```

- **Not watered:** a SEEDLING or GROWING plant that isn't watered in the morning **dies** that night. The seed and any Bloom chance it had are lost.
- **Not harvested:** a READY plant can be harvested on the day it ripens or the day after. If it's still not picked after 2 days it **withers**, yields nothing, and its Bloom chance is lost.
- DEAD and WITHERED plots must be **cleared** before you can plant there again.
- Water dries overnight. Fertilizer works overnight on the plant in the plot at that moment, then it's used up. A plant keeps what the fertilizer gave it (see Fertilize below).

### 4.2 Actions

| Action | Cost | Effect |
|---|---|---|
| **Plant** | Seed price (varies) | Pick a seed from your seed stock and plant it in an empty plot. Planting doesn't water it, but a seed planted into soil that's already wet that day counts as watered, and one planted into fertilized soil gets the fertilizer that night. |
| **Water** | Free | Any plot, once a day. Every SEEDLING or GROWING plant must be watered **each morning**, or it dies; watering anything else just wets the soil until night. |
| **Fertilize** | Fertilizer item (bought) | Any plot, once a day: **Growth** (−1 day to maturity each day it's used; a plant due to ripen tomorrow still just ripens tomorrow) or **Bloom** (a chance of +1 quality tier at harvest. Each use is its own try with chance *p*, so after *n* uses the chance is 1 − (1 − *p*)ⁿ: it rises with every use but never reaches 100%. *p* = 0.4, set as `BloomStarChance` in the game data). It does nothing right away: it works **overnight**, on whatever plant is in the plot then, and is used up. So fertilizing and then clearing or harvesting the plot helps only a seed planted there the same day, and fertilizer in a plot left empty is wasted. Days taken off and Bloom's chance stay with the plant; Bloom's chance is lost if the plant is cleared, dies or withers. |
| **Harvest** | Free | Moves **3–6 stems** (random) into today's inventory and empties the plot. |
| **Clear** | Free | Removes a dead, withered or unwanted plant. |

### 4.3 Garden supplies

A small cabinet in the greenhouse, called **Garden supplies** (*Kůlna* in Czech), sells seeds and fertilizer on two tabs, **Seeds** and **Fertilizers**. It always stocks **every seed you've unlocked**, in any amount, at fixed prices. For flowers that come in several colours, you **pick the colour** when buying (e.g. *Tulip seeds — red*). Each colour is a separate seed item in your stock. There's no random rotation, so you can plan exactly what to grow. Both fertilizers cost $5 each (placeholder).

### 4.4 Flowers

Each flower has:

- **Colours:** the colours this flower comes in, chosen from red, pink, white, yellow, orange, purple, blue and green. Some flowers have only one colour (daisy, sunflower, lavender); others have several (tulip, rose).
- **Grow time:** in days
- **Base value:** what one stem is worth in a bouquet
- **Tags:** the meanings and moods customers ask for, e.g. `romantic`, `cheerful`, `sympathy`, `elegant`, `wild`, `celebration`
- **Quality:** stars, decided at harvest by care: ★ to start, +1 for harvesting on the day it ripens rather than the day after, +1 by chance with Bloom fertilizer (rolled at harvest, see §4.2). Upgrades like Rich soil (§7) add more. There's no upper limit

Every harvest gives **3–6 stems** at random, whatever the flower (balancing decision to confirm once the shop exists; set in `data/game_data.tres`).

Starter catalogue (examples to balance later):

| Flower | Colours | Grow | Seed $ | Base $ | Tags | How to unlock |
|---|---|---|---|---|---|---|
| Daisy | white | 1 | 2 | 2 | cheerful, wild | start |
| Tulip | red, pink, yellow, purple | 2 | 4 | 4 | cheerful, romantic | start |
| Carnation | red, pink, white | 2 | 4 | 4 | celebration, sympathy | start |
| Fern / greenery | green | 1 | 1 | 1 | filler (fits everything) | start |
| Sunflower | yellow | 3 | 6 | 10 | cheerful, celebration | Seed catalog: Garden |
| Rose | red, pink, white | 3 | 8 | 9 | romantic, elegant | Seed catalog: Garden |
| Dahlia | red, pink, white, yellow, orange | 3 | 7 | 8 | cheerful, celebration | Seed catalog: Garden |
| Lily | white, orange, pink | 3 | 9 | 10 | sympathy, elegant | Seed catalog: Classic |
| Lavender | purple | 2 | 5 | 4 | calm, wild | Seed catalog: Wildflower |
| Peony | pink, white | 4 | 14 | 16 | romantic, celebration | Seed catalog: Classic |
| Orchid | purple, white | 5 | 25 | 35 | elegant, rare | Heater upgrade |
| Blue Rose | blue | 6 | 40 | 60 | romantic, rare | Heater + completing the Exotic journal set (§8) |

### 4.5 Inventory rule

Harvested stems go into **today's inventory** and wilt at closing. Seeds and fertilizer keep indefinitely. The trade-off: harvest only what you expect to sell, and leave the rest on the plant for tomorrow (READY plants wither after 2 days). The **cold display fridge** upgrade (§7) is the one exception.

---

## 5. Phase 2 — The Shop

Pressing **Open shop** moves you to the shop scene: a front desk, the customer standing behind it, and your flower bucket (inventory) beside it. How the screen looks and is used is in [SHOP.md](SHOP.md).

### 5.1 Shop clock

- The shop is open **9:00–17:00**.
- The clock **only moves on actions:** a customer arriving takes 30 min, a finished bouquet 60 min), a decline 10 min. Nothing ticks while you think.
- **Close shop** is always available. Closing early is fine when your inventory is empty.

### 5.2 Customer arrival

One customer at a time comes up to the desk. The customers spawn indefinitely, until the shop closes. Customers are randomly generated townsfolk. Each has:

- **Request:** what they want (see below)
- **Budget:** a rough figure the player can see as one, two or three gold coins
- **A favourite decoration:** half of customers secretly love one decoration (§5.6)

### 5.3 Request types

| Type | Share | Example | How it fits |
|---|---|---|---|
| **Vibe** | most (~70%) | "My grandma just got out of hospital.", "Something wild, like a meadow." | More than half the flower stems have one of the line's tags (`cheerful`, `wild`…). |
| **Specific** | ~15% | "Six red tulips, please." | At least the stems asked for are there (5–7 of one flower in one colour); other stems don't matter. |
| **Surprise** | ~15% | "Surprise me!" | Anything fits. Tips are doubled. |

Customers mostly want a feeling rather than a shopping list, so vibes are the usual request from the very first day.
Customers only ever ask for flowers you've unlocked, and a vibe only if an unlocked flower suits it; most of the time
(75%) they ask for something today's inventory can make. Greenery (`filler`, e.g. fern) is never asked for and never
counts against a request. Vibe lines and all the numbers are in `data/game_data.tres`.

Half of customers add a **wish** for a particular wrap (any but the free brown paper) or decoration after
their request: "Something wild, like a meadow. Newspaper, if you can." / "Six red tulips, please. Ribbon,
if you can." A bouquet without the wished-for wrap or decoration doesn't fit the request (§5.6). Unlike the secret
favourite decoration (§5.6), a wish is said out loud.

### 5.4 Accept or decline

- **Accept** → bouquet crafting (§5.5).
- **Decline** → the customer leaves politely. The only cost is 10 minutes of shop time.

### 5.5 Bouquet crafting

A crafting screen with three steps. You can go back to any step before handing it over. How the screen looks and is used is in [CRAFTING.md](CRAFTING.md).

1. **Wrap:** paper or cellophane (free basic brown paper; nicer wraps cost $ and add style).
2. **Flowers:** drag as many stems as you like from the bucket (inventory) onto the bouquet. They stay where you drop them, and dragging one off puts it back.
3. **Decorations:** ribbon, card, glitter, lace and so on, dragged onto the bouquet and placed freely, as many as you like. Each one costs a little money, which adds to the bouquet's value. Some customers love certain decorations ("Little card! How lovely!").

Wraps and decorations are paid for as soon as you choose or place them and refunded if you take them off or close the workbench; ones you can't afford are greyed out. Then **Hand over**: the stems are used up.

### 5.6 Reaction & payment

The customer checks three things, each a plain yes or no:

| Check | Passes when |
|---|---|
| **Fits the request** | The flowers suit the request (§5.3) and any wish is met. |
| **Big enough** | The bouquet's value is at least 75% of the budget cap. |
| **Good quality** | The stems average at least ★★. |

Each check passed lifts the reaction one step from 😕, and so does the customer's **favourite decoration** if the bouquet has it:

| Steps | Reaction | Multiplier | Tip |
|---|---|---|---|
| 3 or more | 😍 | ×1.1 | 20% of the capped value |
| 2 | 😊 | ×1.0 | — |
| 1 | 😐 | ×0.8 | — |
| 0 | 😕 | ×0.6 | — |

**Bouquet value** = each stem's base value (+25% per star above the first) + what was paid for the wrap and
decorations. **Budget cap** = 15, 30 or 50 for one, two or three coins. Stars and extras help twice over: they make
the bouquet worth more and help it count as big enough.

**Payment** = `min(bouquet value, budget cap) × multiplier + tip`, at least 1. A Surprise doubles the tip.

Even a poor bouquet still earns something, because a bad result shouldn't feel like a punishment. The customer always
says **one line of feedback**, so players learn the system: about their favourite decoration if it's there and they're
at least 😊 ("Ribbon! How lovely!"); otherwise about a wish that wasn't met ("Something's missing…"); otherwise about the
first check that failed ("That's not quite what I asked for…", "It's a little small…", "Some of these look a bit
tired."), or else "It's just what I wanted!".

---

## 6. Phase 3 — Evening: Closing & Day Summary

When the clock reaches closing time or the player presses **Close shop**:

1. Unused stems wilt and are thrown out (or go into the compost bin if you have one, §7). The summary lists them gently as "Leftover flowers", with no money value attached.
2. A short **day summary card** shows: customers served, money earned, and new journal entries.

Money can never go below zero: there are no bills, so the worst case is a day with less income.

---

## 7. Phase 4 — Upgrade Shop

Opens after the summary. It has four tabs, and every upgrade is a one-time purchase unless marked *tiered*.

**🏪 Shop**

| Upgrade | Effect |
|---|---|
| Premium wrap supplier | Unlocks better wraps and decorations |
| Shop bell | Shows the next customer's request type before they reach the desk |
| Cold display fridge (tiered) | Keeps up to 3 / 6 / 10 stems for **one extra day** |
| Order board | Customers can place bigger orders **days in advance** (§8) |

**🌱 Greenhouse**

| Upgrade | Effect |
|---|---|
| Extra plots (tiered) | +2 plots per tier |
| Sprinkler (tiered) | Waters a row automatically each morning |
| Rich soil | +1 base quality to all plots |
| Heater | Lets you grow `rare` flowers |
| Compost bin | Wilted stems at closing become fertilizer |

**📖 Seed catalogs**

| Catalog | Unlocks |
|---|---|
| Garden | Sunflower, Rose |
| Classic | Lily, Peony |
| Wildflower | Lavender, Cornflower, Poppy, Cosmos |
| Exotic (needs Heater) | Orchid, Protea, Bird of Paradise |

**🎨 Themes** (cosmetic, with a small optional flavour bonus)

| Theme | Look | Bonus |
|---|---|---|
| Cottage | Wood, warm light | Default |
| Parisian | Pastel, wrought iron | Elegant customers tip a bit more |
| Botanical | Jungle green | Wild requests appear more often |
| Modern | White, concrete | Specific requests appear more often |

Themes can be swapped for free once bought.

---

## 8. Long-Term Play

The game has no ending, so long-term motivation comes from **unlocking, collecting and decorating**, not from a score.

### 8.1 Advance orders (with the Order board upgrade)

Each morning there's a chance of a note pinned to the order board: *"Wedding in 4 days, I'll need 10 white roses."* These orders pay well and give players a reason to plant rare or slow flowers on purpose. If you miss the day, there's no penalty; the note just says "No worries, we found something else!" and you miss the bonus.

### 8.2 Flower journal

Every flower, colour variant and quality level you harvest gets a page in the journal, along with a hand-painted pressed-flower illustration and a short fact about its meaning. Completing a set of pages (e.g. all Classic flowers) gives a reward: a decoration, a theme piece or, for the Exotic set, Blue Rose seeds.

### 8.3 Bouquet album

You can save **favourite bouquets** to a photo album, and pin a few of them as framed pictures on the shop wall.

---

## 9. Economy Sanity Check (early game)

- Starting money: **$100**, plus a starter pack of 6 daisy, 2 red tulip, 2 yellow tulip and 2 fern seeds.
- Typical early bouquet: 5–7 stems ≈ $15–30. About 4 customers a day ≈ **$80/day**, minus a few $ for seeds.
- Every harvest now gives 3–6 stems whatever the flower (§4.4), so slow, expensive flowers yield far more than first planned. Rebalance these numbers once the shop exists.
- First catalog or upgrade (~$100–200) should be affordable within 2–3 days, so the early game has quick, frequent rewards.
- Later upgrades cost more ($500–2000) to stretch progression over weeks of play.
- Rare flowers pay off best through advance orders and the `rare` vibe ("Do you have anything rare?"), so growing them is a planned project rather than a gamble.

All numbers are placeholders. Keep them in a data file (e.g. `flowers.json` / Godot `Resource`s) so balancing doesn't touch code.

---

## 10. Tutorial Day (Day 0)

1. The greenhouse has one READY row of daisies and tulips. The game teaches harvest → water → plant.
2. The shop has 3 scripted customers: one Specific, one Vibe, and one Surprise you're meant to decline, to show that declining is fine.
3. A short day, then the summary.
4. The upgrade shop is shown with one cheap upgrade affordable.

---

## 11. Parked Ideas (not in the first version)

- **Personalities:** customers who care about different things (*Romantic*, *Practical*, *Collector*), changing which checks matter to them (§5.6) and hinted at by what they say.
- **Partial requests:** "Something with tulips, mostly yellow": a named flower plus a colour mood.
- **Weighted satisfaction:** a 0–100 score from weighted, partly-met parts (fit, size, quality) plus a small bonus for each decoration, instead of yes/no checks. Finer-grained, but players couldn't tell why a bouquet scored what it did.
- **Colour harmony:** scoring whether the bouquet's colours go together, as another check (§5.6).

- **Regulars:** named townsfolk with small storylines who come back over many days and give gifts.
- **Seasons:** a 28-day cycle that changes seed specials, holiday requests (Valentine's, Mother's Day) and seasonal themes.
