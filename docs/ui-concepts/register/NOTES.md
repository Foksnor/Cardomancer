# Het Register (The Register)

A visual concept for Cardomancer built around 18th-century paperwork and contraband. The Bokkenrijders were remembered through trial records, confessions, bounty notices and lists of stolen goods, so the whole screen is the outlaws' own ledger and a magistrate's dossier at the same time. It is one art direction, not a colour swap: the 3D test room, sprites, cards, slots, buttons, tooltips and overlays were all redrawn.

## The concept

- **Board = inked survey map on cloth.** The 6x6 board is a trapezoid grid drawn on woven, folded linen with a compass rose, a dashed red-thread route, tree sketches, coffee rings and foxing. The route runs through row 3 and ends in a red X at a little inked church on a mound, with a red pennant.
- **Actors = wax seals.** Knevelaar is a faded-blue wax seal, enemies are sealing-red or dark carrion-red seals, and corpses are grey-brown ghost seals. Each has a pinned paper name slip and a tally-bar health strip across its lower rim. Ink splats mark hits and deaths; seals lunge, flash, fade and pop.
- **Cards = permits and tally slips.** Deckled parchment, iron-gall double rule, small corner marks and foxing. The art is a woodcut-style ink stamp block with cream glyph and hatch lines. Rarity is a wax seal at the foot of the card: ochre with one mark for Common, faded blue with ribbons for Uncommon, sealing red with gold ring, ribbons and three marks for Rare. Loose slips in the hand and piles rest at a small deterministic tilt and straighten on hover.
- **Card back.** A leather cover with gilt corners, red thread cross-stitching and a Buckrider seal. Cards dealt from the draw pile leave back-up and turn to their face during the flight.
- **Slots = ledger pockets.** The four active slots are parchment pockets with a double iron-gall rule. Empty pockets show a stitched placeholder, a ghost seal and the handwritten "Empty slot" note. Enhancement is a stamped seal on the right (`No enhancement` typed in small type when empty). Drag glow is an ochre halo with a dashed red-thread outline; drop highlight is a stronger red stamp.
- **Hand, buttons, piles.** The bottom half is a ruled ledger sheet with a red margin line, foxing, a coffee ring, a crossed-out tally and a dark binding strip between map and page. End Turn is a sealing-wax docket, Preview Turn a faded-blue stamp, New Run wax, other buttons dark ink labels. Draw and Discard are pile dockets with their icons. Draw and discard overlays are parchment dossier sheets with the same cards.
- **HUD.** A pinned parchment slip in typewriter face, still showing the unchanged `Turn n / HP a/b / XP n` string.
- **Tooltips = pinned slips.** The main tooltip and side reminder panel are deckled parchment slips held by a wax dab, with a rarity-ink outline, foxing, a folded corner and a stamped rarity footer. Effect lines are muted ink washes with round cream seal icons; reminder entries use ink text and the same seal icons; dividers are stitched lines with a red wax dot. Number badges are now small sealing-wax circles/pills with cream digits.
- **Overlays.** Start, reward, result and pile screens are parchment dossiers with double rules, corner ornaments, a stitched thread edge and a ribboned Buckrider wax seal. The start dossier also has a large title-page crest. The dim layer is warm dark ink rather than cold blue.
- **Motion.** Timings and interaction guards are unchanged. The feel comes from the new visuals: card backs flipping during deals, ink-splat particles on hits and deaths fading in `_Process`, seal lunge offsets in 2D, parchment movement and stamp pulses on slots. `CardBackFlipAt` in `AnimationTimings.cs` is the only new timing value.

All wording stays in `translations/en.json` and is unchanged. Rules, balance, card data and `core/` are unchanged.

## Fonts and licences

All fonts ship in `assets/fonts/` with their licence files. They are loaded at runtime from `res://assets/fonts/`; no runtime downloads.

| Font | Files | Use | Licence |
| --- | --- | --- | --- |
| IM Fell English SC | `IMFellEnglishSC.ttf` | Headings, card names, button labels, overlay titles | SIL Open Font License 1.1, `OFL-IMFellEnglishSC.txt` |
| EB Garamond (variable) + Italic | `EBGaramond.ttf`, `EBGaramond-Italic.ttf` | Tooltip body, card effects, status log, hints; bold via embolden variation | SIL Open Font License 1.1, `OFL-EBGaramond.txt` |
| Courier Prime Regular + Bold | `CourierPrime-Regular.ttf`, `CourierPrime-Bold.ttf` | HUD, name slips, slot labels, pile counts, typewriter notes | SIL Open Font License 1.1, `OFL-CourierPrime.txt` |
| Caveat (variable) | `Caveat.ttf` | Handwritten "Empty slot" margin note | SIL Open Font License 1.1, `OFL-Caveat.txt` |

The existing white SVG icons in `assets/icons/` are kept. `IconLibrary` now rasterizes them directly from the SVG files at runtime (4x scale) and caches `ImageTexture`s, so a fresh clone needs no editor import pass for icons. Rarity colours map to the wax/ink palette.

## How to run

From the repo root with Godot 4.8 .NET and the .NET SDK installed:

```sh
dotnet build Cardomancer.csproj
dotnet run --project tests/Cardomancer.Tests.csproj
godot --path . --audio-driver Dummy    # or just `godot --path .`
```

The build must report 0 warnings and 0 errors. On a cloud Linux box with no X server, `bash tools/playtest/run_playtest.sh` runs the synthetic-mouse smoke loop on Xvfb and writes screenshots to `/tmp/cardo_playtest` (see `tools/playtest/README.md`). Run `godot --headless --path . --import` once only if you want Godot's editor import cache; the game itself loads fonts and icons without it.

To recapture the state screenshots, drive the running game with `tools/playtest/x11_input.py`. Mid-drag shots need a press, stepped motion, a screenshot while the button is held, then release (the smoke tool's `drag` command releases immediately).

## What changed

- `src/RegisterTheme.cs` (new): palette, cached font loader, deterministic noise/deckle helpers, wax seal / ribbon / Buckrider mark / pin / dashed-thread drawing helpers, text and tag helpers, `RegisterBackdrop` (ledger sheet) and `OverlayOrnament` (dossier frame, seal, optional title-page crest).
- `src/RoomView.cs`: replaced the `Node3D` room with a 2D `Control` map on cloth. The public surface used by `GameRoot` (`Sync`, `CellPosition`, `MoveActorAsync`, `LungeActorAsync`, `FlashActorAsync`, `FlashCorpseAsync`) is kept. Adds name-slip avoidance when seals stack vertically, wax token drawing, ink splats and corpse pop.
- `src/CardView.cs`: new parchment face and compact face, woodcut stamp art, wax-seal rarity, loose-paper tilt, card back (`Back` property), deckled shadows and hover/selection feedback. `Hovered`, `Unhovered`, `Clicked`, `HoverEffects` and `HoverLift` behave as before.
- `src/SlotView.cs`: ledger pockets, ghost seal placeholder, handwritten "Empty slot", stamped enhancement seals, thread/ochre drag and drop highlights, stamp pulses. Slot size, bay geometry, clip, hover slide, insert slide and drag back behaviour are unchanged.
- `src/TooltipStyle.cs`: parchment pinned-slip panels, muted ink-wash banners, cream seal icons, ink reminder text, wax-dab number badges, stamped footer, stitched dividers. Layout, wrap widths, badge measuring, plural text, keyword bolding and placement helpers are untouched; only colours, fonts, sizes, margins and drawing changed.
- `src/GameRoot.cs`: 2D map + ledger backdrop + binding strip + HUD slip; stylebox/button palette and tones; dossier overlays and ornaments; fonts for every label; card-back flip flag on draw flights; loose tilt seeds; larger reward cards. All game flow, input guards, drag/drop, reorder, swaps, preview, save/resume, reward and result logic are unchanged.
- `src/IconLibrary.cs`: runtime SVG rasterization and wax/ink rarity colours.
- `src/AnimationTimings.cs`: themed slot/hover colours plus `CardBackFlipAt`; timing constants are unchanged.
- `assets/fonts/`: five font families with OFL texts.
- `docs/ui-concepts/register/`: this note and the screenshots below.

## Screenshots

All PNGs are 1280x720 and under 250 KB, captured from the running Godot 4.8 build on Xvfb (llvmpipe Vulkan) with synthetic mouse input.

| File | What it shows |
| --- | --- |
| `01_start_screen.png` | Start dossier: title, subtitle, hint, wax New Run / ink Resume buttons, Buckrider crest and corner seal. |
| `02_card_backs_deal.png` | New Run deal in progress: card backs flying from the draw docket to the hand. |
| `03_new_run.png` | Start of a run: fresh hand, three slotted permits, one empty ledger pocket, enemies on the map. |
| `04_hover_hand_tooltip.png` | Hovering Echo Sigil: main pinned tooltip above the hand plus side reminder slip (Sigil + Retrigger), badges, bold keywords and divider. |
| `05_hover_slot_tooltip.png` | Hovering Move Forward in slot 1: tooltip above the card with move banner, target text and stamp footer. |
| `06_drag_in_progress.png` | A hand card lifted and tilted mid-drag, with the target slot marked by the dashed red-thread highlight. |
| `07_preview_turn.png` | Mid Preview Turn: "Preview: Ghoul is defeated and leaves a 1 HP corpse." with fading seal, ink splat and the preview status line. |
| `08_mid_combat.png` | Turn 2 combat: played Strike/Strike/Shock Sigil slots, enemies adjacent, health reduced, status "Knevelaar deals 6 damage to Ghoul." |
| `09_enemy_defeated.png` | Both enemies defeated, corpse seals on the map, two Shock charges stamped on slot 4. |
| `10_reward_choice.png` | Victory reward dossier with three larger cards (Heavy Strike, Tactician, Battle Trance) and wax seals. |
| `11_room_cleared.png` | Room Cleared dossier with reward text and New Run wax button. |
| `12_draw_pile.png` | Draw Pile dossier overlay with its cards as loose slips and the Return button. |

The reward-hover tooltip, discard pile overlay and defeat overlay were not saved as separate screenshots; they use the same restyled components.

## Known gaps

- I captured the win path and the Preview Turn, not the 0 HP defeat path. The defeat overlay uses the same dossier panel as Room Cleared with a wax-red title.
- The compact card face in `CardView` is restyled but no current view calls it; it is kept because the existing API has it.
- Cards' loose tilt is cosmetic and based on uid; hit boxes remain unrotated, which is fine at under two degrees.
- The map is designed for the single 6x6 test room. A later continuous level will need the survey map to scroll or change segments; this concept does not add camera/level behaviour.
- Tooltips keep the existing placement rules. A tooltip above a top-left slot can still cover lower slots or the status line while it is open; it stays on screen and off the hovered card.
- Only 1280x720 was visually checked. The project still uses canvas-items stretch with `keep` aspect.
- All screenshots come from synthetic mouse input on a virtual X display, not a human playtest on real hardware. The smoke loop and my manual step sequence both exercised new run, hover tooltips, drag in progress, drop, swaps, Preview Turn, End Turn, enemy phase, reward choice and result overlay.
