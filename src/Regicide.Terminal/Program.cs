using System;
using System.Collections.Generic;
using Regicide.Engine.Core;
using Regicide.Engine.Models;
using Regicide.Terminal.Views;

namespace Regicide.Terminal;

class Program {
    static void Main(string[] args) {
        // Initialise game
        GameState game = new GameState();
        game.NewGame();
        TurnSummary? lastTurn = null;

        // Main loop
        while (!game.IsGameOver) {
            Render(game, lastTurn);

            // A player with no cards cannot play, and loses unless they can buy a card
            if (game.PlayerHand.Count == 0 && game.Shop.CanBuy(ShopItem.DrawCard) != null) {
                Console.WriteLine("No cards left in hand to play. Game Over!");
                game.LoseGame();
                break;
            }

            // Player action
            Console.WriteLine("ACTIONS: Type space-separated cards to play a combo (e.g., '2H', '4S 4D', or 'JH'),");
            Console.WriteLine("         'shop' to view the shop, 'buy <number>' to purchase, or 'quit' to exit.");
            Console.Write("Your Move: ");
            string input = (Console.ReadLine() ?? string.Empty).Trim();

            if (IsQuitCommand(input)) {
                Console.WriteLine("Quitting game...");
                return;
            }

            if (input.Equals("shop", StringComparison.OrdinalIgnoreCase)) {
                Console.Clear();
                ShopDisplay.PrintShop(game);
                Pause(string.Empty);
                continue;
            }

            if (TryGetBuyArgument(input, out string buyArgument)) {
                TurnSummary? finisher = HandlePurchase(game, buyArgument);
                if (finisher == null) continue;

                lastTurn = finisher;
                if (!ResolveRetaliation(game, finisher)) break;
                continue;
            }

            // Card resolution
            if (!InputParser.TryParseCards(input, out List<Card> chosenCards, out string parseError)) {
                Pause(parseError);
                continue;
            }

            string? playError = game.ValidatePlay(chosenCards);
            if (playError != null) {
                Pause($"Invalid move: {playError}");
                continue;
            }

            // Play move
            lastTurn = game.PlayCards(chosenCards);
            if (!ResolveRetaliation(game, lastTurn)) break;
        }

        TerminalDisplay.PrintGameOver(game.IsVictory);
    }

    private static void Render(GameState game, TurnSummary? lastTurn) {
        Console.Clear();
        TerminalDisplay.RenderBoard(game);
        if (lastTurn != null) TerminalDisplay.PrintTurnSummary(lastTurn);
    }

    // Returns the turn summary if the purchase was a Finisher play, otherwise null
    private static TurnSummary? HandlePurchase(GameState game, string argument) {
        if (!ShopDisplay.TryGetItem(argument, out ShopItem item)) {
            Pause($"Unknown shop item: {argument}. Type 'shop' to see item numbers.");
            return null;
        }

        string? error = game.Shop.CanBuy(item);
        if (error != null) {
            Pause($"Cannot buy {ShopDisplay.Name(item)}: {error}");
            return null;
        }

        TurnSummary? finisher = game.Shop.Buy(item);
        if (finisher == null) Pause($"Purchased {ShopDisplay.Name(item)}.");
        return finisher;
    }

    // Handles boss retaliation after a play. Returns false if the game is lost.
    private static bool ResolveRetaliation(GameState game, TurnSummary turn) {
        int retaliationDamage = turn.Retaliation;
        if (retaliationDamage == 0) return true;

        if (!game.CanSurvive(retaliationDamage)) {
            Render(game, turn);
            Console.WriteLine($"The boss retaliates for {retaliationDamage} damage, but your hand is only worth {game.HandDiscardValue()}. Game Over!");
            game.LoseGame();
            return false;
        }

        while (true) {
            Render(game, turn);
            Console.WriteLine($"The boss retaliates for {retaliationDamage} damage! Please select cards to discard from your hand.");
            Console.Write("Cards to discard: ");
            string discardInput = Console.ReadLine() ?? string.Empty;

            if (!InputParser.TryParseCards(discardInput, out List<Card> discardCards, out string discardParseError)) {
                Pause(discardParseError);
                continue;
            }

            string? discardError = game.ValidateDiscard(discardCards, retaliationDamage);
            if (discardError != null) {
                Pause($"{discardError} Please select cards again.");
                continue;
            }

            game.DiscardCards(discardCards, retaliationDamage);
            return true;
        }
    }

    private static bool TryGetBuyArgument(string input, out string argument) {
        argument = string.Empty;
        string[] parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !parts[0].Equals("buy", StringComparison.OrdinalIgnoreCase)) return false;
        argument = parts[1];
        return true;
    }

    private static bool IsQuitCommand(string input) {
        return input.Equals("q", StringComparison.OrdinalIgnoreCase)
            || input.Equals("quit", StringComparison.OrdinalIgnoreCase);
    }

    private static void Pause(string message) {
        Console.WriteLine($"{message} Press any key to continue...".TrimStart());
        Console.ReadKey();
    }
}
