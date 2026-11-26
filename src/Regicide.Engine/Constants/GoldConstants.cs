namespace Regicide.Engine.Constants;

public static class GoldConstants {
    public const int PerDamage = 10;
    public const int PerAttack = 10;
    public const int PerCardRefresh = 5;
    public const int PerCardDraw = 5;
    public const int Kill = 0;
    public const int CriticalHit = 50;
    public const int FullAttackReduction = 100;

    // Time bonus paid on boss defeat, indexed by number of plays taken (1 play = index 0). Beyond the list pays 0.
    public static readonly int[] TimeBonusByPlays = [50, 25, 10, 5];

    public const double AceComboMultiplier = 1.5;
    public const double MultipleComboMultiplier = 1.0;
    public const double BankMultiplier = 1.25;
}
