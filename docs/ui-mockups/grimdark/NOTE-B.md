# Grimdark UI mockups, variants 6 to 10 (set B)

Static mockups only. 1280 x 720 PNG, looks only. No game code, scenes, data or balance were changed.
Branch `agent/ui-mockups-grimdark-b`, folder `docs/ui-mockups/grimdark/`. Variants 1 to 5 live in the other chat; `docs/ui-mockups/kerk*` is untouched.

## Shared rules

- **Backdrop and board are placeholders**: a plain dark soot / stone texture and a 6 x 6 grid of dark slabs with thick grout, Knevelaar and two Ghouls. No scene, no buildings, no church.
- **Every UI element has a thick black outline, a textured frame band and a textured interior**: HUD plaque, 4 slot boxes, hand tray, Draw and Discard plaques, End Turn and Preview Turn, tooltip, reminder panel, reward panel.
- **Tooltips** keep the Het Register direction (aged paper slips with ink text, pinned over the board) but the paper is darker, dirtier and stained. The main tooltip sits above the hovered card with one effect line from the game data, a target line, an inline icon badge and the rarity footer. The reminder panel sits beside it with a REMINDER header and keyword badges (Sigil, Shock, `1` charge).
- **Cards** keep the clean structure from Kerk v2: thick frame, title band, art panel with one big bold flat icon, big effect line, a colour wash per card type, a rarity gem on the top edge. Title and effect use heavy fonts and auto-fit: long names go to two lines so the real hand size (100 x 170) stays readable.
- Card type colour wash: damage, move, heal, fire, shock, corpse/XP. Rarity gem: Common (steel/bone), Uncommon (dull gold), Rare (dried blood red).
- Game wording: TURN 1, HP 40/40, XP 0, ACTIVE SLOTS, Draw 6, Discard 0, END TURN, PREVIEW TURN, Victory - Choose a Reward Card, card names and effect text from `data/cards.json`, `translations/en.json` and `core/src/CardText.cs`.

## Files (same 4 in every variant folder)

| File | Shows |
| --- | --- |
| `01_combat.png` | Board placeholder with Knevelaar, Ghoul and Carrion Ghoul; HUD (TURN 1, HP 40/40, XP 0); 4 slots (Move Forward, Move Left, Move Right, one Empty slot); hand of 7 (Strike, Move Left, Cleave, Flame Sigil, Shock Sigil, Healing Potion, Grave Knowledge); Draw 6 and Discard 0; END TURN and PREVIEW TURN. |
| `02_tooltip.png` | Hover on Shock Sigil (card raised): main tooltip above it plus the REMINDER side panel. |
| `03_reward.png` | Victory reward screen with Quick Step (Uncommon), Wide Cleave (Rare), Heavy Strike (Uncommon) at 1.9x over a dimmed board. |
| `04_cards_real_size.png` | Dark neutral sheet: 4 cards at 2x (Strike, Shock Sigil, Move Forward, Healing Potion), all 12 cards at real hand size (100 x 170) in one row, type colour and rarity gem legends. |

## The 5 variants

### 6. `gallows-iron`
Rusted iron gallows. Frames are pitted dark steel with orange-brown rust bloom, bolt heads at the corners and a hanging chain across the hand tray and reward panel. Panel interiors are coarse hemp / rope weave. Accents are dried blood red (END TURN, dividers, Common/Rare ink) and dull brass. Cards are dark rusted steel plates: bone title, bone effect line, bone icon on a muted colour wash, heavy black outline. Tooltip paper is stained brown parchment in a rusted iron frame.

### 7. `charcoal-woodcut`
Grim black ink woodcut. Frames are scratched charcoal black with thick ink borders and ink dashes; panel interiors are torn, stained grey-brown paper with black ink text and a thin inner ink rule. Sparse dried-blood red on END TURN, the REMINDER divider diamond and rule. Cards are rough dirty paper with a thick black frame, black woodcut title (IM Fell English SC), black block-print icon on a dull colour wash, black effect line and ink scratches. Tooltip and reminder are greyer, dirtier paper slips on an ink-black border.

### 8. `crypt-obsidian`
Black obsidian. Panels and frames are chamfered black glass with sharp cut corners, thin cold pale edge lines, no glow, smoky cracked dark interiors and small dried-gold corner pins. Silver-grey labels (Cinzel, tracked), tarnished gold XP and slot header. Cards are black glass with a pale grey icon and bone text on dark smoked colour washes. Tooltip paper is smoky grey parchment in an obsidian frame; badges and rules use tarnished red and gold.

### 9. `tombstone-slate`
Carved slate slabs. Cold grey slate frames with deep incised V-grooves (dark groove plus pale lip), chipped edges, moss and grime speckle, and rusted iron rivets. Panel interiors are dark mottled slate with pale engraved text. Cards use a lighter slate body, a dark carved title plate with pale engraved title, a big pale embossed icon with a dark offset shadow, dark carved effect text and a dark-slate wash behind the icon. Tooltip paper is grey-brown parchment in a mossy slate frame.

### 10. `pyre-ember`
Scorched pyre. Blackened charred-wood frames and coal-dark panel interiors with dull ember-orange cracks along borders and seams, soot and cinder specks. Accents are ember orange and ash white. Cards are ash-grey textured paper with burnt edges and soot, a blackened charred title plate with ash-white title (Oswald), bold black icon on a dark ember colour wash, bold black effect line; damage uses deep dark red. Tooltip paper is ash-stained parchment with burnt edges in a charred frame.

## How these were made

A throwaway Python script (Pillow + numpy, not committed) draws everything procedurally at 2560 x 1440 and downsamples to 1280 x 720: fbm noise textures (iron with rust, hemp weave, charred wood, slate with moss, cracked obsidian, stained paper, soot backdrop), flat polygon icons, and text with open-licence fonts (Cinzel, Grenze Gotisch, Oswald, IM Fell English SC, EB Garamond, Special Elite). PNGs are saved as 256-colour dithered images (about 0.7 to 0.8 MB each).

## Readability check

At 100 x 170 (`04_cards_real_size.png`) every card shows the big flat icon, the title and the effect line. Long names (Move Forward, Shock Sigil, Healing Potion, Grave Knowledge, Heavy Strike, Wide Cleave) switch to two lines. The type reads from the wash colour and icon shape alone; rarity reads from the gem shape and colour.

## Rough spots

- Static mockups, fixed content: no animation, no hover states besides the one shown, no resize.
- The board, actors and backdrop are deliberately plain placeholders.
- One tooltip state only (Shock Sigil). Other tooltips (damage, move, heal, corpse) use the same component and wording in the code, but no PNG shows them.
- Title and effect text are auto-fitted per variant, so sizes differ slightly between short and long cards. Stone/glass grain behind small text adds noise; the effect lines stay strong, the small captions (No enhancement, Common) are weaker.
- Slot mini cards are drawn at 0.60 scale; their titles are only just legible at full screen.
- HP, XP, turn and pile numbers are example values taken from the Kerk v2 mockups.
- The tooltip can cover part of the status line in `02_tooltip.png`, as in the earlier mockups.
