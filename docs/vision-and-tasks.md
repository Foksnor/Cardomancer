# Cardomancer: vision and task reference

A shared reference for everyone who works on Cardomancer. It says what the game is, where it is now, and where it is going. Read this before you start a task.

Last updated: 2026-12-18

## What the game is

Cardomancer is a single-player, turn-based card game made in Godot 4.8 .NET C#. You control Knevelaar, who walks through a hostile world toward a church. You place cards in your active slots, end the turn, and the slotted cards resolve from left to right.

## Where the game is now (Stage 1)

- One test room on a 6x6 grid. Player on the left at (0,2) with 40 HP. A ghoul and a carrion ghoul on the right.
- 4 active slots, draw 7 cards per turn, a hand, a draw pile and a discard pile.
- Player movement cards: Move Forward, Move Left and Move Right (1 cell each, directional, no target), and Quick Step (move 2 toward the nearest enemy).
- A new run starts with Move Forward, Move Left and Move Right already in the active slots (3 of the 4 slots filled). One more copy of each is in the draw pile. The slotted cards are part of the run deck and can be swapped out.
- Enemies use an auto-target move card (Advance / Shamble) to chase the player.
- Slots hold one card and resolve left to right each turn. Sigils add charges to their own slot: Fire, Shock and Retrigger. Charges are spent when the effect triggers.
- Tooltips show the card steps, the target rule and special words, with number badges and correct singular and plural text. Hovering a sigil shows a separate small tooltip about slots next to the main tooltip.
- Animations: 0.5s slides, attack lunge and hit flash, cards fly between piles, drag and drop like Balatro, Preview Turn replays the turn and reverts it.

## The direction

### 1. One continuous walk, not separate rooms

The rooms in the current build are temporary. The real game is one long, continuous level:

- The player keeps walking forward. There are no separate battle screens and no reset between rooms.
- What are now "rooms" become segments along the walk.
- A run looks like this: you start in a small shed, walk outside into a forest, keep walking, see a construction or a building and can go inside it, find enemies near a bonfire, kill them, walk out the other side, are outside again among the trees, keep walking, and finally reach the church. The boss fight is inside the church.
- The 6x6 grid is the size of the board you can see at once, not the size of the level. The camera follows the player as they move forward.
- Each segment is filled with 3D objects (a shed, trees, a bonfire, a building, a church) so the walk feels like moving through a real place.
- Reaching and beating the church boss is the goal of the run.

### 2. Movement and the side view

- The game is seen from the side. The player starts on the left side of the screen, and enemies come in from the right side. The player character stands side-on.
- Forward is screen right. Left is screen up. Right is screen down. All movement and all move icons follow this rotated view: Move Forward has a right arrow, Move Left an up arrow, Move Right a down arrow.
- The player moves by choice. Move Forward, Move Left and Move Right move 1 cell with no target. Quick Step is the one player move card that still goes toward the nearest enemy (move 2).
- Enemies keep their auto-target chase moves.
- Movement has three jobs: going forward through the level, reaching things like chests, and dodging attacks.

### 3. Treasure chests

- Treasure chests sit at random spots in the world, placed when a run starts (or when a segment is entered).
- They often sit off the direct forward line, so the player uses left and right moves to reach them.
- Walking onto a chest opens it.
- Open question for Laurens: what does a chest give?

### 4. Arrows and dodging

- Some enemies, such as an archer, shoot an arrow in a straight line toward the player.
- The arrow is shown in advance, then fires on the enemy turn. The player dodges it by stepping out of its line, for example with Move Left or Move Right.
- The player dodges attacks or walks around them instead of blocking them. Position on the board matters.
- Preview Turn must show incoming arrows and their lines, so the player can test a dodge before ending the turn.

### 5. Dead turns are setup turns

- Walking through the level has empty turns and dead space. That is on purpose.
- On those turns the player can draw cards, play sigils and build up charges on slots before the next fight. A good player reaches each fight ready for it.
- Slots, charges, deck and hand stay with the player as they walk. The turn loop does not stop between fights.

### 6. Slots and sigils

- A slot holds one card and resolves left to right each turn.
- A sigil adds charges to its own slot. Charges are spent when the effect triggers.
- A sigil card shows a separate small tooltip next to its main tooltip that explains how a sigil or slot works.

## Ground rules for agents

- Game rules live in `core/src/GameEngine.cs`, card data in `data/cards.json`, balance and board setup in `data/balance.json`, text in `translations/en.json`, visuals in `src/`, and headless tests in `tests/Program.cs`.
- Keep the work inside the scope of the issue. Do not change rules or text that the issue does not ask about.
- Keep the tooltip style, number badges, the `{0:singular|plural}` formatter, the animations and the drag behaviour unless the issue asks to change them.
- Add headless tests for rule changes. Build with 0 warnings and 0 errors.
- Push to `main` and report the commit and what you checked.
- When a decision is about taste, art, balance or story, ask Laurens instead of guessing.

## Task list

Each task is a GitHub issue with its own scope, so different agents can work on different tasks. Issue A comes first. D can start before A is done. B, C and E start after A. F starts after A and B.

### A. One continuous board with a camera that follows the player

**Depends on:** nothing. This is the base for B, C, E and F.

Replace the single 6x6 room with one long, continuous level that the player walks through.

- The level is long in x (screen right, the forward direction) and a few cells tall in y (screen down). The player walks from the start toward the far end.
- The engine holds the whole level: player, enemies, and the cells they stand on. The player does not stop at x = 6 and there is no room reset or room-clear state.
- The camera shows a 6x6 window around the player and scrolls smoothly when the player moves forward or back. The player must stay visible.
- Keep the current look and animations working inside the moving view.
- `balance.json` describes the level layout: the start cell, the player, and the enemies.

### B. Segments and environments

**Depends on:** A.

Turn the long board into named segments along the walk.

- Segments are data, placed along x. Each segment has a start, a length, a name and a look (background and props).
- The run follows the order in the vision: shed (start) → forest → a building or construction you can enter → a clearing with a bonfire and enemies → forest → church.
- Placeholder art is fine for this task. The 3D objects come later. The point is that the player sees the world change while walking, with no loading screen and no separate room.
- Keep the order and contents of segments easy to edit in `data/`.

### C. Treasure chests

**Depends on:** A.

Add treasure chests at random spots on the level.

- A chest sits on a free cell, off the direct forward line where the board allows it, and can be reached with Move Forward, Move Left and Move Right.
- Chests are placed at random per run (seeded for tests).
- Walking onto a chest opens it. Before it is opened it blocks movement like another actor. After it is opened the cell is free.
- Opening a chest gives its reward. Open question for Laurens: what does a chest give? Use a simple placeholder (for example a reward choice from the reward pool) and keep it in one place in the data so it is easy to change.
- The chest shows on the board and is animated when opened.

### D. Archer enemy with straight-line arrows

**Depends on:** nothing. Can be built in the current room and must keep working after A.

Add an archer enemy that shoots arrows in a straight line.

- New enemy template `archer` in `data/cards.json` and `data/balance.json`.
- On its turn the archer shoots an arrow in a straight line toward the player, along the row the player is in, or the nearest row it shares with the player. The arrow travels cell by cell and hits the first actor in its line. The player takes damage. Other enemies and corpses can block the arrow.
- During the player's turn the arrow target line is shown, so the player can step out of it with Move Left or Move Right.
- Preview Turn shows the arrow, its line and the damage, and shows that stepping out of the line avoids it.
- Arrow rules, range and damage live in `data/`.
- Add headless tests: arrow hits an actor in its line, is blocked by an actor in front, misses when the player moves out of the line, and the preview does not change the real state.

### E. The turn loop during the walk

**Depends on:** A.

Make turns run while the player walks, not only in a fight.

- End Turn and Preview Turn work anywhere on the level. Slotted cards resolve, the hand is discarded and a new hand is drawn as usual.
- Enemies act only when they can: in range for a melee move or attack, or with a line of sight for an arrow.
- Slots, charges and the deck stay with the player for the whole walk. Sigils can be played during the walk to prepare for the next fight.
- There is no "room won" state after a fight. Defeating the enemies near the bonfire just lets the player walk on. The run is won at the church boss and lost at 0 HP.
- Open question for Laurens: how are reward cards given now that there are no separate rooms?
- Add headless tests for a turn with no enemies in reach and for charges that carry over between fights.

### F. The church and the boss fight

**Depends on:** A and B.

- The church is the last segment of the level.
- Add the church boss: an enemy with more health and its own deck, defined in `data/`. A placeholder boss is fine; its design is open for Laurens.
- Winning the run happens only when the boss is defeated. Losing happens at 0 HP.
- The victory, defeat and status text match the new goal.
- Add a headless test for the boss fight flow.
