# Levels

A level lives in `levels/<id>.json`. The game loads `res://levels/<id>.json` when you resume a save, so the JSON `id` must match the file name. `LevelCatalog` refuses a file whose id does not match.

## Slot fields

Each slot in `slots` has:

| Field | Used by the game | Meaning |
| --- | --- | --- |
| `type` | yes | Room type of the segment. Must match the segment's `RoomType`. |
| `segment` | yes | Path of the segment scene, for example `res://segments/combat_inside_a.tscn`. The game loads exactly this scene. |
| `shift` | yes | Rows the segment moves down (positive) or up (negative). |
| `padding` | yes | Filler columns added before the slot when the seam rows differ. |
| `fixed` | no | Authoring only. The builder uses it when you reroll a slot. |
| `seed` | no | Authoring only. The builder uses it to pick a segment for a random slot. |

`fixed` and `seed` only drive the builder's reroll. The built level is stored in `segment`, and changing `fixed` or `seed` does not change the level the game loads.

## Segment scenes

A segment is a scene whose root uses `src/SegmentScene.cs`. The root fields are `SegmentId`, `RoomType`, `Theme`, `EntryRows`, `ExitRows`, `Columns` and `Markers`.

- There are 6 rows. Tile tokens are `E0` (empty), `F0` / `F2` (floor, optional height) and `W0` (wall). Height is 0 to 20, and an empty cell must be `E0`.
- `Markers` use `name@column,row`, for example `ghoul@4,2` or `chest@3,4`. An enemy marker name must exist in `data/cards.json` `enemyTemplates`. `chest` is a non-blocking marker.
- Entry rows must be floor in the first column and exit rows must be floor in the last column.

## Camera and active cells

The camera is perspective at main's room position and angle, with a 32 degree vertical field of view. Mid-level the play row shows `LevelRules.DefaultViewColumns` (18) columns, `playerX-1` to `playerX+16`, so the player sits on the left side of the view. The camera follows the player and clamps at both level ends: the view edges stay inside the room slab, so no background shows past the room at the play row, and the play row still shows 18 columns of the level there. This holds only when the room is at least as wide as the view (18 columns or more). On a narrower level (17 columns or fewer) the camera centres on the room instead: all play-row columns stay in view and the background shows on both sides of the room at the play row. The range `playerX-1` to `playerX+16` only holds mid-level on the play row. Perspective makes the visible columns differ per row: far rows show more columns and near rows show fewer.

A cell counts as on screen only when its centre is really drawn in the room viewport. The room view tests each cell with the actual `Camera3D` and installs that test on the layout, and gameplay uses it for acting, targeting, cleave, blocking and corpses. Because the test projects the real camera for the cell's row, the distance at which an enemy acts depends on its row: on far rows an enemy attacks from farther ahead, on near rows from closer. Enemies and corpses outside the view are hidden and take no part in the turn: they do not act, are not targeted and do not block movement.

## End of a level

A level run is won when the player stands on the exit column: the last column of the last segment. Enemies do not need to be defeated. The player can always walk a level without enemies to its exit.

## Saves

Saves use version 2. Version 1 saves are rejected with the message that they are no longer supported; start a new run.
