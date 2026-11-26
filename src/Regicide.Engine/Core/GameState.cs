using System;
using System.Collections.Generic;
using Regicide.Engine.Models;

using Regicide.Engine.Constants;

namespace Regicide.Engine.Core;

public class GameState {
    public Deck Tavern = new();
    public Deck TurnDiscard = new();
    public Deck Discard = new();
    public Deck Castle = new();
    public int Gold = GameConstants.InitialGold;
    public List<Card> PlayerHand = [];
    public Boss ActiveBoss = null!;

    public bool IsGameOver { get; private set; } = false;
    public bool IsVictory { get; private set; } = false;

    // Maximum total value of a same-value combo. Can be raised by future upgrades.
    public int ComboLimit { get; private set; } = GameConstants.BaseComboLimit;

    public void IncreaseComboLimit(int amount) {
        if (amount < 0) throw new ArgumentException("Combo limit increase cannot be negative.");
        ComboLimit += amount;
    }

    public void NewGame() {
        // Generate tavern deck
        for (int i = 1; i <= 10; i++) {
            Tavern.AddToBottom([
                new(Suit.Hearts, i),
                new(Suit.Diamonds, i),
                new(Suit.Clovers, i),
                new(Suit.Spades, i)
            ]);
        }
        Tavern.Shuffle();

        // Generate castle deck
        for (int i = 11; i <= 13; i++) {
            Castle.AddToBottom([
                new(Suit.Hearts, i),
                new(Suit.Diamonds, i),
                new(Suit.Clovers, i),
                new(Suit.Spades, i)
            ]);
        }
        Castle.CastleShuffle();

        // Draw initial hand
        PlayerHand = Tavern.Draw(GameConstants.InitialHandSize);

        // Spawn boss
        SpawnBoss();
    }

    public int PlayCards(List<Card> cards) {
        string? error = ValidatePlay(cards);
        if (error != null) throw new ArgumentException(error);

        // Calculate total value and suits
        int totalValue = cards.Sum(card => card.AttackValue());
        List<Suit> totalSuits = cards.Select(card => card.Suit).Distinct().ToList();

        // Remove cards from player hand and add to temporary turn discard
        PlayerHand.RemoveAll(card => cards.Contains(card));
        TurnDiscard.AddToBottom(cards);

        // Do damage
        int damageDealt = ActiveBoss.DamageHealth(totalValue, totalSuits.Contains(Suit.Clovers));

        // Apply shielding
        if (totalSuits.Contains(Suit.Spades)) ActiveBoss.ReduceAttack(totalValue);

        // Resolve remaining suits
        if (totalSuits.Contains(Suit.Hearts) && ActiveBoss.Suit != Suit.Hearts) RefreshTavern(totalValue);
        if (totalSuits.Contains(Suit.Diamonds) && ActiveBoss.Suit != Suit.Diamonds) DrawTavern(Math.Min(totalValue, 8 - PlayerHand.Count));

        // Check for boss defeat
        if (ActiveBoss.CurrentHealth <= 0) {
            ResolveDefeatedBoss();
            return 0;
        }

        return ActiveBoss.CurrentAttack;
    }

    // Returns null if the selection is a legal play, otherwise a description of why it is not.
    public string? ValidatePlay(List<Card> cards) {
        string? selectionError = ValidateSelection(cards);
        if (selectionError != null) return selectionError;

        // Single card is always legal
        if (cards.Count == 1) return null;

        // Animal companion: an ace may be paired with exactly one other card (of any value)
        bool hasAces = cards.Any(card => card.Value == 1);
        if (hasAces && cards.Count == 2) return null;

        // Otherwise, all cards must share the same value
        if (cards.Select(card => card.Value).Distinct().Count() > 1) {
            return hasAces
                ? "An Ace can only be paired with one other card."
                : "Combo cards must all share the same value.";
        }

        // Same-value combos must not exceed the combo limit
        int totalValue = cards.Sum(card => card.AttackValue());
        if (totalValue > ComboLimit) return $"Combo total of {totalValue} exceeds the combo limit of {ComboLimit}.";

        return null;
    }

    public bool IsValidMove(List<Card> cards) => ValidatePlay(cards) == null;

    // Total value available in hand to absorb boss retaliation
    public int HandDiscardValue() => PlayerHand.Sum(card => card.AttackValue());

    public bool CanSurvive(int damage) => HandDiscardValue() >= damage;

    // Returns null if the selection may be discarded to absorb the given damage, otherwise a reason.
    public string? ValidateDiscard(List<Card> cards, int damage) {
        string? selectionError = ValidateSelection(cards);
        if (selectionError != null) return selectionError;

        int totalValue = cards.Sum(card => card.AttackValue());
        if (totalValue < damage) return $"Discarded value of {totalValue} is not enough to absorb {damage} damage.";

        return null;
    }

    public void DiscardCards(List<Card> cards, int damage) {
        string? error = ValidateDiscard(cards, damage);
        if (error != null) throw new ArgumentException(error);

        PlayerHand.RemoveAll(card => cards.Contains(card));
        Discard.AddToBottom(cards);
    }

    // Shared checks: selection is non-empty, has no repeated cards, and every card is in hand
    private string? ValidateSelection(List<Card> cards) {
        if (cards.Count == 0) return "No cards selected.";

        List<string> duplicates = cards.GroupBy(card => card).Where(group => group.Count() > 1).Select(group => group.Key.DisplayName).ToList();
        if (duplicates.Count > 0) return $"Each card can only be selected once: {string.Join(", ", duplicates)}.";

        List<string> missing = cards.Where(card => !PlayerHand.Contains(card)).Select(card => card.DisplayName).ToList();
        if (missing.Count == 1) return $"{missing[0]} is not in your hand.";
        if (missing.Count > 1) return $"{string.Join(", ", missing)} are not in your hand.";

        return null;
    }

    public void RemoveCardsFromHand(List<Card> cards) {
        PlayerHand.RemoveAll(card => cards.Contains(card));
    }

    private void RefreshTavern(int count) {
        Discard.Shuffle();
        Tavern.AddToBottom(Discard.Draw(Math.Min(count, Discard.Count)));
        Discard.Sort();
    }

    private void DrawTavern(int count) {
        if (Tavern.Count == 0) return;
        PlayerHand.AddRange(Tavern.Draw(Math.Min(count, Tavern.Count)));
    }

    private void ResolveDefeatedBoss() {
        // Resolve used cards
        Discard.AddToBottom(TurnDiscard.Draw(TurnDiscard.Count));

        // Resolve boss card
        if (ActiveBoss.CurrentHealth == 0) Tavern.AddToTop(ActiveBoss.Card);
        else Discard.AddToTop(ActiveBoss.Card);

        SpawnBoss();
    }

    private void SpawnBoss() {
        if (Castle.Count == 0) {
            IsGameOver = true;
            IsVictory = true;
            return;
        }

        ActiveBoss = new Boss(Castle.Draw(1)[0]);
    }

    public void LoseGame() {
        IsGameOver = true;
        IsVictory = false;
    }
}