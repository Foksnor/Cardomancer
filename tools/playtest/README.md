# Playtest tools

Tools for a playtester chat to run Cardomancer in a cloud workspace and drive it with mouse input. No game code is changed by these tools.

## What it needs

- Godot 4.8 .NET and the .NET SDK, already built from the repo root: `dotnet build Cardomancer.csproj`.
- `python3` (standard library only).
- `Xvfb` and `libX11.so.6` (for screenshots and window lookup).
- In the Freebuff cloud workspace, `source "$HOME/godot_env.sh"` provides Godot, dotnet, `~/sysroot/usr/bin/Xvfb-local` and `libX11.so.6`. Nothing else needs to be installed.
- On a machine without Xvfb: install the `xvfb` package and the X11 client libraries (`libx11-6`).

## Run the smoke playtest

From the repo root:

```sh
source "$HOME/godot_env.sh"
dotnet build Cardomancer.csproj
dotnet run --project tests/Cardomancer.Tests.csproj
bash tools/playtest/run_playtest.sh
```

Output goes to `/tmp/cardo_playtest` (or pass another folder as the first argument):

- `01_start_screen.png` ... `12_turn_end_after.png`: screenshots.
- `godot.log`: the Godot log; the script prints this path and scans it for errors.
- `xvfb.log` and `fonts.conf`: display and font config for the run.

The script starts its own Xvfb on a free display in `:90..:130`, starts the game with `--audio-driver Dummy`, clicks New Run, hovers a hand card and a slot card, drags a hand card to an empty slot, drags that slot card back to the board (returns to hand), swaps a hand card onto an occupied slot, runs Preview Turn, and runs End Turn through the enemy turn. It then stops the game and Xvfb.

The script only drives the fixed core loop on the 1280x720 test room. A PR that adds a reward screen or changes layout needs extra steps. Use `x11_input.py` directly for those.

## Drive a running game with your own steps

Start Xvfb and the game yourself (or keep one running in a terminal with `DISPLAY=:99`). On the cloud workspace use `Xvfb-local` with the `-xkbdir` flag, because plain `Xvfb` fails to build the keymap there:

```sh
source "$HOME/godot_env.sh"
"$HOME/sysroot/usr/bin/Xvfb-local" :99 -screen 0 1280x720x24 -nolisten tcp \
  -xkbdir "$HOME/sysroot/usr/share/X11/xkb" -noreset &
DISPLAY=:99 "$GODOT" --path . --audio-driver Dummy > /tmp/godot_playtest.log 2>&1 &
DISPLAY=:99 python3 tools/playtest/x11_input.py wait-window Cardomancer 30
DISPLAY=:99 python3 tools/playtest/x11_input.py screenshot /tmp/shot.png
DISPLAY=:99 python3 tools/playtest/x11_input.py click 640 494
DISPLAY=:99 python3 tools/playtest/x11_input.py move 386 600
DISPLAY=:99 python3 tools/playtest/x11_input.py drag 386 600 228 610
```

Set `FONTCONFIG_FILE` to a fonts.conf that points at `$HOME/sysroot/usr/share/fonts` if the title font is missing (the smoke script writes one for you).

`wait-window` gives focus to the game window. Without a window manager the first synthetic click can be eaten by the focus change if the window is not focused first, so run `wait-window` before the first click or send a second click.

Mouse coordinates for the 1280x720 layout:

| Target | Position |
| --- | --- |
| New Run button | click `640 494` |
| End Turn button | click `1184 548` |
| Preview Turn button | click `1184 606` |
| First hand card | around `386 600` (cards step right by about 113 px) |
| Active slots | slot 1 `57 480`, slot 2 `209 480`, slot 3 `57 608`, slot 4 `209 608` |

## What works in the cloud

- Launching Godot 4.8 .NET on Xvfb with llvmpipe Vulkan: works.
- Screenshots via XGetImage on the root window: works, 1280x720 PNG.
- Real mouse input via XTEST (`move`, `click`, `drag`) through a pure-Python X11 socket client: works. Hover tooltips, New Run, drag hand to slot, swap hand with a slotted card, drag a slot card back to the board, Preview Turn, End Turn and the enemy turn all react correctly.
- Keyboard input is not implemented in `x11_input.py`; the current game loop uses mouse only.
- Harmless startup log lines: `xkbcommon: ERROR: couldn't find a Compose file`, `WARNING: ... XIM ...`, and `libdbus-1.so.3: cannot open shared object file`. These are not game errors.
- No reward screen appears in the current test room during the smoke loop. If a PR adds or changes rewards, play the extra steps with `x11_input.py` and check screenshots.
