namespace Regicide.Engine.Models;

public class Boss {
    public Card Card { get; }
    public int MaxAttack { get; }
    public int MaxHealth { get; }
    public int CurrentAttack { get; set; }
    public int CurrentHealth { get; set; }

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

    public int DamageHealth(int damage, bool hasClovers) {
        
    }

    public int ReduceAttack(int reduction) {
        
    }
}