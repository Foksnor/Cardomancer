# Combat telegraphs: readable enemy attacks on the board

Static 1280x720 mockups for the combat telegraph changes on branch `agent/telegraph-mockups`. Mockups only: no game code, data, scenes or tests were changed.

Same combat screen as the current prototype: 6x6 board, 2x2 Active Slots, hand, End Turn and Preview Turn, grimdark palette, tooltip frame, card faces, HUD and fonts unchanged. Only the telegraph visuals, the badges (icon + number), the enemy tooltip, the lane stop rule and the test room lineup differ.

## Blocker rule

A lane now stops at the first body in its path: a living enemy, the player, or a corpse. The body's cell is painted, and nothing is painted beyond it. In the recommended stop style, the thin warning line also stops at the body, and the body's cell gets a slightly stronger fill and a brighter edge so the hit point stands out.

- Aim turn: the Archer's red lane in row 2 runs from `(4,2)` through `(3,2)` and stops at the corpse at `(2,2)`. `(1,2)` and `(0,2)` are plain, and the thin line ends at the corpse.
- Charger room: the red lane stops at Knevelaar at `(1,2)`, so `(0,2)` is plain.
- Hooker room: the yellow lane stops at Knevelaar at `(2,2)`, so `(1,1)` and `(0,0)` are plain.

`07_stop_line_only.png` and `08_stop_cells_only.png` show the two other stop styles side by side with `01_aim_default.png`, so Laurens can pick.

## Icons

The Rush and Hook badges no longer use the generic move icons. Both use icons from [GameIcons.net](https://game-icons.net), CC BY 3.0, rasterized from the white transparent SVG and recoloured to the badge palette. The badge keeps the same 20px icon tile + number style as the other badges, and the same new icons replace the old ones in the tooltip title bar icon tile on the Charger and Hooker tooltips.

- Rush (Charger badge): Lorc's "sprint", <https://game-icons.net/1x1/lorc/sprint.html>. Credit: Sprint icon by Lorc, CC BY 3.0, GameIcons.net. It reads clearly at badge size, so the "bull" fallback was not used.
- Hook (Hooker badge): Lorc's "grapple", <https://game-icons.net/1x1/lorc/grapple.html>. Credit: Grapple icon by Lorc, CC BY 3.0, GameIcons.net. The "meat-hook" fallback was not used.

## Files

- [`01_aim_default.png`](01_aim_default.png) - default aim turn, recommended stop style. The Archer at `(5,2)` has locked its aim. The red cells and the thin warning line stop at the corpse at `(2,2)`; the corpse's cell gets a stronger red fill and a brighter edge. The cells `(1,2)` and `(0,2)` beyond the corpse are plain. Badges are icon + number only: sword `4` on the Archer, move arrow `2` on each Ghoul. Test room lineup: two Ghouls and one Archer.
- [`02_aim_hover.png`](02_aim_hover.png) - hovering the Archer, recommended stop style. The lane cells `(4,2)`, `(3,2)` and `(2,2)` brighten and get a light edge; the corpse's cell keeps the stronger fill and brighter edge. The line stops at the corpse. The tooltip sits next to the Archer in the game's tooltip style: `ARROW`, damage banner, `Shoots along this row for 4.`, `Common`.
- [`03_move_turn.png`](03_move_turn.png) - move turn. The Archer's next action is a move, so only its badge shows (move arrow `2`). No painted lane and no warning line.
- [`04_preview_turn.png`](04_preview_turn.png) - Preview Turn replay, recommended stop style. The stopped lane, warning line ending at the corpse and brightened hover marks show, the Archer keeps its sword `4` badge, the status line reads `Preview: Archer fires down its line.` and the buttons are disabled, as in a real turn replay.
- [`05_charger_room.png`](05_charger_room.png) - optional Charger test room, recommended stop style. Charger at `(3,2)` rushes left along row 2 for 6. The red lane covers `(2,2)` and stops at Knevelaar at `(1,2)`; `(0,2)` is plain and the line ends at Knevelaar. Knevelaar's cell gets the stronger fill and brighter edge. Charger badge: sprint icon `6`. Hover tooltip: `RUSH`, `Rushes down this row for 6.`, with the sprint icon in the banner tile.
- [`06_hooker_room.png`](06_hooker_room.png) - optional Hooker test room, recommended stop style. Hooker at `(4,4)` hooks up-left along the diagonal for 2. The yellow lane covers `(3,3)` and stops at Knevelaar at `(2,2)`; `(1,1)` and `(0,0)` are plain and the line ends at Knevelaar. Knevelaar's cell gets the stronger yellow fill and brighter edge. Hooker badge: grapple icon `2`. Hover tooltip: `HOOK`, `Pulls the first target 2 cells closer.`, with the grapple icon in the banner tile.
- [`07_stop_line_only.png`](07_stop_line_only.png) - comparison screen, line-only stop. Same aim turn as `01`. Only the thin warning line stops at the corpse; the red cells still paint past it to the board edge, including `(1,2)` and `(0,2)`. The corpse's cell has the normal red fill, with no stronger fill or brighter edge.
- [`08_stop_cells_only.png`](08_stop_cells_only.png) - comparison screen, cells-only stop. Same aim turn as `01`. Only the red cells stop at the corpse (with the stronger red fill and brighter edge on the corpse's cell); the thin warning line still runs past the corpse to the board edge.

## Notes

- The corpse at `(2,2)` is kept on the lane to show the new blocker rule: it now stops the Archer's lane. The test room lineup itself is two Ghouls and one Archer.
- The optional rooms move Knevelaar into the lane so the stop can be shown: Charger room player `(1,2)`, Hooker room player `(2,2)`.
- Each badge sits directly above its own enemy name. The current collision-lift code in `RoomView.PlaceIntentBadges` would push badges higher when names collide; these mockups keep the badge with its enemy.
- Rendered from the real layout and colours in `GameRoot.cs`, `RoomView.cs`, `CardView.cs`, `SlotView.cs`, `TooltipStyle.cs`, `GameEngine.cs`, `data/cards.json`, `data/balance.json` and `translations/en.json`. Icons are rasterized from the repo SVGs plus the two GameIcons.net SVGs listed above. Open Sans and Gelasio stand in for Godot's fallback font and the tooltip serif. These are 2D redraws, not screenshots from a running build.

## Open choices for Laurens

- Stop style: `01_aim_default.png` (recommended: cells and line stop at the corpse, corpse cell gets stronger fill and brighter edge), `07_stop_line_only.png` (line only stops) or `08_stop_cells_only.png` (cells only stop). Screens `02` to `06` use the recommended style.
- Hooker tooltip banner: uses the pull yellow (`#6b5112` banner, `#ffd24a` icon tile) to match its lane. `TooltipStyle.cs` has no Pull entry and would fall back to grey-blue (`#2c3a52` / `#8b97a8`).
- Lane colours follow the current warning cells: red for damage lanes, yellow for the pull diagonal.
