# Nachtrit — visual concept

## Concept

**Nachtrit (Night Ride)** turns Cardomancer into an 18th-century Limburg chapbook woodcut: a band of
riders on flying bucks crosses a pale moon, and Knevelaar walks a hand-printed board toward a distant
church spire. The whole game is **ink on parchment under a deep midnight sky**.

- **Palette:** stamp-black ink (`#16110c`), bone and parchment paper (`#f4e8c8`, `#e7d5ab`), deep
  midnight blues (`#070c17` → `#22365a`), pale moon cream, and **one strong vermilion accent**
  (`#c8381d`) used for wax seals, rarity marks, the End Turn button, number stamps, wounds and the lit
  church window.
- **Board and background:** the old 3D test room is replaced by a 2D woodcut scene drawn in code. A
  skewed, cross-hatched 6x6 board sits on the heath under a starry sky with drifting cloud bands, a
  cratered moon, four flying bucks (three carry riders), a gallows with crows, a dead tree and a
  church spire with a red-lit window. Ash embers rise over the heath.
- **Actors:** Knevelaar is a side-on figure in a long coat, wide-brimmed hat with a vermilion feather
  and a glowing lantern; the Ghoul and the ragged, feathered Carrion Ghoul are hunched, clawed cut-out
  figures with vermilion eyes. Corpses are bone piles. Health bars are inked banners with bone (player)
  or vermilion (enemy) fill. When two actors share a cell the view leans them apart and lifts the
  enemy nameplate so both stay readable.
- **Cards:** bone paper with a deckled edge, crooked hand-printed frame, a dark art “window” with a
  moon, cross-hatching and a vermilion halo, stamp-black text, a small printer’s mark, and a rarity
  seal stamped in the lower-right corner: plain ink mark (Common), single vermilion ring (Uncommon),
  double-ring vermilion seal with rays and a red inner frame (Rare).
- **Slots:** inked niches with a faint buck skull waiting in an empty bay, a nailed parchment “Slot N”
  plaque and an enhancement seal column (wax-seal circle with the charge count).
- **Piles and buttons:** draw and discard piles are stacked card backs with a buck seal; End Turn is a
  vermilion seal slab, Preview Turn and overlay buttons are parchment slips.
- **Tooltips:** torn chapbook pages pinned to the board with vermilion pins. The main tooltip has a
  blackletter display title, inked effect strips with stamped seal icons, vermilion number stamps,
  bold keywords and a wax-sealed rarity ribbon. The side reminder panel is a second pinned page with
  dashed hand-ruled dividers and a small red diamond. Tooltips stay above the card and on screen.
- **Animation feel:** slides, lunges, flashes, drag and drop, preview, slot lift and pulse timings are
  unchanged. Ink splats, crow feathers, dust puffs, pulsing slot glow, a breathing moon halo, drifting
  riders, twinkling stars and rising embers sell the print. Card hover now stamps a vermilion frame.
- **Rule, data and text preservation:** `core/`, `data/`, `translations/en.json` and `tests/` are not
  changed. All wording, tooltip and reminder text stays the same.

## Fonts and licences

All fonts ship in `assets/fonts/` with their licence files and are loaded at runtime
(`FontFile.LoadDynamicFont`); nothing is downloaded at run time.

| Use | Font | Author | Licence | Files |
| --- | --- | --- | --- | --- |
| Titles, End Turn, HUD, emblem | **Pirata One** | Rodrigo Fuenzalida & Nicolás Massi | SIL Open Font License 1.1 | `PirataOne-Regular.ttf`, `PirataOne-OFL.txt` |
| Body text, tooltips, card steps | **Alegreya** (variable, with lining figures enabled) | Huerta Tipográfica | SIL Open Font License 1.1 | `Alegreya-Regular.ttf`, `Alegreya-Italic.ttf`, `Alegreya-OFL.txt` |
| Card names, nameplates, small labels | **IM Fell English SC** | Igino Marini | SIL Open Font License 1.1 | `IMFellEnglishSC-Regular.ttf`, `IMFellEnglish-OFL.txt` |

## How to run

From the repo root:

```sh
dotnet build Cardomancer.csproj
dotnet run --project tests/Cardomancer.Tests.csproj
godot --path . --audio-driver Dummy
```

In a cloud workspace with Godot and Xvfb already provisioned, `source "$HOME/godot_env.sh"` first, then
use `bash tools/playtest/run_playtest.sh` (it drives the core loop with real mouse input).

## What changed

New files:

- `src/Nachtrit.cs` — palette, font loading and every procedural woodcut helper (rough rectangles,
  hatching, buck skull, flying buck, church spire, gallows, pins, torn page, ribbon, stars).
- `src/NachtritBackdrop.cs` — midnight hand panel and inked divider.
- `src/NachtritButton.cs` — hand-printed button with Seal, Parchment and Pile looks.
- `src/NachtritPanel.cs` — torn parchment overlay panel.
- `src/WoodcutEmblem.cs` — start-page emblem: buck skull under the moon flanked by flying bucks.
- `src/RoomActor.cs` — woodcut figures for Knevelaar, Ghoul, Carrion Ghoul and corpses, plus inked
  health plates and nameplates.
- `src/RoomFx.cs` — ink splat, feather, dust and spark particle layer.
- `assets/fonts/` — the three fonts above with their OFL licence files.

Rewritten or restyled:

- `src/RoomView.cs` — replaced the 3D room with a 2D woodcut night scene. The public view API
  (`Sync`, `MoveActorAsync`, `LungeActorAsync`, `FlashActorAsync`, `FlashCorpseAsync`) is kept;
  `CellPosition` and the lunge target are now `Vector2`.
- `src/CardView.cs` — parchment card face, art window, rarity seals, vermilion hover frame.
- `src/SlotView.cs` — inked niche, nailed slot plaque, enhancement seal column, wax-seal drop glow.
- `src/TooltipStyle.cs` — pinned torn-page tooltips, inked effect strips, seal icons, vermilion
  number stamps, wax-seal ribbon footer, dashed reminder dividers.
- `src/AnimationTimings.cs` — colour values only (slot bay, border, glow, drop, card hover).
- `src/IconLibrary.cs` — doc comment updated; unused old rarity colour helper removed.
- `src/GameRoot.cs` — Nachtrit backdrop, HUD/status fonts, buttons, overlays, tooltip fonts and
  reminder text colours, flash colours.
- `assets/icons/*.svg` — all 16 icons redrawn as bold woodcut glyphs (still white, tinted by caller).

## Screenshots

All screenshots are real 1280x720 captures from Godot 4.8 .NET running the game with real mouse
input (Xvfb + lavapipe Vulkan).

| File | Shows |
| --- | --- |
| `01_start_screen.png` | Start page: pinned parchment title sheet, buck-skull emblem, New Run / Resume. |
| `02_new_run.png` | Start of a new run: night board, Knevelaar and both ghouls, 3 slotted moves, full hand. |
| `03_hover_tooltip.png` | Card hover with the main tooltip (Healing Potion) above the hand. |
| `04_hover_sigil_reminder.png` | Sigil hover (Shock Sigil) with main tooltip and side reminder page. |
| `05_drag_in_progress.png` | A hand card dragged over the board; slot bays glow and the held card tilts. |
| `06_preview_turn.png` | Preview Turn replaying the slots from left to right. |
| `07_mid_combat.png` | Mid-combat: Turn 2, four played slots, both enemies beside Knevelaar. |
| `08_enemy_turn.png` | Enemy phase in progress with the status line. |
| `09_win_reward.png` | Win reward page with Common / Uncommon / Rare cards and their rarity marks. |
| `10_result_cleared.png` | Room Cleared result sheet. |

## What was checked

- `dotnet build Cardomancer.csproj`: 0 warnings, 0 errors.
- `dotnet run --project tests/Cardomancer.Tests.csproj`: 29 passed, 0 failed.
- Ran the game with Godot 4.8 .NET on Xvfb with real XTEST mouse input: New Run, hand hover tooltip,
  sigil hover with side reminder panel, drag to slot, drag over board, slot swap, Preview Turn, End
  Turn, enemy phase, reward page, reward choice and Room Cleared sheet. The Godot log had no script
  errors, exceptions or engine errors other than the harmless `xkbcommon` Compose-path note.
- Checked screenshots at 1280x720; each PNG is under 300 KB.

## Known gaps

- Screenshots were taken from a single 1280x720 window; larger windows and other aspect ratios were not
  checked. Overlay panels keep their original fixed positions and sizes.
- The pointer still uses Godot’s built-in pointing-hand cursor; no custom cursor bitmap is shipped.
- Card backs appear only inside the draw and discard pile buttons; there is no standalone card-back
  view or flip animation in the game to restyle.
- Card names on small slotted cards truncate with `...` as before, because the slot card keeps the
  original hand-card shape and scale.
- When several actors share a cell, the view leans them apart and lifts the enemy nameplate. This is
  presentation only and does not touch game state.
- The custom fonts were rendered through Godot’s dynamic font loader; font fallback for glyphs outside
  Latin-1 (for example other future translations) would come from Godot’s fallback font.
