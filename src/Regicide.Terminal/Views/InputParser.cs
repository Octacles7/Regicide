using System;
using System.Collections.Generic;
using System.Linq;
using Regicide.Engine.Models;

namespace Regicide.Terminal.Views;

public static class InputParser {
    public static List<Card> ParseCards(string input, List<Card> playerHand) {
        var cards = new List<Card>();
        var cardStrings = input.ToUpper().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        foreach (var cardString in cardStrings) {
            if (cardString.Length < 2 || cardString.Length > 3) {
                throw new ArgumentException($"Invalid card format: {cardString}");
            }

            string valuePart = cardString.Substring(0, cardString.Length - 1);
            string suitPart = cardString.Substring(cardString.Length - 1, 1);

            int value = valuePart switch {
                "A" => 1,
                "T" => 10,
                "J" => 11,
                "Q" => 12,
                "K" => 13,
                _ => int.TryParse(valuePart, out int v) ? v : throw new ArgumentException($"Invalid card value: {valuePart}")
            };

            Suit suit = suitPart switch {
                "H" => Suit.Hearts,
                "D" => Suit.Diamonds,
                "C" => Suit.Clovers,
                "S" => Suit.Spades,
                _ => throw new ArgumentException($"Invalid card suit: {suitPart}")
            };

            cards.Add(new Card(suit, value));
        }

        return cards;
    }
}