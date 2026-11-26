using Regicide.Engine.Core;
using Regicide.Terminal.Constants;

namespace Regicide.Terminal.Views;

public static class ShopDisplay {
    private static readonly Dictionary<ShopItem, (string name, string description)> ItemText = new() {
        [ShopItem.DrawCard] = ("Draw a card", "Draw the top card of the Tavern (not over the hand limit)."),
        [ShopItem.RefreshDiscard] = ("Refresh discard", "Shuffle the entire discard pile onto the bottom of the Tavern."),
        [ShopItem.Mulligan] = ("Mulligan", "Put your hand under the Tavern and draw a new hand of the same size (no Diamonds in hand)."),
        [ShopItem.DiamondOverflow] = ("Diamond overflow", "Your next Diamond draw may exceed the hand limit."),
        [ShopItem.DiamondFromDiscard] = ("Diamond salvage", "Your next Diamond draw comes from the discard pile."),
        [ShopItem.ElevateFaceCards] = ("Elevate royalty", "Move every face card in the Tavern to the top."),
        [ShopItem.ComboOverflow] = ("Combo overflow", "Your next combo may exceed the combo limit and include any number of Aces."),
        [ShopItem.NullifyBoss] = ("Nullify boss", "The current boss loses its suit immunity."),
        [ShopItem.Finisher] = ("Finisher", "Play your entire hand as one attack, resolving every suit and ignoring immunity."),
        [ShopItem.HandSize] = ("Bigger hand", "Permanently increase your maximum hand size by 1 (up to 12)."),
        [ShopItem.AceFourteen] = ("Lone wolf", "Permanently, an Ace played by itself is worth 14."),
        [ShopItem.Bank] = ("Bank", "Permanently, multiply your gold by 1.25x after defeating a boss."),
    };

    public static string Name(ShopItem item) => ItemText[item].name;

    // Item numbers shown to the player start at 1
    public static bool TryGetItem(string input, out ShopItem item) {
        item = default;
        if (!int.TryParse(input, out int number) || number < 1 || number > Shop.Items.Count) return false;
        item = Shop.Items[number - 1];
        return true;
    }

    public static void PrintShop(GameState game) {
        Console.WriteLine($"SHOP  -  Gold: {game.GoldStorage.Gold}");
        Console.WriteLine();

        bool printedPermanentHeader = false;
        Console.WriteLine("Single use:");
        for (int i = 0; i < Shop.Items.Count; i++) {
            ShopItem item = Shop.Items[i];
            if (game.Shop.IsPermanent(item) && !printedPermanentHeader) {
                Console.WriteLine();
                Console.WriteLine("Permanent upgrades:");
                printedPermanentHeader = true;
            }

            int? cost = game.Shop.Cost(item);
            string? reason = game.Shop.CanBuy(item);
            string costText = cost?.ToString() ?? "-";
            string line = $"  {i + 1,2}. {Name(item),-18} {costText,6}g  {ItemText[item].description}";

            if (reason == null) Console.WriteLine(FormatColour(line, TerminalConstants.GoldColour));
            else Console.WriteLine(FormatColour($"{line} [{reason}]", TerminalConstants.LabelColour));
        }

        Console.WriteLine();
        Console.WriteLine("Type 'buy <number>' at the move prompt to purchase.");
    }

    private static string FormatColour(string text, (int r, int g, int b) colour) {
        return $"\x1b[38;2;{colour.r};{colour.g};{colour.b}m{text}\x1b[0m";
    }
}
