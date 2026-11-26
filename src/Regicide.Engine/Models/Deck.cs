using Regicide.Engine.Constants;

namespace Regicide.Engine.Models;

public class Deck {
    private readonly List<Card> _cards = [];
    public int Count => _cards.Count;

    public void AddToTop(Card card) {
        _cards.Insert(0, card);
    }

    public void AddToBottom(List<Card> cards) {
        _cards.AddRange(cards);
    }

    public void Shuffle() {
        Random rng = new();
        List<Card> temporary = [.. _cards];
        _cards.Clear();

        while (temporary.Count > 0) {
            int randomIndex = rng.Next(temporary.Count);
            _cards.Add(temporary[randomIndex]);
            temporary.RemoveAt(randomIndex);
        }
    }

    public void CastleShuffle() {
        Random rng = new();
        List<Card> temporary = [.. _cards];
        _cards.Clear();

        for (int i = 0; i < 3; i++) {
            List<Card> currentTier = temporary.GetRange(0, GameConstants.NumSuits);
            temporary.RemoveRange(0, GameConstants.NumSuits);

            while (currentTier.Count > 0) {
                int randomIndex = rng.Next(currentTier.Count);
                _cards.Add(currentTier[randomIndex]);
                currentTier.RemoveAt(randomIndex);
            }
        }
    }

    public List<Card> Draw(int count) {
        // Cannot draw more than the remaining deck
        count = Math.Min(count, _cards.Count);

        var drawnCards = _cards.Take(count).ToList();
        _cards.RemoveRange(0, count);
        return drawnCards;
    }

    // Moves all matching cards to the top of the deck, preserving their relative order
    public void MoveToTop(Func<Card, bool> predicate) {
        List<Card> matching = _cards.Where(predicate).ToList();
        _cards.RemoveAll(card => predicate(card));
        _cards.InsertRange(0, matching);
    }

    public bool Any(Func<Card, bool> predicate) => _cards.Any(predicate);

    public void Sort() => _cards.Sort();

    public string Display() => string.Join(" ", _cards.Select(card => card.DisplayName));
}