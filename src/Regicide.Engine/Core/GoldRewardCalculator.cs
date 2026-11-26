using Regicide.Engine.Constants;

namespace Regicide.Engine.Core;

public class GoldRewardCalculator {
    public int CalculateTurnGold(TurnSummary summary) {
        int gold = 0;

        gold += summary.DamageDealt * GoldConstants.PerDamage;
        gold += summary.AttackReduced * GoldConstants.PerAttack;
        gold += summary.CardsRefreshed * GoldConstants.PerCardRefresh;
        gold += summary.CardsDrawn * GoldConstants.PerCardDraw;

        return gold;
    }
}