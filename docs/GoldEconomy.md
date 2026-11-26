# Gold Economy Specification

This file defines how gold is earned and spent, based on the list in [README.md](../README.md).

## Turn gold calculation

1. Each play produces a `TurnSummary` holding that turn's base gold (E1–E5, E8–E10).
2. The turn multiplier (E6 or E7) is applied to the whole total, rounded down.
3. The result is added to `GoldStorage`. If the play defeated a boss and the Bank (U3) is owned, total gold is then multiplied by 1.25 (rounded down).

Buying from the shop never earns gold back.

## Earning gold

| # | Source | Rule |
|---|---|---|
| E1 | 10 per damage | The damage that actually lands, after Clover doubling, capped at the boss's remaining health (overkill earns nothing). |
| E2 | 10 per attack reduced | The real reduction: capped at the boss's current attack, and 0 against the Spade boss. |
| E3 | Kill | `GoldConstants.Kill` (currently 0), paid on every boss defeat. |
| E4 | 50 for a critical hit | A critical hit is an exact kill: boss health ends at exactly 0, and the boss card goes to the top of the Tavern. |
| E5 | 100 for reducing attack to 0 | Paid once per boss, on the play where its attack first reaches 0. |
| E6 | 1.5x for an ace combo | Applies when a play contains Aces alongside non-Ace cards. Multiplies all of that turn's gold. |
| E7 | Nx for an N-card set | N cards of the same value multiply the turn's gold by `1 + (N−1) × MultipleComboMultiplier` (= N). A single card is ×1. |

**Combo multiplier.** Split the play into its non-Ace and Ace cards.
- If there are any non-Ace cards: multiplier = (E7 for the non-Ace count) × (1.5 if any Aces are present).
  - `7♠ A♥` → ×1 × 1.5 = ×1.5
  - `5♠ 5♥ A♦ A♣` (S7) → ×2 × 1.5 = ×3
  - `9♠ A♥ A♦ A♣` (S7) → ×1 × 1.5 = ×1.5
- If every card is an Ace: E7 on the Ace count (`A♠ A♥` → ×2).
- The Finisher (S9) is always ×1.
| E8 | Time bonus | Paid on a boss defeat, based on how many plays were made against that boss: 1 play = 50, 2 = 25, 3 = 10, 4 = 5, 5 or more = 0. Shop purchases are not plays. A Finisher (S9) counts as a play. |
| E9 | 5 per card refreshed | The number of cards Hearts actually moves from the discard pile to the Tavern. |
| E10 | 5 per card drawn | The number of cards Diamonds actually draws. |

## Single-use shop items

Buy these at the "Your Move" prompt, before playing. You can't buy them during the discard step. A "next X" item can't be bought again while one is still waiting to be used.

Boss immunity only matters for items that use suit powers. S4 and S5 respect it. S9 bypasses it, and S8 is the immunity cancel.

| # | Cost | Rule |
|---|---|---|
| S1 | 100 | **Draw a card.** Takes the top Tavern card. Not allowed if your hand is at max size or the Tavern is empty. |
| S2 | 1000 | **Refresh the discard pile.** Shuffles the whole discard pile onto the bottom of the Tavern. Not allowed if the discard pile is empty. |
| S3 | 500 | **Mulligan.** Not allowed if your hand holds a Diamond or is empty. Your hand goes to the bottom of the Tavern, then you draw the same number from the top. |
| S4 | 500 | **Next Diamond ignores the hand limit.** When the Diamond power triggers, you draw the full value, limited only by the source deck. It respects Diamond-boss immunity, and the effect stays until a Diamond draw actually draws at least one card. While your hand is over the limit, ordinary Diamond plays draw 0. |
| S5 | 500 | **Next Diamond draws from the discard pile.** When the Diamond power triggers, the discard pile is shuffled and the cards are drawn from it instead of the Tavern. It respects Diamond-boss immunity, and the effect stays until at least one card is drawn. Can be combined with S4; both are used up by the same draw. |
| S6 | 500 | **Face cards to the top.** Moves every J/Q/K in the Tavern to the top, keeping their current order. The discard pile is unaffected. Not allowed if the Tavern has no face cards. |
| S7 | 750 | **Next combo may exceed the combo limit.** For the next play: (a) `ComboLimit` is ignored, and (b) any number of Aces can be added to 1+ same-value cards (e.g. `9♠ A♥ A♦ A♣` is legal, total 12, and resolves all four suits unless one is blocked). Used up only by a play that is legal solely because of S7. |
| S8 | 2000 | **Cancel the boss's immunity.** For the rest of the current boss, its own suit's power works against it. Spades played earlier do not count retroactively. Not allowed if already active. |
| S9 | 10000 | **Finisher.** Your whole hand is played as one attack: total = sum of `AttackValue`, all four suit powers resolve, combo rules are ignored, and **all boss immunity is bypassed**. Diamonds draws after your hand has been emptied. Earns normal gold at ×1. Not allowed with an empty hand. |

### Opening hand check

At the start of the game, if the opening hand has no Diamond, an automatic mulligan (same steps as S3) runs before the player sees the cards. It costs nothing and repeats until the hand contains at least one Diamond.

## Permanent upgrades

| # | Cost | Rule |
|---|---|---|
| U1 | 250, 1000, 2500, 5000 | **+1 max hand size**, bought in order: 8 → 9 → 10 → 11 → 12. Raises the limit for Diamonds, S1 and S4. Does not draw a card right away. |
| U2 | 1000 | **Aces are worth 14 when played alone.** A single Ace counts as 14 for damage and every suit power. Ace combos and discard value are unchanged (Ace = 1). |
| U3 | 2500 | **Bank.** After each boss defeat, total gold × 1.25, rounded down. |

## Code changes

- **Engine**
  - Add `ShopConstants` (costs).
  - Add `PlayerUpgrades` (hand size level, Ace = 14, Bank) and `ActiveEffects` (S4, S5, S7, S8 flags).
  - Add a `Shop` with `string? CanBuy(item)` and `Buy(item)`.
- **GameState**
  - Use `GoldStorage` in place of the `Gold` field.
  - Add a `MaxHandSize` property in place of the hard-coded 8.
  - Count plays per boss (for E8).
  - `PlayCards` returns a `TurnSummary` (including retaliation).
  - Add `PlayFinisher()`.
  - Run the opening-hand Diamond check in `NewGame`.
- **Gold calculation**
  - `GoldRewardCalculator` covers E1–E10 and the multipliers.
  - The Bank (U3) applies in `ResolveDefeatedBoss`.
- **Terminal**
  - Show the real gold total on the board.
  - Add the `shop` and `buy <n>` commands, plus a gold breakdown after each play.
  - An empty hand only ends the game when S1 (Draw a card) can't be bought.
