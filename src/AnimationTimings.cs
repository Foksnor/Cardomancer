namespace Cardomancer.Game;

/// <summary>
/// Every animation timing and feel setting in one place. All times are in seconds.
/// Change a value here to retime the whole game.
/// </summary>
public static class Anim
{
    // Turn flow.
    public const double MovePerTile = 0.50;   // One grid step slide.
    public const double AttackTime = 0.50;    // Lunge out, lunge back, and hit flash together.
    public const double AttackLungeOut = 0.16;
    public const double AttackLungeBack = 0.24;
    public const double AttackHitFlash = 0.28;
    public const double PhaseBeat = 0.20;     // Pause before the enemy phase.
    public const double EventBeat = 0.12;     // Short pause for bookkeeping events.

    // Slots.
    public const double SlotLift = 0.20;      // Card lifts out of the slot.
    public const double SlotLiftOut = 0.30;   // Hold while the card starts firing.
    public const double SlotLiftReturn = 0.14;
    public const double SlotPulse = 0.42;

    // Actors.
    public const double HealFlash = 0.30;
    public const double DeathAnim = 0.28;
    public const double CorpsePop = 0.22;
    public const float LungeDistance = 0.42f;

    // Hand and cards.
    public const double HandDiscard = 0.18;
    public const double CardSwap = 0.24;      // Hand card flies to slot, slot card flies to hand.
    public const double CardSettle = 0.18;    // Dragged card settles into the hand.
    public const double HandShift = 0.12;     // Hand cards move aside during a drag.

    // Piles and draws.
    public const double PileDiscardStagger = 0.06;  // Delay between cards leaving the hand for the discard pile.
    public const double PileDiscardFlight = 0.30;   // Time one card takes to fly to the discard pile.
    public const double PileDrawStagger = 0.08;     // Delay between cards leaving the draw pile.
    public const double PileDrawFlight = 0.26;      // Time one card takes to fly from the draw pile into the hand.
    public const double PileBumpTime = 0.18;        // Pile button bump when a card leaves or arrives.
    public const double TurnStartBeat = 0.10;       // Short pause when the next turn begins.
    public const double ReshuffleBeat = 0.16;       // Pause when the discard pile is shuffled into the draw pile.
    public const float DiscardArcLift = 150f;       // Upward curve of a card flying to the discard pile.
    public const float DrawArcLift = 190f;          // Upward curve of a card flying from the draw pile.
    public const float PileEndScale = 0.20f;        // Card size when it reaches or leaves a pile.
    public const float PileFadeAlpha = 0.5f;        // Card opacity at the draw pile before it fades in.

    // Dragging a card with the mouse.
    public const double DragFollow = 24.0;    // Higher is snappier. Card follows the mouse.
    public const double DragLiftScale = 1.10;
    public const double DragMaxTilt = 0.20;   // Radians.
    public const double DragTiltGain = 0.00022; // Radians per pixel per second of horizontal speed.
    public const float DragHoldOffsetX = 54f; // Card center lines up with the mouse.
    public const float DragHoldOffsetY = 122f; // Card floats above the mouse, like held in hand.
    public const double DragReorderEdge = 0.25; // Reorder triggers at 25% of a card's width from each side.
}
