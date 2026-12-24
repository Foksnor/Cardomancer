# Combat telegraphs: readable enemy attacks on the board

Static 1280x720 mockups for the settled telegraph changes on top of branch `agent/movement-enemies-telegraphs` (PR #12). Mockups only: no game code, data, scenes or tests were changed.

Same combat screen as the current prototype: 6x6 board, 2x2 Active Slots, hand, End Turn and Preview Turn, grimdark palette, tooltip frame, card faces, HUD and fonts unchanged. Only the telegraph visuals, the badges (icon + number), the enemy tooltip and the test room lineup differ.

## Files

- [`01_aim_default.png`](01_aim_default.png) - default aim turn. The Archer has locked its aim. The full lane is painted red on every cell it can reach: `(4,2)`, `(3,2)`, `(2,2)` (corpse), `(1,2)` and `(0,2)` (Knevelaar) out to the board edge. The thin warning line is on. Badges are icon + number only: sword `4` on the Archer, move arrow `2` on each Ghoul. Test room lineup: two Ghouls and one Archer.
- [`02_aim_hover.png`](02_aim_hover.png) - hovering the Archer. The lane cells brighten and get a light edge. The tooltip sits next to the Archer in the game's tooltip style: `ARROW`, damage banner, `Shoots along this row for 4.`, `Common`.
- [`03_move_turn.png`](03_move_turn.png) - move turn. The Archer's next action is a move, so only its badge shows (move arrow `2`). No painted lane and no warning line.
- [`04_preview_turn.png`](04_preview_turn.png) - Preview Turn replay. The lane, warning line and brightened hover marks show, the Archer keeps its sword `4` badge, the status line reads `Preview: Archer fires down its line.` and the buttons are disabled, as in a real turn replay.
- [`05_charger_room.png`](05_charger_room.png) - optional Charger test room. Charger at `(3,2)` rushes left along row 2 for 6. The red lane covers `(2,2)`, Knevelaar at `(1,2)` and `(0,2)` past him to the edge. Hover tooltip: `RUSH`, `Rushes down this row for 6.`
- [`06_hooker_room.png`](06_hooker_room.png) - optional Hooker test room. Hooker at `(4,4)` hooks up-left along the diagonal for 2. The yellow lane covers `(3,3)`, Knevelaar at `(2,2)`, `(1,1)` and `(0,0)` past him to the corner. Hover tooltip: `HOOK`, `Pulls the first target 2 cells closer.`

## Notes

- The corpse at `(2,2)` is an old corpse kept on the lane to show that the lane paints past a corpse. The test room lineup itself is two Ghouls and one Archer.
- The optional rooms move Knevelaar so the lane can run past him: Charger room player `(1,2)`, Hooker room player `(2,2)`.
- Each badge sits directly above its own enemy name. The current collision-lift code in `RoomView.PlaceIntentBadges` would push badges higher when names collide; these mockups keep the badge with its enemy.
- Rendered from the real layout and colours in `GameRoot.cs`, `RoomView.cs`, `CardView.cs`, `SlotView.cs`, `TooltipStyle.cs`, `GameEngine.cs`, `data/cards.json`, `data/balance.json` and `translations/en.json`. Icons are rasterized from the repo SVGs. Open Sans and Gelasio stand in for Godot's fallback font and the tooltip serif. These are 2D redraws, not screenshots from a running build.

## Open choices for Laurens

- Move badge: shown as move arrow + the move step count (`2`), same badge size. The alternative is the move arrow icon only (no number), so no one reads it as damage.
- Archer attack badge icon: uses the existing `damage` (sword) icon, because that is the icon the game's LineAttack intent uses today. A dedicated arrow icon would be new art.
- Hooker tooltip banner: uses the pull yellow (`#6b5112` banner, `#ffd24a` icon tile) to match its lane. `TooltipStyle.cs` has no Pull entry and would fall back to grey-blue (`#2c3a52` / `#8b97a8`).
- Lane colours follow the current warning cells: red for damage lanes, yellow for the pull diagonal.
