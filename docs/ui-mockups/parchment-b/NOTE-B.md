# Parchment B: dark parchment UI mockups (4 variants)

Static PNG mockups only. 1920 x 1080 RGB, made for Laurens to judge a visual style before anything gets built. No game code, scenes, data, balance, tests or game assets were changed. The earlier `docs/ui-mockups/kerk*` and `grimdark/` folders and the `agent/ui-mockups-grimdark-a` / `-b` branches are untouched.

Branch: `agent/ui-mockups-parchment-b`  
Folder: `docs/ui-mockups/parchment-b/`

## What came from the reference image

- **Flat parchment fill, no grain.** Every card and tooltip is a clean solid fill. There is no noise, stipple or paper texture. A card has at most one hard-edged flat tonal patch in its lower area and one flat lighter band when highlighted.
- **Layered framing.** Each card has a thin inner border with small corner ornaments, a top title panel and a top-left square icon frame with a simple double edge. The tooltips, slot rail and HUD repeat the same inner-frame + corner-diamond pattern.
- **Soft highlight and shadow instead of outlines.** Cards have a lighter top edge, a slightly darker lower edge and a soft drop shadow. There is no thick black outline on cards, tooltips, panels or buttons. The same idea is used on the HUD, the hand tray and the reward cards.
- **Diamond-ended section rules with small labels.** The HUD, active-slot rail, tooltip headers, reward caption and card faces all use thin rules with small diamond ends. Labels sit on the line (`ACTIVE SLOTS`, `FOES`, `REMINDERS`, and `DAMAGE` / `MOVE` / `HEAL` / `SIGIL` / `CLEAVE` / `RITE` on the cards).
- **Hand-cut card edges and damage.** Each card has a deterministic irregular silhouette: clipped corners, small nicks on the left, right and bottom edges, and a lighter or darker layer behind that shows at those spots. Cards in hand and in the reward row are rotated by 1 to 3 degrees.
- **Faint line-art watermark.** Each card has a low-contrast, same-hue darker line drawing in the lower area (crossed swords, cleave arc, compass rose, flask, flame, bolt, skull or sigil star). It is line art only and stays behind the effect text.
- **Flat pixel-ish icons, few accents.** Icons are flat polygons and arcs with no outline. Each variant uses two bright accents; the rest of the chrome is muted.
- **Darker, grimdark direction.** Aged incense-stained parchment, soot-darkened vellum, iron-gall browns, muted oxblood and tarnished brass. Candle light is a flat highlight tone only (a flat halo plate, a flat light band on the card, a flat lantern flame). No gradients on parchment, no cartoon gold.

## Making the cards read as playing cards

The Loop Ash feedback was that its cards did not read as playing cards. This batch attacks that directly:

- **Playing-card silhouette and indices.** Every card has a top-left double-edge index square with a large rank numeral and a small suit pip (the card's category icon), plus a mirrored copy rotated 180 degrees in the bottom-right corner.
- **Classic card anatomy.** Top title panel, divider with a small rarity gem, framed central art window with one large flat icon, category label on a rule, a large effect line, and a faint watermark/seal in the lower area.
- **Ranks and pips are tied to the real card data.** `Strike` is 6 / sword, `Heal` is 8 / cross, `Move Forward/Left/Right` are 1 / directional arrow, `Flame Sigil` is 1 / flame, `Shock Sigil` is 1 / bolt, `Grave Knowledge` is 4 / skull, `Quick Step` is 2 / double chevron, `Wide Cleave` is 6 / cleave arc, `Heavy Strike` is 9 / sword.
- **Real-size test.** `04_cards_real_size.png` has four cards at 2x on top and all twelve cards at exactly 100 x 170 px below, with a category and rarity legend. At 100 x 170 px the corner rank, title, large icon, effect line and torn silhouette still read. The bottom-right mirrored index is intentionally upside down.

## Screens (same four files in every variant folder)

| File | Content |
| --- | --- |
| `01_combat.png` | Full combat screen. HUD with turn, HP 40/40, a large XP bar at the top and deck count. Four active slots on the left (Move Forward, Move Left, Move Right, Empty slot). Four hand cards at the bottom (Strike highlighted/raised, Move Left, Flame Sigil, Healing Potion). Draw 6 and Discard 2 piles in the bottom corners. End Turn and Preview Turn. Enemy area on the right with Ghoul and Carrion Ghoul, HP plates and intent plates. |
| `02_tooltip.png` | Shock Sigil hovered and raised. Main tooltip centered above it (`Add 1 Shock charge to this slot.`), reminder panel beside it on the right (Sigil and Shock), both in the parchment style. A lower `SHORT TOOLTIPS` strip shows two more main-tooltip examples: `Strike` - "Deal 6 damage." with no reminder, and `Healing Potion` - "Heal 8 HP. Restores health." Number pills are flat filled capsules with no outline. |
| `03_reward.png` | Pick-one-of-three reward screen with Quick Step, Wide Cleave and Heavy Strike side by side. Wide Cleave is highlighted: raised, on a flat halo plate, with a warm/brighter face, a small flat pointer above and an accent rarity caption below. |
| `04_cards_real_size.png` | Dark neutral sheet. Top: Strike, Shock Sigil, Move Forward and Healing Potion at 2x (200 x 340 px). Bottom: all twelve cards at real 100 x 170 px. Category and rarity legends plus a mockup-only footer. |

## Tooltip wording

The tooltip screen uses short, Slay-the-Spire-2-style lines, not long sentences:

- Hovered **Shock Sigil**: main line "Add 1 Shock charge to this slot." Reminders: "Sigil. Adds charges to its own slot." and "Shock. Deals 3 extra damage before the card resolves. Spends 1 charge." (3 is the `balance.json` Shock damage and 1 is the charge cost; both are written with number pills).
- **Strike / damage cards**: "Deal 6 damage." and no reminder entry, because damage is self-explanatory. Cleave cards get a Cleave reminder; Fire/Shock/Retrigger sigils get the Sigil and keyword reminders; Heal cards keep the short "Restores health." note.
- The lower `SHORT TOOLTIPS` strip in `02_tooltip.png` is a style reference added for this mockup, not a second hover state and not a game UI element. It exists so the damage and heal examples can be judged too.
- Number pills are flat light capsules with dark digits and **no outline**.

## Shared content choices

- Card names and effects come from `data/cards.json`, `translations/en.json` and `core/src/CardText.cs`.
- Shown hand/deck cards: Strike, Move Left, Flame Sigil, Healing Potion, Shock Sigil, Grave Knowledge, Cleave, Move Forward, Move Right, Quick Step, Wide Cleave, Heavy Strike.
- Direction icons follow the side-view rule in `docs/vision-and-tasks.md`: Forward is right, Left is up, Right is down, Quick Step is a double right chevron.
- Example values (not balance proposals): Turn 1, HP 40/40, XP 12/30 at Level 1, Ghoul 8/8, Carrion Ghoul 6/6, Draw 6, Discard 2, intent "SHAMBLE 2", deck 12.
- Backdrop: a dark dead forest with a flat eclipse disc, crooked palisade, gnarled trees, flat fog bands, sparse flat motes and a perspective flagstone path. **No church, no building and no steeple.** Actors are flat geometric stand-ins: Knevelaar with a lantern and card fan, Ghoul, Carrion Ghoul.

## The four variants

### 1. `soot-parchment` - soot-stained dark parchment, single rust highlight
Soot-darkened umber cards (`#817462`) with dark ink text, dark umber title bands and bone titles. Art windows are dark umber with bone icons and rust secondary marks. The highlighted card is the **only rust card** (`#b46a44`) with a flat rust halo plate, lighter torn backing (`#e6cda6`) and a deeper rust-umber title band. Chrome is blackened iron-brown with tarnished brass lines. Display face: Almendra Bold; labels: Spectral SC; body/effects: EB Garamond.
Best for: the closest literal take on "soot-stained parchment with one rust highlight card"; the hand's left card and the reward's centre card are the single rust accent.

### 2. `iron-gall` - iron-gall tan with oxblood title panels
Warm iron-gall tan cards (`#b39b79`) with dark iron-gall ink, muted **oxblood title panels** (`#6c2a28`) on every card, oxblood buttons and oxblood footer pill. Accent two is tarnished brass: highlight halo and pointer, icon frames, brass secondary icon details and XP fill. Highlighted card is a lighter tan with a brass halo and brighter oxblood title band. Chrome is dark brown iron with brass rules. Display face: Cinzel; body/effects: EB Garamond.
Best for: the crispest heraldic/dark-academia read; the tan cards feel like old legal vellum and the oxblood title panels are the strongest identity.

### 3. `smoked-vellum` - cold grey smoked vellum with bone frames
Cold grey vellum cards (`#93938b`) with dark charcoal ink, bone torn backing (`#d9d2c2`), bone frames and pale bone titles on slate title panels. Accent one is cold iron-blue (`#77919a`): flat highlight halo, move/damage secondary marks, XP fill and hurt/cold scene tints. Highlighted card is a bone-washed vellum (`#b7b4a7`) with a flat cold halo. Chrome is blue-black iron with bone inner rules. Display face: Cormorant SC Bold; body/effects: EB Garamond.
Best for: the coldest, most restrained look; the high-contrast display face and bone-on-slate title panels feel closest to a grim prayer book. Titles are the most delicate at 100 px, though still legible.

### 4. `blackened-leather` - blackened leather-brown cards with one candle-lit card
Regular cards are dark blackened leather-brown (`#4b3b30`) with bone text, pale brass/candle icons and dark leather title plates. The single highlighted card turns into **candle-lit parchment** (`#cba36b`) with dark ink, a deep oxblood-brown title plate and a flat candle-gold halo plate. Candle glow is used as one flat tone (halo, brass fill, lantern flame), not as a blur or radial gradient. Chrome is warm black leather with tarnished brass rules. Display face: Grenze Gotisch; labels: Spectral SC / Oswald; body/effects: EB Garamond.
Best for: the strongest dark/light contrast and the most "grimdark" mood. The gothic title face is the most characterful; it is slightly less instantly readable than EB Garamond at 100 px, but the effect line and icon carry the meaning.

## Files and how they were made

- 4 variants x 4 PNGs = 16 files, each 1920 x 1080 RGB. File sizes: about 250 to 560 KB.
- Made with a throwaway Python 3 + Pillow script (kept outside the repo, not committed). The full screen was drawn at 2x and downsampled with Lanczos. Cards on `04_cards_real_size.png` were rendered at 3x, reduced to exactly 100 x 170 px and pasted at integer pixels.
- Open-licence (SIL OFL) fonts were used for this mockup only and are not committed: Almendra, Spectral SC, Cinzel, EB Garamond, Cormorant SC, Grenze Gotisch and Oswald.
- No shadow blur is used as a glow. Blur appears only under panels/cards as a soft drop shadow. Parchment and card fills remain flat.

## Rough spots and limits

- Static, fixed content. No animation, hover transitions, resize behaviour or extra states are shown. The combat board and actors are stand-ins, not the final game board.
- Only one hover state is shown (Shock Sigil); the bottom strip in `02_tooltip.png` covers the damage and heal wording without showing their full panels.
- The active-slot mini cards are 46 px wide, so slot card names and effects are repeated as text beside them. Their faces are not meant to be read at that size.
- At 100 x 170 px the small category label above the effect and the bottom-right rotated index are decorative/small; the top-left rank, title, icon and effect line are the readable layer.
- Examples use 12 cards; `data/cards.json` has more. Enemy HP and intent values are made up for the mockup.
- `04_cards_real_size.png` shows only the base (non-highlighted) card style in the real-size row. Highlighted versions appear in the other three screens.
- No light theme, no tooltip for cards without reminders in a full panel, and no reward-opening animation were mocked up.
