# Las Cartas de Lucas — Unity port spec (portrait mobile)

Implementation spec for an agent porting the Angular web game to **Unity**, for a **phone held vertically (portrait)**. The source of truth is the code in `angular-app/`, not the stale README and not the current "How to play?" modal.

Audience: kids (the original idea is Lucas's, a child under 10). Rules must be readable on one screen. Languages: **Spanish (default)** and **English**. One player versus an AI. No accounts, no multiplayer, no in-match purchases. Glory is a score, not a shop currency.

Player-facing strings stay in Spanish and English in sections 12 and 15. Everything else in this file is English so a porting agent can follow it.

---

## 1. What to implement and what to ignore

### Implement (current game)

- Flow: Menu → Select (deck + shop) → Battle → Result → next match or retry.
- A series is won with **10 match wins**. A loss or a draw **does not advance** the series: the same match is replayed against the **same rival deck, in the same order**.
- Shop of 6 offers. **Taking a card costs no coins.** Coins only **refresh** the shop (cost 5) and are partly refunded when a deck slot is **removed**.
- Combat is **simultaneous, by row**: both cards in the row strike at once, using HP from before either hit. Double K.O. is allowed.
- Six elemental types and the multiplier ×1.25 / ×1 / ×0.8.
- Stacking the same card in one slot (up to 4 copies) with stars and HP/ATK bonuses.
- Rival difficulty (easy / normal / hard) that only changes the rival's refresh budget.
- Catalog of **60 cards** in `angular-app/src/app/core/data/cards.json`.
- Portrait UI: two card columns (player on the left, rival on the right), controls at the bottom, safe area.

### Do not port (dead code or outdated docs)

| Idea in the README or the old UI | What the code actually does |
| --- | --- |
| The series is lost after 3 losses | No longer true. `seriesWinsR` is kept for old sessions and eliminates nothing. The series is won only at 10 wins. |
| Fibonacci coin bonus 1, 2, 3, 5, 8, 13 | Not in `applyCoinsAfterGame`. Real economy is section 6. |
| Shop refresh costs 1 coin | It costs **5** (`SHOP_REFRESH_COST`). |
| Cards have a cost and are bought | There is no `cost` field. Adding a card to the deck is free. |
| Abilities (crit, pierce, armor, shield, burn, stun, life steal, execute, revive) | The current engine is "types and HP/ATK only". `resolveStrike` only emits type damage. `sumAttackerHealFromStrikeDetail` always returns 0. `combat-log.format.ts` still knows those line kinds, but combat never emits them. **Do not implement them** unless a future version asks for them. |
| `dropRate` and `rarity` weight the shop | The shop rolls by **level** (`shopLevelWeightsFromPartida`). `dropRate` is unused. |
| The `class` field (archer, tank, …) changes combat | Flavor / art only. It does not affect damage or the AI. |
| Combat zoom ×0.75 / ×1 / ×2.5 | `COMBAT_ZOOM_SCALE` exists, but the battle screen **does not apply it**. The stage only shrinks to fit. The menu stores level 1/2/3 without changing size. |
| `fight` / `fightLine` (alternating turns, cards removed from a queue) | Legacy. The real match uses `applySimultaneousExchange` plus rows. |
| A loss bar with × marks | The current bar shows wins from 0 to 10 only. |

The web menu's "How to play?" modal still describes 3 losses, the Fibonacci bonus, a 1-coin refresh, and abilities. **Do not copy that text.** Use section 15.

---

## 2. Screens and flow

Four screens. On the web they are routes `/menu`, `/select`, `/battle`, `/result`.

```
Menu
  PLAY            → reset the series and open Select
  How to play?    → modal
  ES / EN

Select
  Back            → reset the series and return to Menu
  To battle!      → Battle (only if at least 1 card is filled)

Battle
  ends by itself  → Result
  (there is no surrender button)

Result
  if the series is not over:
      win        → "Next match"  → Select (new rival)
      loss/draw  → "Try again"   → Select (same rival, same order)
  if there are 10 wins → "New series" → reset and open Select
  always           → "Back to menu" (resets the series)
```

Guards:

- Battle opens only if both player and rival have at least 1 instantiated card.
- Result opens only if the snapshot of the match that just ended exists.

When Select opens and the shop is empty, build the pool (first entry, or a page refresh).

Recommended mobile persistence (on the web this is `sessionStorage` key `lucas-cards.game-session`, lost when the tab closes):

- Save the series in progress (deck, shop, coins, wins, locked rival deck, battle in progress) so it survives the app being killed.
- Preferences separately (web `localStorage`): language `lucasCardLang`, audio enabled/volume, battle speed.

`initSeries` zeroes the match and gives **30 coins** to both player and rival.

---

## 3. Portrait mobile layout

Lock **portrait**. The web game is already a narrow centered column, not a horizontal board.

Composition reference (logical units, not device pixels):

- Content column: **440 px** on Select, **480 px** on Battle, centered. Web stage cap: 820 px. On a phone it uses the usable width.
- Respect the safe area (notch and gesture bar): padding on top and bottom.
- Cards are **landscape 4:3** (wider than tall), stacked vertically.
- Fonts: **Cinzel** (titles, buttons, assault plaque) and **Inter** (body).
- App background: `#0b1226`. Text: `#eaf0ff`. Gold: `#f5c451` / `#e8a72b`. Player blue: `#3b82f6`. Rival red: `#ef4444`.

### Menu

Full-screen background `menu/menu-bg.webp`. Logo `menu/menu-logo.png`. Tagline, PLAY button, "How to play?", language ES | EN. Centered, docked toward the bottom of the stage.

### Select (top to bottom, vertical scroll)

1. **Series bar** pinned at the top: 0 ——— green bar ——— 10. Wins only. Width = `wins / 10`.
2. Three-column header: "Round N" pill | title | coin pill.
3. **My cards** panel: hands icon, counter `filled/max`, grid.
   - 3 columns when the visible slots are 1–3, 5, or 6.
   - 4 columns when there are exactly 4 (one row).
   - Empty slot is numbered ("Empty"). Drag reorders. Tapping a card **removes it** (every copy in that slot).
4. **Shop** panel: tent icon, Refresh button `−5` plus a coin. Grid **3×2** (6 offers). A tap takes the card (free) and clears that cell. An empty cell stays a placeholder until the next refresh. An offer whose card is already in the deck and can still be stacked is highlighted.
5. Footer: "Back" and "To battle!" (disabled at 0 cards). Under that: "Guide: types" and audio.

### Battle (no scroll; it must fit)

Top to bottom:

1. Gold plaque: **ASSAULT N**.
2. Stage as a horizontal row:
   - **Left column = player** (blue veil). Index 0 at the top.
   - **VS** medal in the center.
   - **Right column = rival** (red veil). Index 0 at the top.
3. If one side has fewer cards, pad the bottom with empty holes so rows line up.
4. Bottom bar: audio, pause/play, **Resolve the rest**, menu (hamburger).

The stage scales down (`scale ≤ 1`) if the columns do not fit between the plaque and the buttons. Do not crop cards.

Battle menu (a panel over the background, not a new screen):

- Speed ×1 ×2 ×3 ×5.
- Zoom 1 / 2 / 3 (on the web this is stored and does not change size; in Unity omit it, or use it only if it does not break the vertical fit).
- Scrollable combat log.

Battle card: 4:3 frame, ATK bar, HP bar `current/max`. A dead card **stays in its row, greyed out**. The column is not compacted, and death does not advance the row index.

One assault, both sides together:

1. Attack pose on the cards that are striking.
2. Hit pose, floating `−damage` (`super` style on advantage, `weak` style on disadvantage) and, if a heal ever exists, green `+heal`.
3. Back to idle. The number stays for a while **without blocking** the next assault.

Active card: the front-row card, or, once a strike has picked another target, the cards that are striking or being hit.

### Result

Emoji, title, embedded series bar, collapsible "Battle details" panel (subtitle, series note, stats, log button). Actions as in section 2.

Result emojis: win 🏆, loss ↩, draw 🤝.

---

## 4. Data model

### Catalog card (`cards.json`)

| Field | Use |
| --- | --- |
| `id` | Stable. Example `c1_01`. |
| `name` | Display name. May not match the art filename. |
| `type` | `fire` `nature` `water` `light` `physical` `lightning`. |
| `class` | Flavor: `archer` `assassin` `beast` `cleric` `mage` `summoner` `tank` `warrior`. Does not affect rules. |
| `level` | 1–5. Shop curve, and the rival fallback budget. |
| `rarity` | `common` `uncommon` `rare` `epic` `legendary`. One-to-one with level. Does not weight the shop. |
| `dropRate` | 0.6 / 0.5 / 0.4 / 0.3 / 0.2 by rarity. **Unused.** |
| `atk`, `hp` | Catalog integers. |
| `art` | Legacy emoji. Skip it when a PNG exists. |
| `art_url` | Filename, e.g. `c1_01-aria.png`. |

### Deck slot

- Filled: `{ uid, id, copies }` with `copies` from 1 to 4.
- Empty: `{ uid, empty: true }`. Keeps its position when the card is removed and when the deck is reordered.
- Between matches, only filled slots are saved: `{ id, copies }`.

### Battle card

A catalog copy plus:

- `hp` / `atk` already including the star bonus.
- `currentHp`, `alive` (`currentHp > 0`).
- Unique instance `uid`.
- `stackCopies`, `stackStars` (0–3).
- `catalogHp`, `catalogAtk` (values before the bonus, for the breakdown).

### Series state to persist

- `seriesWinsP`: player wins. The series ends at **≥ 10**.
- `gamesInSeries`: matches **won** (increases only on a win). The displayed match is `gamesInSeries + 1`.
- `seriesPartidaOutcomes`: only a win is recorded. Loss and draw are not appended.
- `coinsForPlayer`, `coinsForRival`: balance that enters the next Select screen.
- `playerCoinsStart`: balance for this Select screen (refreshes and refunds move this number). When battle starts, refresh spend is subtracted. That value is the carry used by the coin formula.
- `rivalCoinsStart` and `rivalDifficultyThisPartida`: rolled when Select opens.
- `shopOfferSlots`: 6 cells `{ slotUid, card | null }`.
- `shopRefreshCoinsSpent`.
- `deckSlots`.
- `lastPartidaDeckSlots`: the player's deck at the moment battle is pressed. Rebuilt when returning to Select.
- `lockedRivalDeck`: if not empty, the rematch uses **this list in this order**. Cleared only when the player wins.
- `playerTrophy`, `rivalTrophy`: glory accumulated in the series.
- Battle in progress: decks with HP, `fightRow`, `round`, `speed`, `paused`, log.

---

## 5. Series, slots, and stacking

Constants:

- `SERIES_PARTIDA_WINS_TO_CLINCH = 10`
- `MAX_DECK = 6`
- `MIN_DECK = 1`
- `MAX_COPIES_PER_DECK_SLOT_STACK = 4`
- `INITIAL_PLAYER_COINS = 30`
- `MIN_BASE_COINS_PER_PARTIDA = 10`

Max slots (player **and** rival), for match number `p = gamesInSeries + 1`:

```
slots = min(6, 3 + floor((p - 1) / 2))
```

| Match | Slots |
| --- | --- |
| 1–2 | 3 |
| 3–4 | 4 |
| 5–6 | 5 |
| 7 and later | 6 |

Because a loss or a draw does not increase `gamesInSeries`, deck size **does not grow** until that match is won.

Battle can start with between 1 and `slots` filled cards. Empty slots do not count.

### Stars

`stackStatsFromCopies(copies, baseHp, baseAtk)`. Round down (`floor`). If the bonus stat does not exceed the base, add +1.

| Copies | Stars | HP | ATK |
| --- | --- | --- | --- |
| 1 | 0 | base | base |
| 2 | 1 | floor(base × 1.3) | base |
| 3 | 2 | floor(base × 1.5) | floor(base × 1.5) |
| 4 | 3 | floor(base × 1.7) | floor(base × 1.7) |

Example: 40 HP and 22 ATK → 2 copies = 52 HP / 22 ATK (1★); 3 copies = 60 / 33 (2★); 4 copies = 68 / 37 (3★).

### Add from a shop cell

1. The card must still be in that cell.
2. If a slot with the same `id` already has fewer than 4 copies, **add 1 copy to that slot** (the first one found) and clear the cell.
3. Otherwise fill the first empty slot (keep its `uid` and its place).
4. If there is no empty slot and `filled + empty < max`, append a new slot.
5. If it does not fit, play the denial sound and do nothing.

Reorder (drag) moves filled and empty slots. Top-to-bottom on Select is top-to-bottom in the battle column (index 0 = top = first row).

### Remove a slot

Remove every copy, leave the slot empty at the same index, and **refund coins** into `playerCoinsStart`:

| Copies | Refund |
| --- | --- |
| 1 | 1 |
| 2 | 2 |
| 3 | 4 |
| 4 or more | 8 |

The refund does not reroll rival difficulty. It does increase the refresh balance and the carry into the next reward.

---

## 6. Economy

Cards are not paid for. `selectShopCoinsLeft = max(0, playerCoinsStart - shopRefreshCoinsSpent)`.

Refresh: if the balance is at least **5**, add 5 to the spent counter and generate 6 new offers. Otherwise the button is disabled.

On "To battle!":

```
playerCoinsStart = max(0, playerCoinsStart - shopRefreshCoinsSpent)
shopRefreshCoinsSpent = 0
```

That already-discounted `playerCoinsStart` is the carry.

### Rival roll (when Select opens)

`u` uniform in [0, 1):

| Condition | Difficulty | Delta |
| --- | --- | --- |
| u < 0.30 | easy (30%) | −20 |
| u < 0.90 | normal (60%) | −5 |
| else | hard (10%) | +30 |

```
rivalCoinsStart = max(10, playerCoinsStart_when_select_opened + delta)
```

The rival budget uses the coins **when Select opens**, before the player's refreshes. Difficulty has strings ("Fácil" / "Easy", "Normal", "Difícil" / "Hard") but **the current UI does not show them**. They only change how many times the AI can refresh.

### Coins when the match ends

`cost = 5`, `grantBase = 15` (3 × cost).

| Result | Player | Rival |
| --- | --- | --- |
| Draw | carry + 15 | rival carry + 15 |
| Player wins | carry + 20 | rival carry + 25 |
| Rival wins | carry + 25 | rival carry + 20 |

Then neither side goes below **10**.

The loser gets more refresh coins (+10 extra) than the winner (+5 extra), on top of the base 15. The loser can change the deck more on the retry.

### Glory (a trophy, never spent)

Each side always adds `GLORY_PARTICIPATE = 1`, plus:

| Result | Player | Rival |
| --- | --- | --- |
| Player wins | +5 (total 6) | +2 (total 3) |
| Rival wins | +2 (total 3) | +5 (total 6) |
| Draw | +3 (total 4) | +3 (total 4) |

If this match brings the player to 10 wins, the player also gets **+8** (`GLORY_SERIES_BONUS`). The rival does not.

Glory accumulates inside the series and returns to 0 on reset.

---

## 7. Shop

`SHOP_OFFER_COUNT = 6`. At most **3** offers with the same `id` at once (`SHOP_MAX_SAME_CARD`).

Level weights `[L1, L2, L3, L4, L5]` for match `p`:

| Matches | L1 | L2 | L3 | L4 | L5 |
| --- | --- | --- | --- | --- | --- |
| 1–3 | 0.60 | 0.30 | 0.10 | 0 | 0 |
| 4–6 | 0.30 | 0.40 | 0.20 | 0.10 | 0 |
| 7–9 | 0.05 | 0.10 | 0.25 | 0.40 | 0.20 |
| 10+ | 0 | 0 | 0.20 | 0.30 | 0.50 |

Per offer:

1. Roll `u` and walk the cumulative weights. The first level whose cumulative sum exceeds `u` is the level (1–5). A zero-weight band is skipped. If nothing matches, use the highest level with weight > 0.
2. Pool = cards of that level that have not yet appeared 3 times in this grid. Pick one uniformly at random.
3. Up to 60 tries. If the pool is empty, any catalog card under 3 appearances; if that is also empty, any card.

The same card may appear in several cells (up to 3). Taking one cell does not remove the other copies in the grid.

---

## 8. Rival AI

If `lockedRivalDeck` has at least 1 card, **do not simulate**: instantiate that list in that order (rematch).

Otherwise `simulateRivalDeckSelection`:

- Same rules as the player: level-weighted shop, free cards, stack up to 4, this match's slot cap, refresh at 5 coins against `rivalCoinsStart`.
- While there are offers it can add, pick one at random and take it.
- Once it has as many slots as the maximum, it continues only if it can **stack** (offers whose id is already in the deck). If no stack is possible, it stops taking.
- If it cannot take and it still has ≥ 5 coins, it refreshes and continues.
- Safety cap: 200 steps.
- If it ends with 0 cards, fallback `pickRivalDeckBase`: shuffle the catalog and add cards whose **level** still fits in the budget (here level acts as a cost), up to this match's slot count. If that fails, the cheapest card that fits, or the first catalog card.
- Then `padDeckToSlotCount`: if slots are missing, fill up to the max with random cards not already in the deck (if unique cards run out, repeats are allowed). **The rival always enters with a full deck.** The player may bring fewer cards.

Then, only the **first** time (not on a rematch), reorder the column against the player's deck (`orderColumnAgainstOpponent`):

1. If the rival has 0 or 1 card, or the player has no cards, leave the order as it is.
2. Rows to cover = `min(rival length, player length)`.
3. Sort those player rows by threat `atk * hp`, descending.
4. For each threatening row, pull from the remaining rival cards the one with the highest `matchupScore` and assign it to that row.
5. Leftover cards are appended at the end (they do not cover a threat).

```
damage(attacker, defender) = max(1, ceil(atk * typeMultiplier))
matchupScore(self, foe) = damage(self, foe) / max(1, foe.hp)
                        - damage(foe, self) / max(1, self.hp)
```

The rival uses stats **already boosted** by stars, because the reorder happens after instantiation.

Score ties: keep the first index that reaches the maximum (not random).

---

## 9. Combat

### Types

Two triangles. Attacker advantage: **×1.25**. If the defender has advantage over the attacker: **×0.8**. Otherwise: **×1**.

```
fire      > nature
nature    > water
water     > fire

light     > physical
physical  > lightning
lightning > light
```

No advantage against the same type, and no advantage across triangles (fire vs light = ×1).

```
damage = max(1, ceil(atk * multiplier))
nextHp = max(0, previousHp - damage)
```

UI label: `mult >= 1.25` → `super`; `mult <= 0.8` → `weak`; otherwise → `normal`.

### Simultaneous strike

Both damage numbers are computed from HP **before** either hit is applied. Then both are subtracted. A double K.O. is normal when each one kills the other.

There is no turn order, no crit, and no healing.

### Match loop

`fightRow` starts at 0. `round` starts at 1. Cap `MAX_DUEL_ASALTOS = 600`: going past it is a **draw**.

A card with `currentHp <= 0` still occupies its index. The column is not compacted.

```
while the match is running:
    if neither side has a living card → draw and stop
    if only the player has a living card → player win and stop
    if only the rival has a living card → rival win and stop
    if round > 600 → draw and stop

    row = first living row from fightRow (below)
    if none → stop with the winner of the decks

    wait pace(600)
    resolve the fight on that row
    if there is already a winner → stop

    fightRow = (row + 1) modulo max(playerLength, rivalLength)
    round += 1
    wait pace(350)
```

**First living row** (`firstLivingRow`): from `start`, wrapping around, the first row where the player or the rival (whichever exists at that index) has `currentHp > 0`.

**Row fight:**

- If both sides are alive on that row → they hit each other.
- If only the player is alive on that row → they hit the **nearest** living rival by index. Distance = `|index - row|`. A distance tie: pick one at random among the tied indexes.
- If only the rival is alive → the same, against the nearest living player.
- If the missing side has no living card at all → the other side wins.

The nearest target may be a different row. During the hit, the UI highlights those two cards, not necessarily the cards that share a row.

### Timing (base ms, divided by speed)

| Moment | Base ms | At ×1 | At ×2 | At ×10 ("Resolve the rest") |
| --- | --- | --- | --- | --- |
| Before the hit | 600 | 0.60 s | 0.30 s | 0.06 s |
| Attack pose, then impact sounds play and HP is applied | 280 | 0.28 s | 0.14 s | 0.028 s |
| Hit pose | 420 | 0.42 s | 0.21 s | 0.042 s |
| If someone dies, "is down" line | 480 | 0.48 s | 0.24 s | 0.048 s |
| Between assaults | 350 | 0.35 s | 0.175 s | 0.035 s |

The damage number stays for `2000 / speed` ms (×2 → 1 s, ×10 → 0.2 s) and **does not block** the next hit. Pause freezes that clock.

Startup: the loop begins 900 ms after entering battle. When it ends, wait 600 ms and open the result.

Speed:

- Menu: ×1, ×2, ×3, ×5. Default **×2**. Picking one turns off fast-forward.
- Pause: speed 0. The loop waits in 80 ms steps. Resume returns to the saved manual speed.
- "Resolve the rest": `speed = 10` until **this** match ends. It is not saved as a preference. The next match uses the previous menu speed (×2 if the player never changed it).

Saved preferences: manual speed (1/2/3/5), and fast-forward must not stay stuck when the app reopens.

### Sound per hit

- Damage to the rival > 0 → `hit-enemy`.
- Damage to the player > 0 → `hit-player`.
- Heal > 0 → `heal` (never happens today).
- Both die → `death-double`.
- Only one dies → `death-single`.
- Only the rival dies → also `round-win`.
- Only the player dies → also `round-lose`.
- Match end: win `match-win`, loss `match-lose`. Draw: neither of those two.

### Result and progression

`stayed = (winner != player)`. Loss and draw are `stayed`.

- If stayed: `gamesInSeries` does not increase, `seriesWinsP` does not increase, **`lockedRivalDeck` is not cleared**.
- If the player wins: `gamesInSeries += 1`, `seriesWinsP += 1`, the outcome is recorded, `lockedRivalDeck` is cleared.
- The series is complete when `seriesWinsP >= 10` (on the match that reaches 10).

Snapshot stats:

- Living player cards / player deck size (`alive`, i.e. `currentHp > 0` at the moment the match closes).
- Damage dealt = sum of `(hp - currentHp)` on the rival deck. `hp` is the max already including stars.
- Damage taken = the same sum on the player's deck.

Result copy is built in `GameStateService.showResult`:

- Win: "¡Ganaste la partida!" / "You won the match!". Subtitle: your cards took the round, plus glory.
- Loss: "Perdiste la batalla. Vuelve a intentar." / "You stay on this battle". Subtitle: the rival keeps the same cards, in the same order.
- Draw: "Empate en la partida" / "Match draw". Same frozen-rival-deck message. A draw does not advance.

---

## 10. Catalog (60 cards)

12 per level. 10 of each type (2 of each type at each level). Rarity equals level.

Catalog stat ranges (no stars):

| Level | Rarity | ATK | HP | dropRate (unused) |
| --- | --- | --- | --- | --- |
| 1 | common | 10–22 | 40–60 | 0.6 |
| 2 | uncommon | 20–30 | 60–80 | 0.5 |
| 3 | rare | 30–40 | 80–100 | 0.4 |
| 4 | epic | 40–58 | 110–130 | 0.3 |
| 5 | legendary | 60–80 | 140–160 | 0.2 |

The **display name** comes from `name`. The PNG comes from `art_url`. On four cards they disagree (the file is an older name). Use the JSON, not the filename, for the label.

| id | Name | Type | Class | Lv | ATK | HP | Art |
| --- | --- | --- | --- | --- | --- | --- | --- |
| c1_01 | Aria | nature | archer | 1 | 22 | 40 | c1_01-aria.png |
| c1_02 | Nila | water | mage | 1 | 18 | 50 | c1_02-nila.png |
| c1_03 | Vex | fire | assassin | 1 | 22 | 40 | c1_03-vex.png |
| c1_04 | Fend | lightning | warrior | 1 | 18 | 50 | c1_04-fend.png |
| c1_05 | Brasa | fire | mage | 1 | 18 | 50 | c1_05-brasa.png |
| c1_06 | Grok | physical | warrior | 1 | 18 | 50 | c1_06-grok.png |
| c1_07 | Tun | physical | tank | 1 | 10 | 60 | c1_07-tun.png |
| c1_08 | Liria | light | cleric | 1 | 18 | 50 | c1_08-liria.png |
| c1_09 | Chispa | lightning | summoner | 1 | 10 | 60 | c1_09-chispa.png |
| c1_10 | Roldan | light | tank | 1 | 10 | 60 | c1_10-roldan.png |
| c1_11 | Lobo | nature | beast | 1 | 22 | 40 | c1_11-lobo.png |
| c1_12 | Nutria | water | beast | 1 | 18 | 50 | c1_12-nutria.png |
| c2_01 | Corteza | nature | tank | 2 | 20 | 80 | c2_01-corteza.png |
| c2_02 | Pinza | water | warrior | 2 | 25 | 70 | c2_02-pinza.png |
| c2_03 | Humo | lightning | mage | 2 | 20 | 80 | c2_03-humo.png |
| c2_04 | Dorn | fire | archer | 2 | 30 | 60 | c2_04-dorn.png |
| c2_05 | Bram | fire | beast | 2 | 25 | 70 | c2_05-bram.png |
| c2_06 | Caparazon | physical | tank | 2 | 20 | 80 | c2_06-caparazon.png |
| c2_07 | Plata | physical | warrior | 2 | 25 | 70 | c2_07-plata.png |
| c2_08 | Paz | light | cleric | 2 | 30 | 60 | c2_08-paz.png |
| c2_09 | Volt | lightning | assassin | 2 | 30 | 60 | c2_09-volt.png |
| c2_10 | Lucio | light | mage | 2 | 25 | 70 | c2_10-lucio.png |
| c2_11 | Tejon | nature | beast | 2 | 25 | 70 | c2_11-tejon.png |
| c2_12 | Perla | water | summoner | 2 | 25 | 70 | c2_12-perla.png |
| c3_01 | Selva | nature | mage | 3 | 35 | 90 | c3_01-selva.png |
| c3_02 | Marea | water | warrior | 3 | 35 | 90 | c3_02-marea.png |
| c3_03 | Zor | fire | summoner | 3 | 35 | 90 | c3_03-zor.png |
| c3_04 | Brisa | light | archer | 3 | 40 | 80 | c3_04-brisa.png |
| c3_05 | Candela | fire | warrior | 3 | 40 | 80 | c3_05-candela.png |
| c3_06 | Monte | physical | tank | 3 | 30 | 100 | c3_06-monte.png |
| c3_07 | Yunque | physical | tank | 3 | 30 | 100 | c3_07-yunque.png |
| c3_08 | Lila | light | cleric | 3 | 35 | 90 | c3_08-lila.png |
| c3_09 | Trueno | lightning | mage | 3 | 30 | 100 | c3_09-trueno.png |
| c3_10 | Alba | lightning | assassin | 3 | 40 | 80 | c3_10-alba.png |
| c3_11 | Liana | nature | beast | 3 | 35 | 90 | c3_11-liana.png |
| c3_12 | Ola | water | beast | 3 | 35 | 90 | c3_12-verdin.png |
| c4_01 | Yara | nature | tank | 4 | 40 | 130 | c4_01-yara.png |
| c4_02 | Chispao | lightning | beast | 4 | 50 | 120 | c4_02-chispao.png |
| c4_03 | Lava | fire | mage | 4 | 50 | 120 | c4_03-lava.png |
| c4_04 | Airela | water | archer | 4 | 58 | 110 | c4_04-airela.png |
| c4_05 | Minos | fire | warrior | 4 | 50 | 120 | c4_05-minos.png |
| c4_06 | Armo | physical | tank | 4 | 40 | 130 | c4_06-armo.png |
| c4_07 | Hierro | physical | warrior | 4 | 50 | 120 | c4_07-hierro.png |
| c4_08 | Fauno | light | cleric | 4 | 58 | 110 | c4_08-fauno.png |
| c4_09 | Voltio | lightning | assassin | 4 | 58 | 110 | c4_09-voltio.png |
| c4_10 | Aurio | light | mage | 4 | 50 | 120 | c4_10-aurio.png |
| c4_11 | Raiz | nature | summoner | 4 | 50 | 120 | c4_11-raiz.png |
| c4_12 | Bruma | water | beast | 4 | 40 | 130 | c4_12-azulon.png |
| c5_01 | Sabio | nature | mage | 5 | 70 | 150 | c5_01-sabio.png |
| c5_02 | Oceano | water | beast | 5 | 80 | 140 | c5_02-brasal.png |
| c5_03 | Ascua | fire | summoner | 5 | 70 | 150 | c5_03-boreas.png |
| c5_04 | Cefiro | lightning | archer | 5 | 80 | 140 | c5_04-cefiro.png |
| c5_05 | Toro | fire | warrior | 5 | 70 | 150 | c5_05-toro.png |
| c5_06 | Mamut | physical | tank | 5 | 60 | 160 | c5_06-mamut.png |
| c5_07 | Oro | physical | tank | 5 | 60 | 160 | c5_07-oro.png |
| c5_08 | Flami | light | cleric | 5 | 70 | 150 | c5_08-flami.png |
| c5_09 | Fulgor | lightning | assassin | 5 | 80 | 140 | c5_09-fulgor.png |
| c5_10 | Solari | light | mage | 5 | 70 | 150 | c5_10-solari.png |
| c5_11 | Cedro | nature | beast | 5 | 70 | 150 | c5_11-cedro.png |
| c5_12 | Kraken | water | warrior | 5 | 60 | 160 | c5_12-kraken.png |

Type guide copy (use these strings as-is):

| Type | ES | EN |
| --- | --- | --- |
| fire | Daño ×1,25 vs Naturaleza. Débil en defensa vs Agua. | ×1.25 damage vs Nature. Weak on defense vs Water. |
| water | Daño ×1,25 vs Fuego. Débil en defensa vs Naturaleza. | ×1.25 damage vs Fire. Weak on defense vs Nature. |
| nature | Daño ×1,25 vs Agua. Débil en defensa vs Fuego. | ×1.25 damage vs Water. Weak on defense vs Fire. |
| light | Daño ×1,25 vs Físico. Débil en defensa vs Rayo. | ×1.25 damage vs Physical. Weak on defense vs Lightning. |
| physical | Daño ×1,25 vs Rayo. Débil en defensa vs Luz. | ×1.25 damage vs Lightning. Weak on defense vs Light. |
| lightning | Daño ×1,25 vs Luz. Débil en defensa vs Físico. | ×1.25 damage vs Light. Weak on defense vs Physical. |

Type names: Fuego/Fire, Agua/Water, Naturaleza/Nature, Luz/Light, Físico/Physical, Rayo/Lightning.

Classes (only if shown; the card UI does not show them): archer Arquera, mage Mago, assassin Asesino, warrior Guerrero, tank Tanque, cleric Clérigo, summoner Invocador, beast Bestia. Per-character visual notes live in `angular-app/src/app/core/data/cards-ai.json` (ES/EN name, species, silhouette, color, art prompt). Not required for the rules.

---

## 11. Art and audio to reuse

Root: `angular-app/public/`.

### Card

- In-game thumb (300×225): `cards-art-h/sm/sm_{art_url}` → example `cards-art-h/sm/sm_c1_01-aria.png`.
- Large, for a magnifier or popover: `cards-art-h/lg/{art_url}` (no `lg_` prefix).
- 4:3 frame with a transparent center, 1600×1200, one per level: `cards-art-h/border/border-1.png` … `border-5.png`.
- Art sits **inside** the frame, inset about 5.4% top and bottom and 3.9% on the sides (`--card-art-inset-*` in `lucas-cards.scss`).
- Stats magnifier (Select only): `cards-art/border/lupa.png`. Tapping it opens a popover with ATK and HP; if there is a bonus, show the base struck through and the boosted value.
- Gold stars at the top left, one per star (0 to 3). Draw none at 0.

### Bars (battle)

Sprites in `cards_ui/`. HP fill is green if the percent is **> 60**, yellow if **≥ 30**, red if **< 30**.

| Piece | File | Native px |
| --- | --- | --- |
| HP icon | `hp_bar_icon.png` | 44×40 |
| HP background (tile) | `hp_bar_bg.png` | height 40, tile 10 |
| HP cap | `hp_bar_cap.png` | 9×40 |
| HP fill | `hp_bar_green.png`, `hp_bar_yellow.png`, `hp_bar_red.png` | tile width 1, height 40 |
| ATK icon | `atk_bar.png` | 44×40 |
| ATK background | `atk_bar_bg.png` | tile 4×40 |
| ATK cap | `atk_bar_cap.png` | 20×40 |

On Select, no illustrated bars: ⚔️ + ATK and ❤️ + HP (the HP shown is already boosted).

### Backgrounds and chrome

- Menu: `menu/menu-bg.webp`, `menu/menu-logo.png`.
- Battle: `bg/bg_battle01.jpg`, cover.
- Select and Result: a landscape painted in CSS (no dedicated shop JPG). Night gradient `#0b1226` with a veil. The darkened battle background is fine to reuse.
- Shop: `shop/icon-hands.png`, `shop/icon-tent.png`.
- Coin: a gold CSS circle, no sprite.

### Type color (if the frame is not enough)

Fire orange `#fb923c → #9a3412`. Water cyan `#22d3ee → #0e7490`. Nature lime `#84cc16 → #3f6212`. Light amber `#fde68a → #b45309`. Physical steel `#94a3b8 → #1e293b`. Lightning yellow `#fbbf24 → #ca8a04`.

Art direction (from `cards-ai.json`, so art is not regenerated wrong): heroic fantasy, 4:3 card, one large subject, readable at 64 px, no text and no frame inside the PNG. Type color lives in the aura; it does not tint skin or metal. Physical, nature, and water = steel icon family; fire, lightning, and light = rune family. Those runes are **not** drawn on top of the current art.

### Audio

Prefer **mp3**. Default master volume **0.25**. Ambient music at **0.32 × master**.

| Moment | File | Cue volume (× master) |
| --- | --- | --- |
| Select music, loop | `sounds/songs/mixkit-banjo-man-in-africa-822.mp3` | 0.32 |
| Battle music, loop | `sounds/loops/SLP_Glitch_Beat_BPM100_18.mp3` | 0.32 |
| Invalid tap | `sounds/shopping/denial.mp3` | 0.42 |
| Card taken | `sounds/shopping/shop-pick.mp3` | 0.38 |
| Hit on the rival | `sounds/battle/hit-enemy.mp3` | 0.62 |
| Hit on the player | `sounds/battle/hit-player.mp3` | 0.62 |
| Heal | `sounds/battle/heal.mp3` | 0.55 |
| One death | `sounds/battle/death-single.mp3` | 0.65 |
| Double death | `sounds/battle/death-double.mp3` | 0.65 |
| The row's rival dies | `sounds/battle/round-win.mp3` | 0.58 |
| Your row card dies | `sounds/battle/round-lose.mp3` | 0.58 |
| You win the match | `sounds/battle/match-win.mp3` | 0.62 |
| You lose the match | `sounds/battle/match-lose.mp3` | 0.62 |

On mobile, audio starts on the first tap. Mute and a volume slider live on a floating button (Select and Battle).

---

## 12. UI strings

Keys live in `i18n.service.ts`. Spanish is the default.

| Key | ES | EN |
| --- | --- | --- |
| menuTagline | Elige tu mazo. Enfrenta al rival. | Choose your deck. Face your rival. |
| menuPlay | JUGAR | PLAY |
| menuHow | ¿Cómo se juega? | How to play? |
| menuUnderstood | ¡Entendido! | Got it |
| selectRound | Ronda | Round |
| selectMyCards | Mis cartas | My cards |
| selectDeckHint | Toca tu carta para eliminar | Tap your card to remove |
| selectShopHint | Toca para comprar | Tap to buy |
| selectShop | Tienda | Shop |
| selectRefresh | Refrescar | Refresh |
| selectEmpty | Vacío | Empty |
| selectBack | Volver | Back |
| selectBattle | ¡A la batalla! | To battle! |
| selectGlossaryBtn | Guía: tipos | Guide: types |
| battleAssault | Asalto | Assault |
| battleMyCards | Mis cartas | My cards |
| battleRivalCards | Cartas del rival | Rival's cards |
| battleResolveRest | Resolver resto | Resolve the rest |
| battlePause / battlePlay | Pausa / Play | Pause / Play |
| battleSpeed | Velocidad | Speed |
| battleZoom | Zoom | Zoom |
| battleLog | Registro | Battle log |
| result, next after a win | Siguiente partida | Next match |
| result, no advance | Reintentar | Try again |
| result, series won | Nueva serie | On the web this button stays Spanish: "Nueva serie" |
| result, menu | Volver al menú | On the web this button stays Spanish |
| log, card down | ha caído | is down |
| log effectiveness | ¡Ef.! / Déb. | super / weak |

One assault log line per direction: `ATK {atk} × type {mult} (super|weak|neutral) → {damage}` and `HP: {before} → {after}`. Spanish labels for the same line: `× tipo`, `súper|débil|neutro`, and `PV:`.

---

## 13. Code map (when the spec needs to be checked)

| Rule | File |
| --- | --- |
| Economy, shop, stars, glory, slots | `angular-app/src/app/core/engine/game-rules.ts` |
| Damage, types, rows, rival order | `angular-app/src/app/core/engine/combat.engine.ts` |
| Rival shop simulation | `angular-app/src/app/core/engine/rival-deck-selection.ts` |
| Screen flow, battle loop, rewards | `angular-app/src/app/core/services/game-state.service.ts` |
| Playable catalog | `angular-app/src/app/core/data/cards.json` |
| Art briefs | `angular-app/src/app/core/data/cards-ai.json` |
| Strings | `angular-app/src/app/core/services/i18n.service.ts`, `core/i18n/card-reference.ts` |
| Battle layout | `features/battle/battle.page.html`, `battle.page.scss` |
| Select layout | `features/select/select.page.html`, `select.page.scss` |
| Oracle tests | `combat.engine.spec.ts`, `rival-deck-selection.spec.ts`, `rival-difficulty.spec.ts` |

Useful oracles when porting the math:

- Advantage fire → nature: ATK 10 → damage 13 (ceil(12.5)), HP 20 → 7.
- Disadvantage: ATK 10 × 0.8 = 8.
- Minimum damage is 1 even if ATK were 0.
- `nearestLivingIndex` breaks a tie at random between the two rows at the same distance.
- `firstLivingRow` skips empty rows and wraps to the top.
- Difficulty: thresholds 0.30 and 0.90; budget never goes below 10.

---

## 14. Suggested Unity architecture

Portrait lock, reference aspect **9:16**, Canvas Scaler scale-with-screen-size, reference about 1080×1920, match width. Use the device safe area.

Scenes, or one Scene with panels: `Menu`, `Select`, `Battle`, `Result`.

Keep rules **out of MonoBehaviours**, in plain C#, so they can be tested without Play Mode:

- `CardCatalog` loaded from the JSON (or ScriptableObjects generated 1:1).
- `GameRules` with the constants and functions from sections 5–7, copied without "improvements".
- `Combat` with `ResolveStrike`, `SimultaneousExchange`, `FirstLivingRow`, `NearestLiving`, `OrderColumnAgainstOpponent`.
- `RivalShopSimulator`.
- `MatchSession`, the equivalent of `GameState`: series, coins, decks, battle, result snapshot.
- `BattlePresenter` only animates. HP changes when the presenter reaches the impact frame, using the same waits scaled by speed. At ×10, poses may be skipped and numbers applied immediately, but the **numeric result** must match ×1 (the only randomness in damage is the RNG for tied nearest targets; the damage number itself is deterministic).

Do not recreate Angular, signals, or the HTML log. A plain-text log per assault is enough.

Seed: on the web every roll uses `Math.random()`. In Unity, one `System.Random` per match is fine. No seed is saved.

Input: touch. Hover is not required. Buttons at least ~44 pt. Drag to reorder the deck; a short tap removes the card (on the web, clicks within 220 ms after a drag are ignored so releasing a drag does not delete the card).

---

## 15. Correct "How to play?" copy

Use this, not the current web modal. Default language is Spanish; ship both.

**English**

1. **Series.** You win with **10 match wins**. If you lose or draw, **you replay that same match**: the rival keeps the same cards, in the same order. You may change yours. The bar at the top counts wins only, from 0 to 10.
2. **Deck.** You start with **3 slots**. Every 2 wins you gain one slot, up to **6**. You can fight with at least 1 card. Tap a shop offer to take it (it costs no coins). Tap one of your cards to remove it and get some coins back. Drag to change order: the top card fights first.
3. **Stars.** The same card in one slot stacks up to 4. 2 copies: 1 star, +30% HP. 3 copies: 2 stars, +50% HP and ATK. 4 copies: 3 stars, +70% HP and ATK.
4. **Coins.** They **refresh the shop** (cost 5). When the match ends you receive coins for the next one. The loser receives a bit more, so they can change the deck.
5. **Types.** Fire beats Nature, Nature beats Water, Water beats Fire. Light beats Physical, Physical beats Lightning, Lightning beats Light. Advantage: the hit deals ×1.25. Disadvantage: ×0.8.
6. **Battle.** Each assault, both cards hit **at the same time**. At 0 HP the card stays grey in its place. If your side of a row is empty, that card looks for the nearest living rival, and the other way around. Whoever leaves the other side with no living cards wins. If the last cards fall together, it is a draw.

**Spanish**

1. **Serie.** Ganas con **10 victorias**. Si pierdes o empatas, **repites esa misma partida**: el rival conserva las mismas cartas, en el mismo orden. Tú puedes cambiar las tuyas. La barra de arriba cuenta solo victorias, de 0 a 10.
2. **Mazo.** Empiezas con **3 huecos**. Cada 2 victorias ganas un hueco, hasta **6**. Puedes luchar con al menos 1 carta. Toca una oferta de la tienda para tomarla (no cuesta monedas). Toca una carta tuya para quitarla y recuperar algunas monedas. Arrastra para cambiar el orden: arriba pelea primero.
3. **Estrellas.** La misma carta en un hueco se apila hasta 4. 2 copias: 1 estrella, +30 % de vida. 3 copias: 2 estrellas, +50 % de vida y de ataque. 4 copias: 3 estrellas, +70 % de vida y de ataque.
4. **Monedas.** Sirven para **refrescar la tienda** (5). Al cerrar la partida recibes monedas para la siguiente. Quien pierde recibe un poco más, para poder cambiar el mazo.
5. **Tipos.** Fuego gana a Naturaleza, Naturaleza a Agua, Agua a Fuego. Luz gana a Físico, Físico a Rayo, Rayo a Luz. Ventaja: el golpe hace ×1,25. Desventaja: ×0,8.
6. **Batalla.** En cada asalto las dos cartas se golpean **a la vez**. A 0 de vida, la carta se queda gris en su sitio. Si una fila está vacía de tu lado, tu carta de esa fila busca al rival vivo más cercano, y al revés. Gana quien deje al otro sin cartas vivas. Si caen las últimas a la vez, es empate.

---

## 16. Acceptance checks

Verify on a phone, in portrait, with the safe area:

1. Menu → PLAY opens round 1 with 30 coins, 3 slots, a shop of 6 level 1–3 cards, and a 0/10 bar.
2. Taking cards does not lower coins. Refresh lowers them by 5. Below 5 coins the button does nothing. Removing a 1-copy slot refunds 1.
3. Stacking 2/3/4 copies shows 1/2/3 stars and the HP/ATK from the table in section 5.
4. A slot cannot exceed 4 copies, and the deck cannot exceed this match's slot cap. At 0 cards, "To battle!" is disabled.
5. The left column order is the deck order, index 0 at the top. The right column is the rival.
6. An advantage assault deals `ceil(atk * 1.25)` and a disadvantage assault deals `ceil(atk * 0.8)`, minimum 1, and both HP values drop at the same moment.
7. A card at 0 stays grey in its row. The next living row continues. A side alone on a row hits the nearest living card.
8. A win advances the round, clears the locked rival, adds 1 to the bar, and pays coins from the table in section 6.
9. A loss or a draw does not move the bar or the round number. On retry, the rival has the same cards in the same order even if the player changes theirs.
10. At 10 wins the series ends, and "New series" returns to 30 coins and 0 wins.
11. ×1, ×2, ×5, and "Resolve the rest" change duration, not the winner (same seed and same decks).
12. Pause freezes animation and numbers. ES/EN changes labels. Audio can be muted.
13. On a narrow phone (360×640 logical, and one with a notch) the 6 shop cards, both battle columns, and the bottom buttons are visible and not hidden under the system bar.

Do not add abilities, a purchase cost, a loss at 3, or per-turn energy. That would change the game being ported.
