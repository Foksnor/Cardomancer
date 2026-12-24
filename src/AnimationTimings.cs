using Godot;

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
    public const double ProjectilePerTile = 0.07;   // Arrow flight time per cell travelled.
    public const double ProjectileMinFlight = 0.12; // Shortest arrow flight time.
    public const double ProjectileFade = 0.14;      // Arrow fade after it stops.

    // Slots.
    public const double SlotLift = 0.20;      // Card lifts out of the slot.
    public const double SlotLiftOut = 0.30;   // Hold while the card starts firing.
    public const double SlotLiftReturn = 0.14;
    public const double SlotPulse = 0.42;
    public const float SlotCardScale = 0.78f; // Card face scale in a slot. Keeps the hand card shape.
    public const float SlotTuck = 10f;        // Card top offset in the slot bay. The bay lip clips the card bottom.
    public const float SlotInsertDrop = 24f;  // Card starts this far above its slot, then slides in.
    public const double SlotSlideIn = 0.16;   // Vertical slide down into the slot.
    public const double SlotReturn = 0.18;    // Ghost card flies back to its slot on cancel.
    public const double SlotToHand = 0.30;    // Slotted card dropped outside the hand and slots flies into the hand.
    public const double SlotHoverTime = 0.12; // Slotted card slides out and in on hover.
    public const float SlotHoverSlide = 8f;   // Pixels the slotted card slides up on hover.
    public const double SlotGlowTime = 0.12;  // Slot glow fades in and out while dragging.
    public static readonly Color SlotBayColor = new("#0c111a");
    public static readonly Color SlotBorderColor = new("#2c3a52");
    public static readonly Color SlotEmptyTextColor = new("#67758a");
    public static readonly Color SlotGlowColor = new("#e0b341");
    public static readonly Color SlotDropColor = new("#f4d27a");
    public const float SlotGlowOuterAlpha = 0.22f;
    public const float SlotGlowInnerAlpha = 0.55f;
    public const float SlotGlowFillAlpha = 0.08f;
    public const float SlotDropFillAlpha = 0.16f;
    public const float SlotPulseFillAlpha = 0.20f;
    public const float SlotPulseBorderAlpha = 0.90f;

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
    public const double DragPickupRate = 18.0; // How fast a picked-up slot card grows to hand-drag size.

    // Card hover highlight, lift, and slot glow.
    public const double CardHoverTime = 0.12;       // Border highlight and small hand lift in and out.
    public const float CardHoverLift = 8f;          // Hand (and pile) card lifts up by this many pixels on hover.
    public const float CardHoverBorderWidth = 2.5f;
    public const float CardHoverHaloWidth = 6f;
    public const float CardHoverHaloAlpha = 0.30f;
    public const float CardHoverInnerAlpha = 0.65f;
    public static readonly Color CardHoverColor = new("#f4d27a");
    public static readonly Color CardHoverInnerColor = new("#fff3c9");

    // Tooltips.
    public const float TooltipGap = 10f;         // Space between the hovered card and the tooltip.
    public const float TooltipScreenMargin = 4f; // Smallest space between a tooltip and the screen edge.

    // Input safeguards.
    public const double LockWatchdog = 3.0;        // Force unlock if an animation step makes no progress for this long.
    public const double AwaitSafetyTimeout = 1.5;  // Longest wait for one tween before the game moves on.
    public const double DragReleaseGrace = 0.35;   // Time with the mouse button up before a drag counts as released.
    public const double DragIdleWatchdog = 20.0;   // Longest a drag can stay active without a release event.
}
