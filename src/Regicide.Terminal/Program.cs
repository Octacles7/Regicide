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

        // Main loop
        while (!game.IsGameOver) {
            Console.Clear();

            // Display board
            TerminalDisplay.RenderBoard(game.PlayerHand, game.ActiveBoss, game.Discard, game.Tavern, game.Castle);

            // A player with no cards cannot play, and loses
            if (game.PlayerHand.Count == 0) {
                Console.WriteLine("No cards left in hand to play. Game Over!");
                game.LoseGame();
                break;
            }

            // Player action
            Console.WriteLine("ACTIONS: Type space-separated cards to play a combo (e.g., '2H', '4S 4D', or 'JH'), or 'quit' to exit.");
            Console.Write("Your Move: ");
            string input = (Console.ReadLine() ?? string.Empty).Trim();

            if (IsQuitCommand(input)) {
                Console.WriteLine("Quitting game...");
                return;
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
            int retaliationDamage = game.PlayCards(chosenCards);

            if (retaliationDamage == 0) continue;

            if (!game.CanSurvive(retaliationDamage)) {
                Console.WriteLine($"The boss retaliates for {retaliationDamage} damage, but your hand is only worth {game.HandDiscardValue()}. Game Over!");
                game.LoseGame();
                break;
            }

            while (true) {
                Console.Clear();
                TerminalDisplay.RenderBoard(game.PlayerHand, game.ActiveBoss, game.Discard, game.Tavern, game.Castle);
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
                break;
            }
        }

        TerminalDisplay.PrintGameOver(game.IsVictory);
    }

    private static bool IsQuitCommand(string input) {
        return input.Equals("q", StringComparison.OrdinalIgnoreCase)
            || input.Equals("quit", StringComparison.OrdinalIgnoreCase);
    }

    private static void Pause(string message) {
        Console.WriteLine($"{message} Press any key to continue...");
        Console.ReadKey();
    }
}
