#!/usr/bin/env bash
# Start Cardomancer on a private Xvfb display, run a smoke playtest with
# synthetic mouse input, save screenshots, and print the Godot log path.
#
# Usage: bash tools/playtest/run_playtest.sh [output-dir]
# Default output dir: /tmp/cardo_playtest
#
# Needs: Godot 4.8 .NET (built with `dotnet build Cardomancer.csproj`),
# python3, Xvfb and libX11. In the cloud workspace, `source ~/godot_env.sh`
# supplies the paths. See tools/playtest/README.md.

set -eu

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
OUT="${1:-/tmp/cardo_playtest}"
TOOL="$REPO_ROOT/tools/playtest/x11_input.py"

if [ -f "$HOME/godot_env.sh" ]; then
    # shellcheck disable=SC1091
    source "$HOME/godot_env.sh"
fi

if [ -z "${GODOT:-}" ]; then
    if command -v godot >/dev/null 2>&1; then
        GODOT="$(command -v godot)"
    else
        echo "playtest: GODOT is not set and no 'godot' command found. Source ~/godot_env.sh." >&2
        exit 1
    fi
fi
if [ ! -x "$GODOT" ]; then
    echo "playtest: GODOT is not executable: $GODOT" >&2
    exit 1
fi
if ! command -v python3 >/dev/null 2>&1; then
    echo "playtest: python3 is required." >&2
    exit 1
fi

XVFB_BIN=""
for candidate in "$HOME/sysroot/usr/bin/Xvfb-local" "$HOME/sysroot/usr/bin/Xvfb" "$(command -v Xvfb 2>/dev/null || true)"; do
    if [ -n "$candidate" ] && [ -x "$candidate" ]; then
        XVFB_BIN="$candidate"
        break
    fi
done
if [ -z "$XVFB_BIN" ]; then
    echo "playtest: Xvfb not found. Install the xvfb package (or use a cloud workspace with ~/sysroot/usr/bin/Xvfb-local)." >&2
    exit 1
fi

mkdir -p "$OUT"
OUT="$(cd "$OUT" && pwd)"
LOG="$OUT/godot.log"
: > "$LOG"

# Pick a free display number; do not touch displays owned by other chats.
DISPLAY_NUM=""
for n in $(seq 90 130); do
    if [ ! -e "/tmp/.X11-unix/X$n" ] && [ ! -e "/tmp/.X$n-lock" ]; then
        DISPLAY_NUM=":$n"
        break
    fi
done
if [ -z "$DISPLAY_NUM" ]; then
    echo "playtest: no free X display number in :90..:130." >&2
    exit 1
fi

XVFB_PID=""
GAME_PID=""
cleanup() {
    if [ -n "$GAME_PID" ] && kill -0 "$GAME_PID" 2>/dev/null; then
        kill "$GAME_PID" 2>/dev/null || true
        wait "$GAME_PID" 2>/dev/null || true
    fi
    if [ -n "$XVFB_PID" ] && kill -0 "$XVFB_PID" 2>/dev/null; then
        kill "$XVFB_PID" 2>/dev/null || true
        wait "$XVFB_PID" 2>/dev/null || true
    fi
}
trap cleanup EXIT

XKB_DIR="$HOME/sysroot/usr/share/X11/xkb"
XVFB_ARGS=(-screen 0 1280x720x24 -nolisten tcp -noreset)
if [ -d "$XKB_DIR" ]; then
    XVFB_ARGS+=(-xkbdir "$XKB_DIR")
fi
"$XVFB_BIN" "$DISPLAY_NUM" "${XVFB_ARGS[@]}" > "$OUT/xvfb.log" 2>&1 &
XVFB_PID=$!
for _ in $(seq 1 40); do
    [ -e "/tmp/.X11-unix/X${DISPLAY_NUM#:}" ] && break
    sleep 0.1
done
export DISPLAY="$DISPLAY_NUM"

# The serif title font needs a fontconfig that points at the cloud font dir.
if [ -d "$HOME/sysroot/usr/share/fonts" ]; then
    cat > "$OUT/fonts.conf" <<EOF
<?xml version="1.0"?>
<!DOCTYPE fontconfig SYSTEM "fonts.dtd">
<fontconfig>
  <dir>$HOME/sysroot/usr/share/fonts</dir>
  <cachedir>$OUT/fc-cache</cachedir>
</fontconfig>
EOF
    export FONTCONFIG_FILE="$OUT/fonts.conf"
fi

cd "$REPO_ROOT" || exit 1
"$GODOT" --path "$REPO_ROOT" --audio-driver Dummy > "$LOG" 2>&1 &
GAME_PID=$!

chev() { python3 "$TOOL" "$@" >/dev/null; }
shot() { python3 "$TOOL" screenshot "$OUT/$1" >/dev/null; }

if ! python3 "$TOOL" wait-window Cardomancer 30 >/dev/null; then
    echo "playtest: game window did not appear. Godot log: $LOG" >&2
    tail -n 20 "$LOG" >&2
    exit 1
fi
sleep 2
shot 01_start_screen.png

# New run.
chev click 640 494
sleep 3
shot 02_new_run.png

# Hover tooltips in hand and in an active slot.
chev move 386 600
sleep 0.8
shot 03_hover_hand_tooltip.png
chev move 57 480
sleep 0.8
shot 04_hover_slot_tooltip.png

# Drag the first hand card to empty slot 4.
chev drag 386 600 228 610
sleep 1.8
shot 05_hand_to_slot.png

# Drag the slot 4 card back to the board (it returns to the hand).
chev drag 228 610 640 300
sleep 1.8
shot 06_slot_back_to_hand.png

# Drag a hand card onto occupied slot 1 to swap it with the slotted card.
chev drag 376 600 57 480
sleep 1.8
shot 07_swap_slot.png

# Preview Turn, then wait for it to finish and revert.
chev move 1000 300
chev click 1184 606
sleep 1.2
shot 08_preview_turn_mid.png
sleep 8
shot 09_preview_turn_done.png

# End Turn: player slots resolve, then enemies act, then turn 2 begins.
chev click 1184 548
sleep 2
shot 10_end_turn_player.png
sleep 4
shot 11_enemy_turn.png
sleep 5
shot 12_turn_end_after.png

if ! kill -0 "$GAME_PID" 2>/dev/null; then
    echo "playtest: game exited during the run. Godot log: $LOG" >&2
    tail -n 20 "$LOG" >&2
    exit 1
fi

echo "playtest screenshots: $OUT"
echo "Godot log: $LOG"
echo "Error-like log lines (ignore xkbcommon Compose and XIM warnings at startup):"
grep -nE "SCRIPT ERROR|Unhandled|Exception|^ERROR|ERROR:" "$LOG" || echo "  none"
