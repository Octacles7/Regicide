namespace Regicide.Terminal.Views;

public static class DisplayUtilities {
    public static (int r, int g, int b) IntensityColour(int min, int max, int value) {
        // Boundary clipping
        value = Math.Max(value, Math.Min(min, max));
        value = Math.Min(value, Math.Max(min, max));

        double percentage = Math.Abs((double)(value - min) / (min - max));
        if (percentage < 0.5) return ((int)Math.Round(percentage * 510), 255, 0);
        return (255, (int)Math.Round((1 - percentage) * 510), 0);
    }
}