# Combat telegraphs: readable enemy attacks on the board

Static 1280x720 mockups for the combat telegraph changes on branch `agent/telegraph-mockups`. Mockups only: no game code, data, scenes or tests were changed.

Same combat screen as the current prototype: 6x6 board, 2x2 Active Slots, hand, End Turn and Preview Turn, grimdark palette, tooltip frame, card faces, HUD and fonts unchanged. Only the telegraph visuals, the badges (icon + number), the enemy tooltip and the test room lineup differ.

## Arrow style

The telegraph is now one arrow plus one hit square, for all three enemies:

- The thin warning line is an arrow that points in the attack direction.
- The arrow starts at the attacker and continues past the cell where the attack hits or stops. It no longer ends at the hit cell.
- The arrowhead sits at the far edge of the grid in the attack direction, on the last cell or just past it. In row 2 it sits at the left edge of the grid, past cell `(0,2)`. In the Hooker diagonal it sits at the top-left corner of the grid, past cell `(0,0)`.
- Only the hit/stop cell is a filled square. It has a strong fill and a clear bright edge. All other cells in the lane are plain, with no fill and no edge.
- Colour rule: red means damage (Archer, Charger) and yellow means pull (Hooker).

## Blocker rule

The attack still stops at the first body in its path: a living enemy, the player, or a corpse. That body's cell is the hit/stop cell, shown as the single filled square. Nothing is painted past it. The arrow continues past the hit cell to the grid edge only to show the attack direction; its far part is fainter in variant B.

- Aim turn: the Archer's red hit square is the corpse cell `(2,2)`. Cells `(4,2)`, `(3,2)`, `(1,2)` and `(0,2)` are plain. The red arrow runs left from the Archer, through the corpse cell, and points at the left grid edge past `(0,2)`.
- Charger room: the red hit square is Knevelaar's cell `(1,2)`. Cells `(2,2)` and `(0,2)` are plain. The red arrow runs left from the Charger, through Knevelaar's cell, and points at the left grid edge past `(0,2)`.
- Hooker room: the yellow hit square is Knevelaar's cell `(2,2)`. Cells `(3,3)`, `(1,1)` and `(0,0)` are plain. The yellow arrow runs up-left from the Hooker, through `(3,3)` and Knevelaar's cell, and points at the top-left corner of the grid past `(0,0)`.

### Arrow variants

- Variant A: the arrow has the same strength the whole way, from the attacker to the arrowhead past the hit cell.
- Variant B: the arrow is full strength from the attacker up to and including the hit cell, then fainter past the hit cell. The direction still shows without suggesting the range goes further.

Screens `01` to `06` use variant B (recommended). `07_arrow_variant_a.png` and `08_arrow_variant_b.png` compare A and B on the same Archer room, so Laurens can pick.

## Icons

The Rush and Hook badges no longer use the generic move icons. Both use icons from [GameIcons.net](https://game-icons.net), CC BY 3.0. The source SVGs are too detailed to read at badge size, so each one is redrawn for the badge as a solid one-colour silhouette. The badge keeps the same 20px icon tile + number style as the other badges. The redrawn icon stays in the same 14x14 icon box as the current icons, uses more of that box (less empty padding), and does not get bigger than the other badge icons. The same redrawn icon replaces the old one in the tooltip title bar icon tile on the Charger and Hooker tooltips.

- Rush (Charger badge): Delapouite's "charging-bull", source <https://raw.githubusercontent.com/game-icons/icons/master/delapouite/charging-bull.svg>, page <https://game-icons.net/1x1/delapouite/charging-bull.html>. The raw icon has an eye, hatching, muscle lines, extra leg and hoof detail and ground marks that turn to mud at 14px. The redrawn icon is a solid silhouette that keeps the big shoulder hump, the lowered head with its muzzle down, the two forward horns and one braced front leg. No thin lines.
- Hook (Hooker badge): Lorc's "fishing-hook", source <https://raw.githubusercontent.com/game-icons/icons/master/lorc/fishing-hook.svg>, page <https://game-icons.net/1x1/lorc/fishing-hook.html>. The raw icon has a thin double curve, a small inner loop and fine line work that fills in at 14px. The redrawn icon keeps the eye ring, the thick shank, the bottom U curve, the inward-leaning point and the outer barb. It uses fewer, thicker strokes and drops the inner loop and fine detail. No hatching.

Credit lines for the game credits (CC BY 3.0, <https://creativecommons.org/licenses/by/3.0/>):

- Charging bull by Delapouite, CC BY 3.0, GameIcons.net.
- Fishing hook by Lorc, CC BY 3.0, GameIcons.net.

## Files

- [`01_aim_default.png`](01_aim_default.png) - default aim turn, variant B. The Archer at `(5,2)` has locked its aim. The corpse cell `(2,2)` is the only filled square: strong red fill with a bright edge. The red arrow runs left from the Archer, is full strength through the corpse cell, then fainter past it to the arrowhead at the left grid edge. Badges are icon + number only: sword `4` on the Archer, move arrow `2` on each Ghoul. Test room lineup: two Ghouls and one Archer.
- [`02_aim_hover.png`](02_aim_hover.png) - hovering the Archer, variant B. The corpse cell keeps its strong fill and bright edge in the brighter hover colour; all other cells stay plain. The arrow is unchanged. The tooltip sits next to the Archer in the game's tooltip style: `ARROW`, damage banner, `Shoots along this row for 4.`, `Common`.
- [`03_move_turn.png`](03_move_turn.png) - move turn, unchanged. The Archer's next action is a move, so only its badge shows (move arrow `2`). No painted square and no arrow.
- [`04_preview_turn.png`](04_preview_turn.png) - Preview Turn replay, variant B. The single bright hit square on the corpse cell and the red arrow show, the Archer keeps its sword `4` badge, the status line reads `Preview: Archer fires down its line.` and the buttons are disabled, as in a real turn replay.
- [`05_charger_room.png`](05_charger_room.png) - optional Charger test room, variant B. Charger at `(3,2)` rushes left along row 2 for 6. The red hit square is Knevelaar's cell `(1,2)`; cells `(2,2)` and `(0,2)` are plain. The red arrow is full strength from the Charger through Knevelaar's cell, then fainter past it to the arrowhead at the left grid edge. Charger badge: redrawn charging-bull icon `6`. Hover tooltip: `RUSH`, `Rushes down this row for 6.`, with the redrawn charging-bull icon in the banner tile.
- [`06_hooker_room.png`](06_hooker_room.png) - optional Hooker test room, variant B. Hooker at `(4,4)` hooks up-left along the diagonal for 2. The yellow hit square is Knevelaar's cell `(2,2)`; cells `(3,3)`, `(1,1)` and `(0,0)` are plain. The yellow arrow is full strength from the Hooker through `(3,3)` and Knevelaar's cell, then fainter past it to the arrowhead at the top-left corner of the grid. Hooker badge: redrawn fishing-hook icon `2`. Hover tooltip: `HOOK`, `Pulls the first target 2 cells closer.`, with the redrawn fishing-hook icon in the banner tile.
- [`07_arrow_variant_a.png`](07_arrow_variant_a.png) - comparison screen, arrow variant A. Same aim turn and layout as `01_aim_default.png`. The red arrow has the same strength the whole way, from the Archer to the arrowhead past the corpse cell. The corpse cell is still the only filled square.
- [`08_arrow_variant_b.png`](08_arrow_variant_b.png) - comparison screen, arrow variant B. Same aim turn and layout as `01_aim_default.png`. The red arrow is full strength up to and including the corpse cell, then fainter past it to the arrowhead. The corpse cell is still the only filled square.
- [`09_hook_icon.png`](09_hook_icon.png) - Hooker room with the new redrawn fishing-hook badge and tooltip tile, plus a zoomed strip in the top-left corner. The strip shows the old grapple icon, the raw fishing-hook rendered at badge size, and the redrawn fishing-hook side by side in the same 20px badge tile, zoomed x5 with the actual 1x tile under each.
- [`10_rush_icon.png`](10_rush_icon.png) - Charger room with the new redrawn charging-bull badge and tooltip tile, plus the same zoomed strip: old sprint icon, raw charging-bull at badge size, and the redrawn charging-bull in the same 20px badge tile, zoomed x5 with the actual 1x tile under each.
- [`11_icon_strips.png`](11_icon_strips.png) - icon read check on a dark background. Both redrawn icons sit in the 20px badge tile at badge size (1x) next to the current icons and the raw sources, for Hook and Rush. Each is also shown zoomed x8 so Laurens can check what reads at a glance.

## Notes

- The corpse at `(2,2)` is kept on the lane to show the blocker rule: it now stops the Archer's attack and is the hit square. The test room lineup itself is two Ghouls and one Archer.
- The optional rooms move Knevelaar into the lane so the stop can be shown: Charger room player `(1,2)`, Hooker room player `(2,2)`.
- Each badge sits directly above its own enemy name. The current collision-lift code in `RoomView.PlaceIntentBadges` would push badges higher when names collide; these mockups keep the badge with its enemy.
- Rendered from the real layout and colours in `GameRoot.cs`, `RoomView.cs`, `CardView.cs`, `SlotView.cs`, `TooltipStyle.cs`, `GameEngine.cs`, `data/cards.json`, `data/balance.json` and `translations/en.json`. Badge and tooltip icons use the redrawn GameIcons.net silhouettes listed above; the raw and old icons in the comparison strips are rasterized from the GameIcons.net SVGs and taken from the previous mockups. Open Sans and Gelasio stand in for Godot's fallback font and the tooltip serif. These are 2D redraws, not screenshots from a running build.

## Open choices for Laurens

- Arrow variant: `01_aim_default.png` and screens `02` to `06` use variant B (recommended: full strength to the hit cell, fainter past it). `07_arrow_variant_a.png` shows variant A (same strength the whole way), and `08_arrow_variant_b.png` shows variant B, both on the same Archer room as `01`.
- Hooker tooltip banner: uses the pull yellow (`#6b5112` banner, `#ffd24a` icon tile) to match its lane. `TooltipStyle.cs` has no Pull entry and would fall back to grey-blue (`#2c3a52` / `#8b97a8`).
- Lane colours: red for damage lanes (Archer, Charger), yellow for the pull diagonal (Hooker).
