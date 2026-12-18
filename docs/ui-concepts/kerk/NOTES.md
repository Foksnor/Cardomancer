# Kerk in Kaarslicht (Church in Candlelight)

A visual concept variant for Cardomancer, built on branch `agent/ui-kerk`.
The Bokkenrijders legend is staged as a dark baroque trial inside a night church:
carved oak, cold stone, aged brass and gold leaf, deep crimson and violet, stained glass and warm candlelight.

## Concept

- **Board**: a candlelit cathedral nave. The backdrop is a painted-vector apse with leaded stained-glass lancets, a rose window, columns, altar candles and violet incense haze. Knevelaar's starting row is a crimson runner with gilt borders. The 6x6 stone floor sits in front as a transparent 3D layer, with 3D candles, flickering light, drifting ember motes and a slow handheld camera sway.
- **Actors**: reliquary tokens. Knevelaar has a warm gold halo and gold ring; enemies get crimson halos and oxblood rings. Corpses are pale bone tokens with a violet dust glow. Names are set in engravings-style Cinzel with heavy dark outlines.
- **Cards**: reliquary plates. Dark lacquered oak body, double gilt frame, a pointed-arch stained-glass icon window, a wax-seal rarity gem at the crown (aged ivory for Common, emerald for Uncommon, amethyst for Rare), engraved Cinzel names and EB Garamond effect rows. Card backs are an oxblood-and-gilt stained-glass design shown on the draw/discard pile buttons.
- **Slots**: candlelit choir-stall niches. Carved oak housings, gothic arched openings, warm light from the niche floor, a gilded slot-number rule and a small flickering candle sconce on each side pilaster.
- **Console / HUD**: a carved oak panel with plank seams, gilded top moulding, carved niche shadows, warm light pooling behind the hand, and an oak-and-gilt HUD plaque. Buttons are oak, oxblood (End Turn, New Run) or violet (Preview Turn) with brass borders and soft shadows.
- **Tooltips**: lamplit plaques. Dark oak fill, warm outer glow, double gilt/rarity border, corner fleurons and a keystone diamond. Effect rows are enamel plaques with octagonal jewel icon tiles; numbers are gilt medallions with dark engraved digits; bold keywords use EB Garamond bold. The side reminder panel uses the same plaque language with diamond-centred dividers. Rarity footer is a wax-seal pill.
- **Motion and mood**: 3D candle flicker, slow camera sway, actor idle bob, drifting motes, pose-lift and pulse on played cards, gold preview status text (Preview Turn remains the same flow), and the existing drag, reorder, swap, slide and fly animations.

No game rules, card data, balance, inputs or wording were changed. All translated strings and tooltip text come from `translations/en.json` unchanged.

## Fonts and licences

All fonts ship in `assets/fonts/` with their licence files. They are SIL Open Font License 1.1 fonts from the Google Fonts repository.

| Font | Use | Licence |
| --- | --- | --- |
| **Pirata One** (`assets/fonts/pirataone/PirataOne-Regular.ttf`) | Blackletter display titles: start screen title, tooltip titles, reward/result/pile headings | `assets/fonts/pirataone/OFL.txt` |
| **Cinzel** variable (`assets/fonts/cinzel/Cinzel-Variable.ttf`) | Engraved capital-style headings: card names, buttons, HUD, slot labels, actor nameplates, overlay subtitles | `assets/fonts/cinzel/OFL.txt` |
| **EB Garamond** variable (`assets/fonts/ebgaramond/EBGaramond-Variable.ttf`) | Body text: card effect rows, status line, tooltip body and overlay hints | `assets/fonts/ebgaramond/OFL.txt` |

All other art is authored in the repo:

- `assets/textures/nave_backdrop.svg`: procedural cathedral-nave backdrop (vector, gradients, leaded glass panes, columns, candles, haze).
- `assets/icons/card_back.svg`: card back for the pile buttons.
- `assets/icons/actor_glow.svg`: soft halo behind 3D actor tokens.
- `assets/icons/buck.svg`: antlered buck crest for the start plaque.
- `src/KerkStyle.cs`: palette, font loader, shared procedural ornaments (glow, diamonds, wax seals, gilt rules, gothic arches, corner fleurons, candles) and `KerkChrome` for the carved-oak console.

No runtime downloads. No HTML or external renderer.

## How to run it

From the repo root:

```sh
dotnet build Cardomancer.csproj
dotnet run --project tests/Cardomancer.Tests.csproj
godot --path . --audio-driver Dummy
```

If Godot has not imported the new assets yet, run `godot --headless --path . --import` once after checkout. `.import` files for the fonts, texture and new icons are committed.

The usual playtest tooling still drives the game; the New Run button stays at the same place. Click `New Run`, hover cards for tooltips, drag cards to slots, use Preview Turn and End Turn as before.

## What changed

- `src/KerkStyle.cs` (new): palette, font loaders, ornament helpers and `KerkChrome`.
- `src/GameRoot.cs`: nave backdrop behind a transparent 3D viewport, `KerkChrome`, themed buttons (`Oak`, `Ember`, `Violet`), themed HUD/status/slot labels, pile card-back icons, overlay and result/reward styling, font choices, preview status colour.
- `src/CardView.cs`: full reliquary card face and compact face, wax-seal rarity, stained-glass arch window, ornamented frames and hover glow.
- `src/SlotView.cs`: carved choir-stall niche drawing, candle sconce animation, themed labels and highlights.
- `src/RoomView.cs`: transparent 3D layer, stone floor, crimson runner, 3D candle clusters with flicker, ember motes, camera sway, haloed actor tokens, themed health bars and nameplates.
- `src/TooltipStyle.cs`: lamplit tooltip plaques, gilt/rarity borders and fleurons, enamel banners, jewel octagon icon tiles, gilt number badges, wax-seal footer, diamond dividers, EB Garamond body.
- `src/IconLibrary.cs`: rarity colours tied to the wax-seal palette.
- `assets/fonts/`, `assets/textures/nave_backdrop.svg`, `assets/icons/{card_back,actor_glow,buck}.svg`: new assets plus import files.

## What was checked

- `dotnet build Cardomancer.csproj`: 0 warnings, 0 errors.
- `dotnet run --project tests/Cardomancer.Tests.csproj`: 29 passed, 0 failed.
- Ran the game at 1280x720 under Xvfb with software Vulkan (Godot 4.8 .NET) and drove real mouse input through `tools/playtest/x11_input.py`:
  - start screen and New Run,
  - hover a hand card (Shock Sigil) with the main tooltip and the side reminder panel both on screen,
  - drag a hand card to the empty fourth slot (including a held mid-drag screenshot),
  - Preview Turn (played card lifts and pulses, gold preview status, then real state is restored),
  - End Turn through the enemy phase and back to a second turn,
  - swap a hand card onto an occupied slot,
  - play an attack in mid-combat (Strike with Shock charges defeats the Ghoul, leaving a corpse),
  - defeat both enemies, choose a reward card and see the Room Cleared overlay.
- Godot log scan after the run: no `SCRIPT ERROR`, exceptions or `InputGuard` warnings. The only error-like line is the harmless Xvfb `xkbcommon` include-path message.

## Screenshots

All shots are real 1280x720 captures from the final branch in this folder.

1. `01-start-screen.png`: start plaque with buck crest and Pirata One title.
2. `02-new-run.png`: start of a new run, opening hand, four active slots and enemies.
3. `03-hover-sigil-and-reminder.png`: Shock Sigil hover with main tooltip and side reminder panel.
4. `04-drag-in-progress.png`: a hand card held over the empty fourth slot, drag ghost, niche glow and slot highlight visible.
5. `05-preview-turn.png`: Preview Turn replaying a played card; status line carries the Preview prefix in gold.
6. `06-end-of-turn.png`: after the round resolves; hand redrawn, enemies closing in, Shock x1 on slot 4.
7. `07-mid-combat-attack.png`: Strike lifted from slot 4, Shock spent, 6 damage to the Ghoul.
8. `08-combat-enemy-phase.png`: Ghoul defeated into a corpse during the enemy phase.
9. `09-victory-reward.png`: Victory reward choice with three reliquary cards and their wax-seal rarities.
10. `10-room-cleared.png`: Room Cleared plaque after choosing the reward.

## Known gaps and notes

- The 3D board is still the single test room from `main`; the church is a visual nave backdrop and lighting treatment, not new level geometry or a new game mode.
- Actor nameplates can still overlap when two tokens line up in depth; their offsets and font size were reduced to make this less frequent, but not eliminated.
- The top-level backdrop is a vector painting, not a 3D environment, so the camera sway moves the 3D floor, candles and actors over a fixed painted apse. That is intentional for this concept, but it is a 2.5D composite rather than a true 3D church.
- The reward and result panels use the shared plaque style and a divider, but do not yet have bespoke large corner art or stained-glass surrounds.
- The fonts cover Latin text. Other languages would need their own font fallback; only `en.json` exists today.
- The visual check was done on Linux with Xvfb and llvmpipe software Vulkan. Windows rendering (the project's normal desktop target) was not run in this environment.
- No audio was added or changed. No new tests were added because no rules, data or text changed; the existing 29 headless tests cover the rules.
