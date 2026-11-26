using System;
using System.Collections.Generic;
using System.Linq;
using Regicide.Engine.Core;
using Regicide.Engine.Models;
using Regicide.Engine.Constants;
using Regicide.Terminal.Constants;
using Regicide.Terminal.Views;

namespace Regicide.Terminal.Views;

public static class TerminalDisplay {
    public static void RenderBoard(GameState game) {
        PrintBanner("Board Overview");
        PrintGameStats(game.ActiveBoss, game.Discard, game.Tavern, game.Castle, game.GoldStorage.Gold);
        PrintActiveEffects(game);
        PrintBanner($"Hand Overview ({game.PlayerHand.Count}/{game.MaxHandSize})");
        PrintCards(game.PlayerHand);
    }

    private static void PrintActiveEffects(GameState game) {
        List<string> effects = [];
        if (game.Effects.DiamondOverflow) effects.Add("Diamond overflow");
        if (game.Effects.DiamondFromDiscard) effects.Add("Diamond salvage");
        if (game.Effects.ComboOverflow) effects.Add("Combo overflow");
        if (game.Effects.BossNullified) effects.Add("Boss nullified");
        if (game.Upgrades.AceFourteen) effects.Add("Lone wolf");
        if (game.Upgrades.Bank) effects.Add("Bank");
        if (effects.Count == 0) return;

        Console.WriteLine(FormatColour($"Active: {string.Join(", ", effects)}", TerminalConstants.GoldColour));
    }

    public static void PrintTurnSummary(TurnSummary turn) {
        string played = turn.IsFinisher ? "FINISHER" : string.Join(" ", turn.PlayedCards.Select(card => card.DisplayName));

        List<string> parts = [];
        if (turn.DamageDealt > 0) parts.Add($"damage {turn.DamageDealt}x{GoldConstants.PerDamage}");
        if (turn.AttackReduced > 0) parts.Add($"shield {turn.AttackReduced}x{GoldConstants.PerAttack}");
        if (turn.CardsRefreshed > 0) parts.Add($"refresh {turn.CardsRefreshed}x{GoldConstants.PerCardRefresh}");
        if (turn.CardsDrawn > 0) parts.Add($"draw {turn.CardsDrawn}x{GoldConstants.PerCardDraw}");
        if (turn.CriticalHit) parts.Add($"critical +{GoldConstants.CriticalHit}");
        if (turn.AttackZeroed) parts.Add($"disarmed +{GoldConstants.FullAttackReduction}");
        if (turn.TimeBonus > 0) parts.Add($"time +{turn.TimeBonus}");

        string breakdown = parts.Count > 0 ? string.Join(", ", parts) : "no gold sources";
        string multiplier = turn.Multiplier != 1.0 ? $" x{turn.Multiplier:0.##}" : "";
        string bank = turn.BankInterest > 0 ? $" | bank +{turn.BankInterest}" : "";
        string defeat = turn.BossDefeated ? $" | {turn.TurnBoss.BossName} defeated!" : "";

        Console.WriteLine(FormatColour(
            $"Last play: {played} (value {turn.PlayValue}) -> +{turn.GoldEarned} gold [{breakdown} = {turn.BaseGold}{multiplier}]{bank}{defeat}",
            TerminalConstants.GoldColour));
    }

    private static string CentreText(string text, int width) {
        if (string.IsNullOrEmpty(text)) return new string(' ', width);
        if (text.Length >= width) return text;

        int leftPadding = (width - text.Length) / 2;
        return text.PadLeft(leftPadding + text.Length).PadRight(width);
    }

    private static void PrintBanner(string title) {
        PrintLine(TerminalConstants.BoardWidth);
        for (int i = 0; i < (TerminalConstants.BoardWidth - title.Length) / 2; i++) Console.Write(" ");
        Console.WriteLine(title);
        PrintLine(TerminalConstants.BoardWidth);
    }

    private static void PrintGameStats(Boss ActiveBoss, Deck Discard, Deck Tavern, Deck Castle, int gold) {
        // Print titles
        Console.Write(CentreText("Tavern", TerminalConstants.LabelWidth));
        Console.Write(CentreText("Discard", TerminalConstants.LabelWidth));
        Console.Write(FormatBossColour(ActiveBoss, CentreText(ActiveBoss.BossName, TerminalConstants.BossLabelWidth)));
        Console.Write(CentreText("Gold", TerminalConstants.LabelWidth));
        Console.Write(CentreText("Castle", TerminalConstants.LabelWidth));
        Console.WriteLine();

        // Print values
        PrintColour(CentreText(Tavern.Count.ToString(), TerminalConstants.LabelWidth), DisplayUtilities.IntensityColour(GameConstants.TotalCards - Castle.Count - GameConstants.InitialHandSize - 1, 0, Tavern.Count));
        PrintColour(CentreText(Discard.Count.ToString(), TerminalConstants.LabelWidth), DisplayUtilities.IntensityColour(0, GameConstants.TotalCards - Castle.Count - GameConstants.InitialHandSize - 1, Discard.Count));
        Console.Write(FormatBossColour(ActiveBoss, CentreText(ActiveBoss.FormatStats(), TerminalConstants.BossLabelWidth)));
        Console.Write(CentreText(gold.ToString(), TerminalConstants.LabelWidth));
        PrintColour(CentreText(Castle.Count.ToString(), TerminalConstants.LabelWidth), DisplayUtilities.IntensityColour(GameConstants.CastleSize - 1, 0, Castle.Count));
        Console.WriteLine();
    }

    private static void PrintCards(List<Card> cards) {
        cards.Sort();

        var hearts = cards.Where(c => c.Suit == Suit.Hearts).Select(c => c.DisplayValue).ToList();
        var diamonds = cards.Where(c => c.Suit == Suit.Diamonds).Select(c => c.DisplayValue).ToList();
        var clovers = cards.Where(c => c.Suit == Suit.Clovers).Select(c => c.DisplayValue).ToList();
        var spades = cards.Where(c => c.Suit == Suit.Spades).Select(c => c.DisplayValue).ToList();

        PrintColour(CentreText("Hearts", TerminalConstants.ColumnWidth), TerminalConstants.HeartColour);
        Console.Write("|");
        PrintColour(CentreText("Diamonds", TerminalConstants.ColumnWidth), TerminalConstants.DiamondColour);
        Console.Write("|");
        PrintColour(CentreText("Clovers", TerminalConstants.ColumnWidth), TerminalConstants.CloverColour);
        Console.Write("|");
        PrintColour(CentreText("Spades", TerminalConstants.ColumnWidth), TerminalConstants.SpadeColour);
        Console.WriteLine();

        for (int i = 0; i < 4; i++) {
            for (int j = 0; j < TerminalConstants.ColumnWidth; j++) Console.Write("-");
            if (i < 3) Console.Write("+");
        }
        Console.WriteLine();

        for (int i = 0; i < Math.Max(Math.Max(hearts.Count, diamonds.Count), Math.Max(clovers.Count, spades.Count)); i++) {
            string heartValue = i < hearts.Count ? hearts[i] : "";
            string diamondValue = i < diamonds.Count ? diamonds[i] : "";
            string cloverValue = i < clovers.Count ? clovers[i] : "";
            string spadeValue = i < spades.Count ? spades[i] : "";

            PrintColour(CentreText(heartValue, TerminalConstants.ColumnWidth), TerminalConstants.HeartColour);
            Console.Write("|");
            PrintColour(CentreText(diamondValue, TerminalConstants.ColumnWidth), TerminalConstants.DiamondColour);
            Console.Write("|");
            PrintColour(CentreText(cloverValue, TerminalConstants.ColumnWidth), TerminalConstants.CloverColour);
            Console.Write("|");
            PrintColour(CentreText(spadeValue, TerminalConstants.ColumnWidth), TerminalConstants.SpadeColour);
            Console.WriteLine();
        }

        PrintLine(TerminalConstants.BoardWidth);
    }

    public static void PrintGameOver(bool isVictory) {
        if (isVictory) {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("================================================================");
            Console.WriteLine("        VICTORY! YOU HAVE DEFEATED THE CASTLE DECK!             ");
            Console.WriteLine("================================================================");
        }
        else {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("================================================================");
            Console.WriteLine("        GAME OVER. The heroes have fallen to corruption.        ");
            Console.WriteLine("================================================================");
        }
        Console.ResetColor();
    }

    private static void PrintLine(int length) {
        for (int i = 0; i < length; i++) Console.Write("-");
        Console.WriteLine();
    }
    private static string FormatBossColour(Boss boss, string text) {
        return boss.Suit switch {
            Suit.Hearts => FormatColour(text, TerminalConstants.HeartColour),
            Suit.Diamonds => FormatColour(text, TerminalConstants.DiamondColour),
            Suit.Clovers => FormatColour(text, TerminalConstants.CloverColour),
            Suit.Spades => FormatColour(text, TerminalConstants.SpadeColour),
            _ => throw new ArgumentOutOfRangeException(nameof(boss.Suit), $"Invalid boss suit: {boss.Suit}")
        };
    }

    private static string FormatColour(string text, (int r, int g, int b) colour) {
        return $"\x1b[38;2;{colour.r};{colour.g};{colour.b}m{text}\x1b[0m";
    }

    private static void PrintColour(string text, (int r, int g, int b) colour) {
        Console.Write(FormatColour(text, colour));
    }
}