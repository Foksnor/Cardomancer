# Heide & Nevel (Heath and Mist) — UI concept

A calm, readable folk-art restyle of Cardomancer, inspired by the Bokkenrijders (Buckriders):
the 18th-century Dutch Limburg and Brabant legend of smugglers who rode flying bucks across
the heath after dark. This is the quiet, storybook side of the legend: mist, heather, candle
light, antlers and cross-stitch. It sets itself apart from a dark woodcut or baroque take by
using a bone-paper base, muted heather purple, moss green, peat brown and one warm ochre accent.

![Mid-combat board](07_mid_combat.png)

## The look

- **Board and backdrop**: the 6×6 board is now layered paper-cut heath. The 3D tiles are sage
  paper with sparse heather and ochre blossoms on a three-layer moss/peat base. Behind it sits a
  2D paper-cut backdrop (heath hills, sparse trees, moon, church spire with one lit window,
  fireflies and drifting fog). A noise-fog shader drifts over the far edge, the tiles and the
  front edge. Fog bands and stars drift slowly in the 2D backdrop.
- **Actors**: painted wooden tokens with a dark disc and a bright folk ring (ochre for Knevelaar,
  pale heather for the ghouls). The player is a walking traveller with a hat, staff and small
  antlers; enemies are antlered shades. Health bars are bone-framed cloth bars with moss fill
  for the player and heather fill for enemies. Deaths end in a small burst of ochre, heather and
  bone petals; lunges overshoot slightly and settle back.
- **Cards**: little painted devotional tiles. Bone face, stitched inner frame, cross-stitch
  corners, an arched folk-art window (moon, heath silhouette and a pictogram), serif name, clean
  sans effect lines, and rarity pips that use moss (common, 1 pip), heather (uncommon, 2 pips)
  and ochre (rare, 3 pips). The same colours carry into tooltip outlines and wax-seal footers.
- **Card backs and piles**: the draw and discard buttons show little card-back stacks. The card
  back is a heather field with an ochre antler emblem and stitched border.
- **Slots**: painted niches cut into the peat panel with stitched frames, a heather sprig for an
  empty slot, ochre drop glow while dragging, and colour-coded enhancement text.
- **Tooltips**: parchment bookplates with a rarity border, stitched frame, corner cross-stitches
  and a small folk divider in the side reminder panel. Effect steps are deep painted ribbons with
  a bright pictogram bead and bone text. Numbers are ochre wax seals with ink digits. Keywords
  stay bold and take a darker heather (or ochre on ribbons) tone. Wording, placement and the
  main-tooltip-plus-side-reminder layout are unchanged.
- **Screens and buttons**: deep night-heath panels with an ochre border, serif headings, a
  moon-and-buck emblem and heather sprigs on the start screen. End Turn is ochre, Preview Turn is
  heather, Resume is moss; pile buttons are peat with card-stack art. The bottom panel has a
  cross-stitch embroidery band along its top edge.
- **Icons**: all 16 pictograms in `assets/icons/` were redrawn as simple rounded folk stamps
  (antlered shade, antlers, walking traveller, tombstone, potion flask, flame, bolt, cards and
  embroidered arrows). They stay single-colour white so every tint still works.

## Palette

| Role | Colour |
| --- | --- |
| Bone paper | `#f4ecd8` |
| Ink | `#241f26` |
| Peat (deep / mid / light) | `#211d20` / `#3a302b` / `#6b5a4a` |
| Moss (deep / mid / light) | `#39493a` / `#5f7a55` / `#8ea57f` |
| Heather (deep / mid / light) | `#4c3a63` / `#7a5f97` / `#a58cbe` |
| Ochre (deep / mid / light) | `#a5772b` / `#d3a045` / `#f0cd85` |
| Mist / fog | `#c7d0c7` / `#dde3da` |

All tokens, fonts and shared drawing helpers live in `src/HeideStyle.cs`.

## Fonts and licences

Both families ship in `assets/fonts/` with their licence files.

- **Fraunces** (variable, headings, card names, tooltips): Copyright 2018 The Fraunces Project
  Authors, SIL Open Font License 1.1 — see `assets/fonts/Fraunces-OFL.txt`.
- **Alegreya Sans** Regular and Bold (body text, numbers, buttons, labels): Copyright 2013 The
  Alegreya Sans Project Authors, SIL Open Font License 1.1 — see
  `assets/fonts/AlegreyaSans-OFL.txt`.

Fonts are loaded at runtime from the repo with `FontFile.LoadDynamicFont`; if a font file is
missing, the code falls back to a system serif or sans. Windows system fonts such as Georgia and
Segoe UI are used only as that fallback. No runtime downloads happen.

## What changed

- `src/HeideStyle.cs` (new): palette, font loading, rounded/stitched/folk drawing helpers and the
  card-back pattern.
- `src/HeideWidgets.cs` (new): 2D paper-cut backdrop with animated fog and fireflies, bottom
  panel with embroidery band, HUD plate, start-screen emblem, pile card-stack art.
- `src/CardView.cs`: tarot-style card faces, rarity pips, arched art window, compact face.
- `src/SlotView.cs`: painted niche, stitched frames, sprig for empty slots, palette enhancements.
- `src/RoomView.cs`: paper-cut tiles, paint accents, fog shader, token actors, bone-framed health
  bars, petal bursts on death.
- `src/TooltipStyle.cs`: parchment tooltip panels, ribbons, icon beads, wax-seal number badges,
  stitched dividers; `TooltipText` gained a keyword colour for parchment/ribbon contrast.
- `src/GameRoot.cs`: backdrop and transparent SubViewport, themed buttons, HUD plate, overlays,
  fonts, flash colours, pile card-stack art, hidden HUD on the start screen.
- `src/AnimationTimings.cs`: palette colours for slots, hover and drop; small death/petal timing.
- `src/IconLibrary.cs`: rarity colours now moss/heather/ochre.
- `assets/icons/*.svg`: all pictograms redrawn in folk style.
- `assets/fonts/*`: Fraunces and Alegreya Sans with OFL licence files.

No changes to `core/`, `data/`, `translations/` or any wording, rules, cost or balance.

## How to run it

```sh
dotnet build Cardomancer.csproj
dotnet run --project tests/Cardomancer.Tests.csproj
godot --path .            # or open the project and press Play
```

If you run Godot from a terminal without the editor, run `godot --headless --import --path .`
once first so the SVG icons and `.import` files are imported into `.godot/` (the same as any
fresh clone of the repo). In the cloud workspace, `source "$HOME/godot_env.sh"` and
`bash tools/playtest/run_playtest.sh` work as before; all mouse coordinates are unchanged.

## Screenshots

All 1280×720 PNG, taken from the running game with real mouse input through Xvfb.

| File | Shows |
| --- | --- |
| `01_start_screen.png` | Start screen: emblem, title, New Run, disabled Resume. |
| `02_new_run.png` | Start of a fresh run (dealt hand, starting slots, enemies). |
| `03_hover_tooltip_and_reminder.png` | Slot card hover: main tooltip with number badges, bold keywords, rarity seal, plus the side reminder panel. |
| `04_sigil_hover_reminder.png` | Shock Sigil hover: main tooltip plus the sigil/slot side reminder panel. |
| `05_drag_in_progress.png` | A hand card held in mid-drag with slot drag glow and hand reflow. |
| `06_preview_turn.png` | Preview Turn mid-animation with a lifted slotted card and preview status. |
| `07_mid_combat.png` | Mid-combat state: enhanced slots (Fire, Shock, Retrigger), damaged player, enemies and a corpse. |
| `08_enemy_phase.png` | Enemy phase lunge and damage moment. |
| `09_turn_end_after.png` | End-of-turn moment: turn resolved, saved, new hand dealt. |
| `10_draw_pile_overlay.png` | Draw pile overlay showing all three rarities and the card faces. |
| `11_reward_overlay.png` | Reward choice after clearing the room. |
| `12_room_cleared.png` | Room cleared result overlay. |

The fresh-run screenshots (`01`, `02`) come from a plain New Run. `03`–`12` come from mid-run
and near-victory states loaded through the normal Resume button using a temporary save file
for the test room (the save was deleted afterwards; nothing in the repo or game was changed to
fake those states).

## What was checked

- `dotnet build Cardomancer.csproj`: 0 warnings, 0 errors.
- `dotnet run --project tests/Cardomancer.Tests.csproj`: 29 passed, 0 failed.
- `tools/playtest/run_playtest.sh` smoke run: New Run, hand and slot hover, drag hand to empty
  slot, drag slot card back to the hand, swap hand card with a slotted card, Preview Turn, End
  Turn through the enemy phase. The Godot log has no game errors (only the known harmless
  xkbcommon/XIM startup lines).
- Extra Xvfb session with real input: hover on a slot with the side reminder, sigil hover,
  drag-in-progress capture, preview, end turn, draw pile overlay, reward overlay, room cleared
  overlay. Log clean.

## Known gaps

- The board is still the 3D 6×6 test-room camera. The heath diorama is layered 2D art plus 3D
  tiles/fog, so the camera still tilts the grid as before; there are no 3D trees or props yet.
- The heather blossoms on tiles and the fog are decorative and fixed in place; they do not
  change per room or per seed.
- Actor name labels can overlap when a ghoul stands on the player's cell (existing layout
  behaviour, not introduced here).
- The cards are always shown face-up; the card back only appears on the draw/discard pile art.
- Small slot enhancement text is 9 px and uses the mist colour on dark peat for contrast; it is
  meant to be secondary to the card face.
- No custom OS cursor image was added; cards still use the pointing-hand cursor.
- The title, reward and result overlays use the same panel size and button positions as before
  so the playtest coordinates did not change; the emblem is the main visual addition there.
