# Kerk in Kaarslicht — static UI mockups

Concept and style preview for the baroque Kerk direction, 1280x720 PNG.
Scope: **looks only**. No game code, scenes, data or balance were changed for this set.

## Style

Dark, heavy, ornamented baroque church. Not cozy.

- **Tooltip and side reminder panel**: kept exactly as the Kerk tooltip look. Lamplit dark oak plaque, warm outer glow, double gilt border, chamfered corners, keystone diamond, Pirata One title, enamel effect banner with icon tile, gold number medallions, key words in bold, rarity pill on the bottom edge, side reminder panel in the same plaque language.
- **Backdrop**: painted church interior drawn in code. Stone masonry with joints and cracks, rib vault, clustered columns, rose window, leaded stained-glass lancets, organ pipes, a niche with a praying statue, candle racks with wax drips, hanging banners, light shafts, warm haze and drifting motes.
- **Board**: worn marble and stone tiles with veins, cracks, grime and bevels, a red and black inlaid marble border ring with gilt diamonds, a damask runner, candle glow pools and a stone dais.
- **Chrome, HUD and buttons**: carved oak console and retables with grain, velvet and damask fields, gold bead lines, filigree corners, rosettes and rivets. The HUD is an engraved brass plaque with a raised frame and a recessed cartouche. Buttons are embossed plaques (oak, ruby, violet) with bevels, highlights and rivets.
- **Cards**: reliquary plates. Velvet damask body, layered gold and bead frames, corner filigree, illuminated capitals in the title band, a pointed stained-glass art window with lead lines and a medallion icon, a faceted gem medallion at the crown for rarity, wear and scratches. Card backs carry an oxblood and gold sun medallion.
- **Slots**: carved gothic oak niches with a stone back, a hooded praying-monk relief in empty slots, velvet backing when occupied, a slot-number cartouche, an enhancement side plate and a brass sconce with a candle.
- **Overlays**: start, reward, room cleared and pile views use a dimmed carved frame with gothic pediment, crest, candelabra or fluted pilasters over the same velvet and gold language.

## Files

| File | Shows |
| --- | --- |
| `01_start_screen.png` | Title screen: velvet and damask plaque, gothic pediment with crest, buck crest, Pirata One title, ruby New Run and oak Resume plaques, candelabra, dimmed church behind. |
| `02_new_run.png` | Fresh run: HUD brass plaque, painted nave and board, four active slots (three move cards, one empty niche with relief), hand of seven reliquary cards, Draw and Discard plaques, End Turn and Preview Turn. |
| `03_hover_card_tooltip.png` | Hand hover on Strike: raised card with warm halo and the main Kerk tooltip only (title, crimson damage banner with damage icon and gold 6 medallion, target line, Common pill). |
| `04_hover_sigil_reminder.png` | Hand hover on Shock Sigil: main tooltip plus the side reminder panel on the right. |
| `05_mid_combat.png` | Turn 2: four slots filled (Strike, Cleave, Move Right, Strike), enemy pair adjacent, player lunge and status line "Knevelaar deals 4 damage to Ghoul." |
| `06_reward_choice.png` | Victory reward page over the dimmed church: velvet field, damask, gold bead frame, crest, candelabra, three reward cards with rarity gems. |
| `07_room_cleared.png` | Room Cleared plaque: pediment and crest, gilt ornament rule and rosette, ruby New Run button. |
| `08_draw_pile.png` | Draw pile overlay: violet velvet and damask field, fluted pilasters, pediment and crest, grid of compact reliquary cards. |

## How these were made

- `01`, `02`, `04`, `05`, `06`, `07`, `08` are 1280x720 frames of the working Kerk visual build (still uncommitted on `agent/ui-kerk`), kept as static images here.
- `03` is composited: the base is the same fresh-run frame as `02`; the raised Strike card is taken from the real hand card; the tooltip plaque is drawn as SVG with the game's own fonts (Pirata One, Cinzel, EB Garamond), colours, icon (`damage.svg`) and measured geometry, then rendered to PNG.

## Rough spots

- Pixel-built, not a live UI: content is fixed. The images do not resize, scroll or animate.
- `03` is a composite. The hovered Strike card reuses the normal card frame, not a brighter hover frame, and the hand shows three Strikes and no Healing Potion.
- In `05` two enemy nameplates ("Ghoul" and "Carrion Ghoul") crowd each other on the board.
- `01` and `08` come from a slightly earlier build pass than `03`/`05`, so very small details (for example the hand-card hover and the overlay glow steps) can differ a little between shots.
- The backdrop is a painted 2.5D layer behind the board, not a 3D church interior.
- Rendering and captures were made on Linux under Xvfb with software Vulkan; Windows was not checked.
