using Regicide.Engine.Constants;

namespace Regicide.Engine.Core;

public class GoldStorage {
    public int Gold { get; private set; } = GameConstants.InitialGold;

    public void AddGold(int amount) {
        if (amount < 0) throw new ArgumentException("Cannot add negative gold.");
        Gold += amount;
    }

    public bool SpendGold(int amount) {
        if (amount < 0) throw new ArgumentException("Cannot spend negative gold.");
        if (amount > Gold) return false;
        Gold -= amount;
        return true;
    }
}