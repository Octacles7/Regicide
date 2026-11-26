using Regicide.Engine.Models;

namespace Regicide.Engine.Core;

public record TurnSummary {
    public required Boss TurnBoss { get; init; }
    public List<Card> PlayedCards { get; init; } = [];
    public bool IsFinisher { get; init; }
    public int PlayValue { get; init; }

    // Effects of the play
    public int DamageDealt { get; init; }
    public int AttackReduced { get; init; }
    public int CardsRefreshed { get; init; }
    public int CardsDrawn { get; init; }
    public bool BossDefeated { get; init; }
    public bool CriticalHit { get; init; }
    public bool AttackZeroed { get; init; }
    public int TimeBonus { get; init; }

    // Gold outcome
    public double Multiplier { get; init; } = 1.0;
    public int BaseGold { get; init; }
    public int GoldEarned { get; init; }
    public int BankInterest { get; init; }

    // Damage the boss deals back (0 if defeated)
    public int Retaliation { get; init; }
}
