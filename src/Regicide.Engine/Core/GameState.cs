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
    public List<Card> PlayerHand = [];
    public Boss ActiveBoss = null!;

    public GoldStorage GoldStorage { get; } = new();
    public PlayerUpgrades Upgrades { get; } = new();
    public ActiveEffects Effects { get; } = new();
    public Shop Shop { get; }

    public bool IsGameOver { get; private set; } = false;
    public bool IsVictory { get; private set; } = false;

    // Number of plays made against the current boss (used for the time bonus)
    public int PlaysAgainstBoss { get; private set; } = 0;

    public int MaxHandSize => GameConstants.InitialHandSize + Upgrades.HandSizeLevel;

    // Maximum total value of a same-value combo. Can be raised by future upgrades.
    public int ComboLimit { get; private set; } = GameConstants.BaseComboLimit;

    private readonly GoldRewardCalculator _goldCalculator = new();

    public GameState() {
        Shop = new Shop(this);
    }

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

        // Draw initial hand, guaranteeing at least one diamond
        PlayerHand = Tavern.Draw(GameConstants.InitialHandSize);
        EnsureOpeningDiamond();

        // Spawn boss
        SpawnBoss();
    }

    // Free automatic mulligan until the opening hand holds a diamond. Cycling the hand through the bottom of the
    // tavern visits every tavern card within a few iterations, so this always terminates; the cap is a safeguard.
    private void EnsureOpeningDiamond() {
        for (int attempt = 0; attempt < GameConstants.TotalCards; attempt++) {
            if (PlayerHand.Any(card => card.Suit == Suit.Diamonds)) return;
            Mulligan();
        }
    }

    public TurnSummary PlayCards(List<Card> cards) {
        string? error = ValidatePlay(cards);
        if (error != null) throw new ArgumentException(error);

        // Combo overflow is only consumed by a play that could not have been made without it
        if (Effects.ComboOverflow && ValidateCombo(cards, allowOverflow: false) != null) Effects.ComboOverflow = false;

        // Remove cards from player hand and add to temporary turn discard
        PlayerHand.RemoveAll(card => cards.Contains(card));
        TurnDiscard.AddToBottom(cards);

        List<Suit> suits = cards.Select(card => card.Suit).Distinct().ToList();
        return ResolveAttack(cards, PlayValue(cards), suits, bypassImmunity: false, _goldCalculator.ComboMultiplier(cards));
    }

    // Finisher: plays the entire hand as one attack, resolving every suit and bypassing boss immunity
    internal TurnSummary PlayFinisher() {
        List<Card> cards = [.. PlayerHand];
        PlayerHand.Clear();
        TurnDiscard.AddToBottom(cards);

        int totalValue = cards.Sum(card => card.AttackValue());
        return ResolveAttack(cards, totalValue, [.. Enum.GetValues<Suit>()], bypassImmunity: true, multiplier: 1.0, isFinisher: true);
    }

    private TurnSummary ResolveAttack(List<Card> cards, int value, List<Suit> suits, bool bypassImmunity, double multiplier, bool isFinisher = false) {
        PlaysAgainstBoss++;
        Boss boss = ActiveBoss;
        bool IsActive(Suit suit) => suits.Contains(suit) && (bypassImmunity || !IsImmune(suit));

        // Suit powers: hearts before diamonds, then shielding
        int refreshed = IsActive(Suit.Hearts) ? RefreshTavern(value) : 0;
        int drawn = IsActive(Suit.Diamonds) ? DrawWithDiamonds(value) : 0;

        int attackBefore = boss.CurrentAttack;
        int reduced = IsActive(Suit.Spades) ? boss.ReduceAttack(value) : 0;

        // Deal damage
        int damage = boss.DamageHealth(IsActive(Suit.Clovers) ? value * 2 : value);
        bool defeated = boss.CurrentHealth <= 0;

        TurnSummary summary = new() {
            TurnBoss = boss,
            PlayedCards = cards,
            IsFinisher = isFinisher,
            PlayValue = value,
            DamageDealt = damage,
            AttackReduced = reduced,
            CardsRefreshed = refreshed,
            CardsDrawn = drawn,
            BossDefeated = defeated,
            CriticalHit = boss.CurrentHealth == 0,
            AttackZeroed = attackBefore > 0 && boss.CurrentAttack == 0,
            TimeBonus = defeated ? _goldCalculator.TimeBonus(PlaysAgainstBoss) : 0,
            Multiplier = multiplier,
            Retaliation = defeated ? 0 : boss.CurrentAttack,
        };

        // Award gold
        int goldEarned = _goldCalculator.CalculateTurnGold(summary);
        GoldStorage.AddGold(goldEarned);

        int bankInterest = 0;
        if (defeated) {
            if (Upgrades.Bank) {
                bankInterest = _goldCalculator.BankInterest(GoldStorage.Gold);
                GoldStorage.AddGold(bankInterest);
            }
            ResolveDefeatedBoss();
        }

        return summary with {
            BaseGold = _goldCalculator.CalculateBaseGold(summary),
            GoldEarned = goldEarned,
            BankInterest = bankInterest,
        };
    }

    public bool IsImmune(Suit suit) => ActiveBoss.Suit == suit && !Effects.BossNullified;

    // Attack value of a play. A lone ace counts as 14 with the ace upgrade.
    public int PlayValue(List<Card> cards) {
        if (cards.Count == 1 && cards[0].IsAce && Upgrades.AceFourteen) return ShopConstants.UpgradedAceValue;
        return cards.Sum(card => card.AttackValue());
    }

    // Returns null if the selection is a legal play, otherwise a description of why it is not.
    public string? ValidatePlay(List<Card> cards) {
        string? selectionError = ValidateSelection(cards);
        if (selectionError != null) return selectionError;
        return ValidateCombo(cards, Effects.ComboOverflow);
    }

    // Combo shape rules. With overflow, the combo limit is ignored and any number of aces may join a same-value set.
    private string? ValidateCombo(List<Card> cards, bool allowOverflow) {
        // Single card is always legal
        if (cards.Count == 1) return null;

        List<Card> aces = cards.Where(card => card.IsAce).ToList();
        List<Card> nonAces = cards.Where(card => !card.IsAce).ToList();

        // Animal companion: an ace may be paired with exactly one other card (of any value)
        if (aces.Count == 1 && nonAces.Count == 1) return null;

        // Non-ace cards (or an all-ace set) must share the same value
        List<Card> set = nonAces.Count > 0 ? nonAces : aces;
        if (set.Select(card => card.Value).Distinct().Count() > 1) return "Combo cards must all share the same value.";

        // Extra aces alongside a set require overflow
        if (aces.Count > 0 && nonAces.Count > 0 && !allowOverflow) return "An Ace can only be paired with one other card.";

        // Same-value combos must not exceed the combo limit
        int totalValue = cards.Sum(card => card.AttackValue());
        if (totalValue > ComboLimit && !allowOverflow) return $"Combo total of {totalValue} exceeds the combo limit of {ComboLimit}.";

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

    // Hearts: shuffle discard and move up to count cards to the bottom of the tavern. Returns cards moved.
    private int RefreshTavern(int count) {
        Discard.Shuffle();
        List<Card> refreshed = Discard.Draw(count);
        Tavern.AddToBottom(refreshed);
        Discard.Sort();
        return refreshed.Count;
    }

    // Diamonds: draw up to count cards, applying any pending diamond effects. Returns cards drawn.
    private int DrawWithDiamonds(int count) {
        bool fromDiscard = Effects.DiamondFromDiscard;
        Deck source = fromDiscard ? Discard : Tavern;
        int space = Effects.DiamondOverflow ? count : Math.Max(0, MaxHandSize - PlayerHand.Count);

        if (fromDiscard) source.Shuffle();
        List<Card> drawn = source.Draw(Math.Min(count, space));
        if (fromDiscard) source.Sort();

        PlayerHand.AddRange(drawn);

        // Pending diamond effects remain until they actually produce a card
        if (drawn.Count > 0) {
            Effects.DiamondOverflow = false;
            Effects.DiamondFromDiscard = false;
        }

        return drawn.Count;
    }

    // Shop actions
    internal void DrawFromTavern(int count) {
        PlayerHand.AddRange(Tavern.Draw(count));
    }

    internal void RefreshEntireDiscard() {
        Discard.Shuffle();
        Tavern.AddToBottom(Discard.Draw(Discard.Count));
    }

    // Hand goes to the bottom of the tavern, then a hand of the same size is drawn from the top
    internal void Mulligan() {
        int handSize = PlayerHand.Count;
        Tavern.AddToBottom(PlayerHand);
        PlayerHand = Tavern.Draw(handSize);
    }

    internal void ElevateFaceCards() {
        Tavern.MoveToTop(card => card.IsFace);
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
        PlaysAgainstBoss = 0;
        Effects.BossNullified = false;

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
