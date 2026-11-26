namespace Regicide.Engine.Core;

// Single use shop effects waiting to be consumed
public class ActiveEffects {
    // Next diamond draw ignores the hand limit (consumed once a diamond draw yields at least one card)
    public bool DiamondOverflow { get; internal set; } = false;

    // Next diamond draw comes from the discard pile (consumed once a diamond draw yields at least one card)
    public bool DiamondFromDiscard { get; internal set; } = false;

    // Next combo may exceed the combo limit and include any number of aces (consumed by a play that needs it)
    public bool ComboOverflow { get; internal set; } = false;

    // Current boss loses its suit immunity (cleared when the next boss spawns)
    public bool BossNullified { get; internal set; } = false;

    public bool Any => DiamondOverflow || DiamondFromDiscard || ComboOverflow || BossNullified;
}
