namespace Regicide.Engine.Models;

public enum Suit {
    Hearts,
    Diamonds,
    Clovers,
    Spades,
}

public record Card(Suit Suit, int Value) : IComparable<Card> {
    public bool IsAce => Value == 1;
    public bool IsFace => Value >= 11;

    public string DisplayName {
        get {
            string valueString = Value switch {
                1 => "A",
                10 => "T",
                11 => "J",
                12 => "Q",
                13 => "K",
                _ => Value.ToString()
            };

            string suitString = Suit switch {
                Suit.Hearts => "♥",
                Suit.Diamonds => "♦",
                Suit.Clovers => "♣",
                Suit.Spades => "♠",
                _ => throw new ArgumentOutOfRangeException(nameof(Suit), $"Invalid card suit: {Suit}")
            };

            return $"{valueString}{suitString}";
        }
    }

    public string DisplayValue {
        get {
            return Value switch {
                1 => "A",
                10 => "T",
                11 => "J",
                12 => "Q",
                13 => "K",
                _ => Value.ToString()
            };
        }
    }

    public int CompareTo(Card? other) {
        if (other == null) return 1;

        // Suit resolution
        int suitCompare = this.Suit.CompareTo(other.Suit);
        if (suitCompare != 0) return suitCompare;

        // Value resolution
        return this.Value.CompareTo(other.Value);
    }

    public int AttackValue() {
        return Value switch {
            11 => 10,
            12 => 15,
            13 => 20,
            _ => Value
        };
    }
}