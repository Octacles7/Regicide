namespace Regicide.Engine.Models;

public class Boss {
    public Card Card { get; }
    public int MaxAttack { get; }
    public int MaxHealth { get; }
    public int CurrentAttack { get; private set; }
    public int CurrentHealth { get; private set; }

    public Boss(Card card) {
        Card = card;

        MaxAttack = card.Value switch {
            11 => 10,
            12 => 15,
            13 => 20,
            _ => throw new ArgumentOutOfRangeException(nameof(card), "Boss must be a face card (J, Q, K)")
        };

        MaxHealth = MaxAttack * 2;
        CurrentAttack = MaxAttack;
        CurrentHealth = MaxHealth;
    }

    public int Value => Card.Value;
    public Suit Suit => Card.Suit;
    public string BossName {
        get {
            string title = Value switch {
                11 => "Jack",
                12 => "Queen",
                13 => "King",
                _ => throw new ArgumentOutOfRangeException(nameof(Value), "Boss must be a face card (J, Q, K)")
            };
            return $"{title} of {Suit}";
        }
    }

    public string FormatStats() {
        return $"Attack: {CurrentAttack}  Health: {CurrentHealth}";
    }

    // Suit immunity is resolved by the caller. Returns damage that landed, capped at remaining health (no overkill).
    public int DamageHealth(int damage) {
        int damageDealt = Math.Min(damage, Math.Max(CurrentHealth, 0));
        CurrentHealth -= damage;
        return damageDealt;
    }

    // Suit immunity is resolved by the caller. Returns the actual reduction applied.
    public int ReduceAttack(int reduction) {
        int trueReduction = Math.Min(reduction, CurrentAttack);
        CurrentAttack -= trueReduction;
        return trueReduction;
    }
}