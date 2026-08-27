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

            // Player action
            Console.WriteLine("ACTIONS: Type space-separated cards to play a combo (e.g., '2H', '4S 4D', or 'JH').");
            Console.Write("Your Move: ");
            string input = Console.ReadLine() ?? string.Empty;

            switch (input.ToLower()[0]) {
                case 'q':
                    Console.WriteLine("Quitting game...");
                    return;
                default:
                    break;
            }

            // Card resolution
            List<Card> chosenCards = InputParser.ParseCards(input, game.PlayerHand);

            if (chosenCards.Count == 0) {
                Console.WriteLine("No cards selected. Press any key to continue...");
                Console.ReadKey();
                continue;
            }
            if (!game.IsValidMove(chosenCards)) {
                Console.WriteLine("Invalid move. Press any key to continue...");
                Console.ReadKey();
                continue;
            }

            // Play move
            int retaliationDamage = game.PlayCards(chosenCards);

            if (retaliationDamage == 0) continue;

            if (game.PlayerHand.Sum(card => card.Value) < retaliationDamage) {
                Console.WriteLine("Not enough damage in hand to discard. Game Over!");
                game.IsGameOver = true;
                game.IsVictory = false;
                break;
            }

            while (true) {
                Console.Clear();
                TerminalDisplay.RenderBoard(game.PlayerHand, game.ActiveBoss, game.Discard, game.Tavern, game.Castle);
                Console.WriteLine($"The boss retaliates for {retaliationDamage} damage! Please select cards to discard from your hand.");
                Console.Write("Cards to discard: ");
                string discardInput = Console.ReadLine() ?? string.Empty;

                List<Card> discardCards = InputParser.ParseCards(discardInput, game.PlayerHand);

                if (discardCards.Sum(card => card.Value) >= retaliationDamage) {
                    game.Discard.AddToBottom(discardCards);
                    game.PlayerHand.RemoveAll(card => discardCards.Contains(card));
                    break;
                }

                Console.WriteLine("Not enough damage discarded. Please select cards again. Press any key to continue...");
                Console.ReadKey();
            }
        }

        TerminalDisplay.PrintGameOver(game.IsVictory);
    }
}