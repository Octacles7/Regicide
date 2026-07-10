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

    public bool IsGameOver = false;
    public bool IsVictory = false;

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
        if (cards.Count == 0) throw new ArgumentException("No cards selected. Please select at least one card to play.");

        // Check that all cards are in hand
        CheckCardsInHand(cards);

        // Calculate total value and suits
        int totalValue = cards.Sum(card => card.AttackValue());
        List<Suit> totalSuits = cards.Select(card => card.Suit).Distinct().ToList();

        // Remove cards from player hand and add to temporary turn discard
        PlayerHand.RemoveAll(card => cards.Contains(card));
        TurnDiscard.AddToBottom(cards);

        // Do damage
        int damageDealt = ActiveBoss.DamageHealth(totalValue, totalSuits.Contains(Suit.Clovers));
        ActiveBoss.CurrentHealth -= totalSuits.Contains(Suit.Clovers) && ActiveBoss.Suit != Suit.Clovers ? 2 * totalValue : totalValue;

        // Apply shielding
        ActiveBoss.CurrentAttack -= Math.Min(totalSuits.Contains(Suit.Spades) && ActiveBoss.Suit != Suit.Spades ? totalValue : 0, ActiveBoss.CurrentAttack);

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

    private void CheckCardsInHand(List<Card> cards) {
        List<Card> missingCards = cards.Where(card => !PlayerHand.Contains(card)).ToList();
        if (missingCards.Count == 0) return;
        if (missingCards.Count == 1) throw new ArgumentException($"Invalid card: {missingCards[0].DisplayName} does not exist in hand.");
        throw new ArgumentException($"Invalid cards: {string.Join(", ", missingCards.Select(card => card.DisplayName))} do not exist in hand.");
    }

    public bool IsValidMove(List<Card> cards) {
        if (cards.Count == 0) return false;
        if (cards.Count == 1) return true;

        int value = 0;
        for (int i = 0; i < cards.Count; i++) {
            if (!PlayerHand.Contains(cards[i])) return false;
            if (cards[i].Value == 1) continue;
            if (value == 0) value = cards[i].Value;
            else if (value != cards[i].Value) return false;
        }
        return true;
    }

    public void RemoveCardsFromHand(List<Card> cards) {
        PlayerHand.RemoveAll(card => cards.Contains(card));
    }

    private void RefreshTavern(int count) {
        Discard.Shuffle();
        if (count >= Discard.Count) {
            Tavern.AddToBottom(Discard.Draw(Discard.Count));
            return;
        }
        Tavern.AddToBottom(Discard.Draw(count));
        Discard.Sort();
    }

    private void DrawTavern(int count) {
        if (Tavern.Count == 0) {
            return;
        }
        if (count >= Tavern.Count) {
            PlayerHand.AddRange(Tavern.Draw(Tavern.Count));
            return;
        }
        PlayerHand.AddRange(Tavern.Draw(count));
    }

    private void ResolveDefeatedBoss() {
        Discard.AddToBottom(TurnDiscard.Draw(TurnDiscard.Count));
        if (ActiveBoss.CurrentHealth == 0) {
            Tavern.AddToTop(ActiveBoss.Card);
        }
        else {
            Discard.AddToTop(ActiveBoss.Card);
        }
        if (Castle.Count == 0) {
            IsGameOver = true;
            IsVictory = true;
            return;
        }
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
}