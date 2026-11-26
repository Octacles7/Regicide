namespace Regicide.Engine.Constants;

public static class ShopConstants {
    // Single use items
    public const int DrawCard = 100;
    public const int RefreshDiscard = 1000;
    public const int Mulligan = 500;
    public const int DiamondOverflow = 750;
    public const int DiamondFromDiscard = 250;
    public const int ElevateFaceCards = 250;
    public const int ComboOverflow = 1000;
    public const int NullifyBoss = 2000;
    public const int Finisher = 10000;

    // Permanent upgrades
    public static readonly int[] HandSizeCosts = [250, 1000, 2500, 5000];
    public const int AceFourteen = 1000;
    public const int Bank = 2500;

    public const int UpgradedAceValue = 14;
}
