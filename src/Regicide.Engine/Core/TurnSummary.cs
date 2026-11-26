using Regicide.Engine.Models;

namespace Regicide.Engine.Core;

public record TurnSummary {
    public int DamageDealt { get; init; }
    public int AttackReduced { get; init; }
    public int CardsRefreshed { get; init; }
    public int CardsDrawn { get; init; }
    public required Boss TurnBoss { get; init; }
    public List<Card> PlayedCards { get; init; } = new List<Card>();
}