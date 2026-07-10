namespace Regicide.Terminal.Constants;

public static class TerminalConstants {
    public const int LabelWidth = 10;
    public const int BossLabelWidth = 23;
    public const int BoardWidth = LabelWidth * 4 + BossLabelWidth;
    public const int ColumnWidth = (BoardWidth - 3) / 4;

    public static readonly (int r, int g, int b) HeartColour = (255, 0, 0); // Red
    public static readonly (int r, int g, int b) DiamondColour = (0, 255, 255); // Cyan
    public static readonly (int r, int g, int b) CloverColour = (0, 255, 0); // Green
    public static readonly (int r, int g, int b) SpadeColour = (255, 255, 0); // Yellow

    public static readonly (int r, int g, int b) LabelColour = (100, 100, 100); // Grey
    public static readonly (int r, int g, int b) GoldColour = (255, 215, 0); // Gold
}