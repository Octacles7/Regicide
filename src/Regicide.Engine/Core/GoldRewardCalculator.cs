using Regicide.Engine.Constants;
using Regicide.Engine.Models;

namespace Regicide.Engine.Core;

public class GoldRewardCalculator {
    // Gold before the combo multiplier
    public int CalculateBaseGold(TurnSummary summary) {
        int gold = 0;

        gold += summary.DamageDealt * GoldConstants.PerDamage;
        gold += summary.AttackReduced * GoldConstants.PerAttack;
        gold += summary.CardsRefreshed * GoldConstants.PerCardRefresh;
        gold += summary.CardsDrawn * GoldConstants.PerCardDraw;

        if (summary.CriticalHit) gold += GoldConstants.CriticalHit;
        if (summary.AttackZeroed) gold += GoldConstants.FullAttackReduction;
        if (summary.BossDefeated) gold += GoldConstants.Kill;
        gold += summary.TimeBonus;

        return gold;
    }

    // Gold after the combo multiplier, rounded down
    public int CalculateTurnGold(TurnSummary summary) {
        return (int)Math.Floor(CalculateBaseGold(summary) * summary.Multiplier);
    }

    // Non-ace cards give the N-card multiplier, then any aces alongside them add the ace multiplier.
    // A play of only aces is treated as an N-card set of aces.
    public double ComboMultiplier(List<Card> cards) {
        int aces = cards.Count(card => card.IsAce);
        int nonAces = cards.Count - aces;

        if (nonAces == 0) return SetMultiplier(aces);

        double multiplier = SetMultiplier(nonAces);
        if (aces > 0) multiplier *= GoldConstants.AceComboMultiplier;
        return multiplier;
    }

    private static double SetMultiplier(int count) {
        return 1 + (Math.Max(count, 1) - 1) * GoldConstants.MultipleComboMultiplier;
    }

    public int TimeBonus(int playsTaken) {
        if (playsTaken < 1 || playsTaken > GoldConstants.TimeBonusByPlays.Length) return 0;
        return GoldConstants.TimeBonusByPlays[playsTaken - 1];
    }

    public int BankInterest(int currentGold) {
        return (int)Math.Floor(currentGold * (GoldConstants.BankMultiplier - 1));
    }
}
