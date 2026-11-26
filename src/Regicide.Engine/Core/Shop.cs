using Regicide.Engine.Constants;
using Regicide.Engine.Models;

namespace Regicide.Engine.Core;

public enum ShopItem {
    // Single use
    DrawCard,
    RefreshDiscard,
    Mulligan,
    DiamondOverflow,
    DiamondFromDiscard,
    ElevateFaceCards,
    ComboOverflow,
    NullifyBoss,
    Finisher,

    // Permanent
    HandSize,
    AceFourteen,
    Bank,
}

public class Shop {
    private readonly GameState _game;

    public static IReadOnlyList<ShopItem> Items { get; } = Enum.GetValues<ShopItem>();

    internal Shop(GameState game) {
        _game = game;
    }

    // Cost of the item, or null if it can no longer be bought (e.g. hand size maxed)
    public int? Cost(ShopItem item) => item switch {
        ShopItem.DrawCard => ShopConstants.DrawCard,
        ShopItem.RefreshDiscard => ShopConstants.RefreshDiscard,
        ShopItem.Mulligan => ShopConstants.Mulligan,
        ShopItem.DiamondOverflow => ShopConstants.DiamondOverflow,
        ShopItem.DiamondFromDiscard => ShopConstants.DiamondFromDiscard,
        ShopItem.ElevateFaceCards => ShopConstants.ElevateFaceCards,
        ShopItem.ComboOverflow => ShopConstants.ComboOverflow,
        ShopItem.NullifyBoss => ShopConstants.NullifyBoss,
        ShopItem.Finisher => ShopConstants.Finisher,
        ShopItem.HandSize => _game.Upgrades.HandSizeLevel < ShopConstants.HandSizeCosts.Length
            ? ShopConstants.HandSizeCosts[_game.Upgrades.HandSizeLevel]
            : null,
        ShopItem.AceFourteen => ShopConstants.AceFourteen,
        ShopItem.Bank => ShopConstants.Bank,
        _ => throw new ArgumentOutOfRangeException(nameof(item), $"Unknown shop item: {item}")
    };

    public bool IsPermanent(ShopItem item) => item is ShopItem.HandSize or ShopItem.AceFourteen or ShopItem.Bank;

    // Returns null if the item can be bought now, otherwise a reason it cannot
    public string? CanBuy(ShopItem item) {
        int? cost = Cost(item);
        if (cost == null) return "Already at maximum.";

        string? requirement = CheckRequirement(item);
        if (requirement != null) return requirement;

        if (_game.GoldStorage.Gold < cost) return $"Not enough gold (need {cost}).";
        return null;
    }

    private string? CheckRequirement(ShopItem item) {
        List<Card> hand = _game.PlayerHand;
        ActiveEffects effects = _game.Effects;

        return item switch {
            ShopItem.DrawCard when hand.Count >= _game.MaxHandSize => "Hand is full.",
            ShopItem.DrawCard when _game.Tavern.Count == 0 => "Tavern is empty.",
            ShopItem.RefreshDiscard when _game.Discard.Count == 0 => "Discard pile is empty.",
            ShopItem.Mulligan when hand.Count == 0 => "Hand is empty.",
            ShopItem.Mulligan when hand.Any(card => card.Suit == Suit.Diamonds) => "Cannot mulligan with a Diamond in hand.",
            ShopItem.DiamondOverflow when effects.DiamondOverflow => "Already active.",
            ShopItem.DiamondFromDiscard when effects.DiamondFromDiscard => "Already active.",
            ShopItem.ElevateFaceCards when !_game.Tavern.Any(card => card.IsFace) => "No face cards in the Tavern.",
            ShopItem.ComboOverflow when effects.ComboOverflow => "Already active.",
            ShopItem.NullifyBoss when effects.BossNullified => "Already active for this boss.",
            ShopItem.Finisher when hand.Count == 0 => "Hand is empty.",
            ShopItem.AceFourteen when _game.Upgrades.AceFourteen => "Already owned.",
            ShopItem.Bank when _game.Upgrades.Bank => "Already owned.",
            _ => null
        };
    }

    // Buys the item and applies it. Returns the turn summary for the Finisher (which is a play), otherwise null.
    public TurnSummary? Buy(ShopItem item) {
        string? error = CanBuy(item);
        if (error != null) throw new InvalidOperationException(error);

        _game.GoldStorage.SpendGold(Cost(item)!.Value);

        switch (item) {
            case ShopItem.DrawCard: _game.DrawFromTavern(1); break;
            case ShopItem.RefreshDiscard: _game.RefreshEntireDiscard(); break;
            case ShopItem.Mulligan: _game.Mulligan(); break;
            case ShopItem.DiamondOverflow: _game.Effects.DiamondOverflow = true; break;
            case ShopItem.DiamondFromDiscard: _game.Effects.DiamondFromDiscard = true; break;
            case ShopItem.ElevateFaceCards: _game.ElevateFaceCards(); break;
            case ShopItem.ComboOverflow: _game.Effects.ComboOverflow = true; break;
            case ShopItem.NullifyBoss: _game.Effects.BossNullified = true; break;
            case ShopItem.Finisher: return _game.PlayFinisher();
            case ShopItem.HandSize: _game.Upgrades.HandSizeLevel++; break;
            case ShopItem.AceFourteen: _game.Upgrades.AceFourteen = true; break;
            case ShopItem.Bank: _game.Upgrades.Bank = true; break;
        }

        return null;
    }
}
