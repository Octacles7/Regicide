using System;
using System.Collections.Generic;
using System.Linq;
using Regicide.Engine.Models;

namespace Regicide.Terminal.Views;

public static class InputParser {
    // Parses space-separated cards (e.g. "5H 5D", "TS", "10C"). Returns false with an error message on malformed input.
    public static bool TryParseCards(string input, out List<Card> cards, out string error) {
        cards = [];
        error = string.Empty;

        var cardStrings = input.ToUpper().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        foreach (var cardString in cardStrings) {
            if (cardString.Length < 2 || cardString.Length > 3) {
                error = $"Invalid card format: {cardString}";
                return false;
            }

            string valuePart = cardString.Substring(0, cardString.Length - 1);
            string suitPart = cardString.Substring(cardString.Length - 1, 1);

            int? value = valuePart switch {
                "A" => 1,
                "T" => 10,
                "J" => 11,
                "Q" => 12,
                "K" => 13,
                _ => int.TryParse(valuePart, out int v) && v >= 1 && v <= 13 ? v : null
            };
            if (value == null) {
                error = $"Invalid card value: {valuePart}";
                return false;
            }

            Suit? suit = suitPart switch {
                "H" => Suit.Hearts,
                "D" => Suit.Diamonds,
                "C" => Suit.Clovers,
                "S" => Suit.Spades,
                _ => null
            };
            if (suit == null) {
                error = $"Invalid card suit: {suitPart}";
                return false;
            }

            cards.Add(new Card(suit.Value, value.Value));
        }

        return true;
    }
}
