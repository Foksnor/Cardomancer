#!/usr/bin/env python3
"""Drive the Cardomancer window on an X display and save screenshots.

Uses only the Python standard library, the X11 unix socket (XTEST fake input)
and libX11 (XGetImage for screenshots). Run it with the display from
tools/playtest/run_playtest.sh, or point DISPLAY at your own Xvfb/X server.
"""

import argparse
import ctypes
import ctypes.util
import os
import socket
import struct
import sys
import time
import zlib


# --------------------------------------------------------------------------- XTEST

class XTest:
    def __init__(self, display: str):
        num = display.split(":")[-1].split(".")[0]
        path = "/tmp/.X11-unix/X" + num
        self.sock = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
        self.sock.connect(path)
        # Setup request: little endian, protocol 11.0, no auth.
        self.sock.sendall(b"l\x00" + struct.pack("<HHHH", 11, 0, 0, 0) + b"\x00\x00")
        hdr = self._recv(8)
        if hdr[0] != 1:
            raise RuntimeError("X11 setup failed on " + path)
        extra = struct.unpack("<H", hdr[6:8])[0] * 4
        if extra:
            self._recv(extra)
        # QueryExtension("XTEST").
        name = b"XTEST"
        pad = (-len(name)) % 4
        length = (8 + len(name) + pad) // 4
        self.sock.sendall(struct.pack("<BBHH2x", 98, 0, length, len(name)) + name + b"\x00" * pad)
        rep = self._recv(32)
        if rep[0] != 1 or rep[8] == 0:
            raise RuntimeError("XTEST extension is not available on " + display)
        self.opcode = rep[9]

    def _recv(self, n: int) -> bytes:
        buf = b""
        while len(buf) < n:
            chunk = self.sock.recv(n - len(buf))
            if not chunk:
                raise RuntimeError("X11 connection closed")
            buf += chunk
        return buf

    def _fake(self, event_type: int, detail: int = 0, x: int = 0, y: int = 0):
        # XTestFakeInput: 36 bytes. Event types: 4 press, 5 release, 6 motion.
        req = struct.pack("<BBHBBHII8xhh8x", self.opcode, 2, 9,
                          event_type, detail, 0, 0, 0, int(x), int(y))
        self.sock.sendall(req)

    def move(self, x: int, y: int):
        self._fake(6, 0, x, y)

    def button(self, press: bool, button: int = 1):
        self._fake(4 if press else 5, button)

    def close(self):
        self.sock.close()


# --------------------------------------------------------------------------- libX11

def _load_x11():
    candidates = [
        "libX11.so.6",
        ctypes.util.find_library("X11"),
        os.path.expanduser("~/sysroot/usr/lib/x86_64-linux-gnu/libX11.so.6"),
        "/usr/lib/x86_64-linux-gnu/libX11.so.6",
        "/usr/lib64/libX11.so.6",
    ]
    for path in candidates:
        if not path:
            continue
        try:
            lib = ctypes.CDLL(path)
            break
        except OSError:
            continue
    else:
        raise RuntimeError("libX11.so.6 not found. Source ~/godot_env.sh or install the X11 libraries.")
    lib.XOpenDisplay.restype = ctypes.c_void_p
    lib.XOpenDisplay.argtypes = [ctypes.c_char_p]
    lib.XDefaultRootWindow.restype = ctypes.c_ulong
    lib.XDefaultRootWindow.argtypes = [ctypes.c_void_p]
    lib.XQueryTree.argtypes = [ctypes.c_void_p, ctypes.c_ulong,
                               ctypes.POINTER(ctypes.c_ulong), ctypes.POINTER(ctypes.c_ulong),
                               ctypes.POINTER(ctypes.POINTER(ctypes.c_ulong)), ctypes.POINTER(ctypes.c_uint)]
    lib.XFetchName.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.POINTER(ctypes.c_char_p)]
    lib.XFree.argtypes = [ctypes.c_void_p]
    lib.XSync.argtypes = [ctypes.c_void_p, ctypes.c_int]
    lib.XSetInputFocus.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_int, ctypes.c_ulong]
    return lib


class _XImage(ctypes.Structure):
    _fields_ = [
        ("width", ctypes.c_int), ("height", ctypes.c_int),
        ("xoffset", ctypes.c_int), ("format", ctypes.c_int),
        ("data", ctypes.POINTER(ctypes.c_ubyte)), ("byte_order", ctypes.c_int),
        ("bitmap_unit", ctypes.c_int), ("bitmap_bit_order", ctypes.c_int),
        ("bitmap_pad", ctypes.c_int), ("depth", ctypes.c_int),
        ("bytes_per_line", ctypes.c_int), ("bits_per_pixel", ctypes.c_int),
        ("red_mask", ctypes.c_ulong), ("green_mask", ctypes.c_ulong), ("blue_mask", ctypes.c_ulong),
    ]


class XScreen:
    def __init__(self, display: str):
        self.lib = _load_x11()
        self.display = display
        self.d = self.lib.XOpenDisplay(display.encode())
        if not self.d:
            raise RuntimeError("Cannot open X display " + display)
        self.root = self.lib.XDefaultRootWindow(self.d)

    def window_titles(self):
        root = self.root
        rr, pr = ctypes.c_ulong(), ctypes.c_ulong()
        children = ctypes.POINTER(ctypes.c_ulong)()
        count = ctypes.c_uint()
        self.lib.XQueryTree(self.d, root, ctypes.byref(rr), ctypes.byref(pr),
                            ctypes.byref(children), ctypes.byref(count))
        titles = []
        for i in range(count.value):
            wid = children[i]
            name = ctypes.c_char_p()
            if self.lib.XFetchName(self.d, wid, ctypes.byref(name)) and name.value:
                titles.append((wid, name.value.decode("utf-8", "replace")))
                self.lib.XFree(name)
        if children:
            self.lib.XFree(children)
        return titles

    def wait_window(self, title: str, timeout: float):
        end = time.time() + timeout
        while time.time() < end:
            for wid, name in self.window_titles():
                if title.lower() in name.lower():
                    # No window manager is running in Xvfb, so focus the game window explicitly.
                    # Without this the first synthetic click can be eaten by focus change.
                    self.lib.XSetInputFocus(self.d, wid, 2, 0)
                    self.lib.XSync(self.d, 0)
                    return wid, name
            time.sleep(0.25)
        raise RuntimeError("No window with title containing %r after %.0fs" % (title, timeout))

    def screenshot(self, path: str, width: int, height: int):
        self.lib.XSync(self.d, 0)
        self.lib.XGetImage.restype = ctypes.POINTER(_XImage)
        self.lib.XGetImage.argtypes = [ctypes.c_void_p, ctypes.c_ulong, ctypes.c_int, ctypes.c_int,
                                       ctypes.c_uint, ctypes.c_uint, ctypes.c_ulong, ctypes.c_int]
        self.lib.XDestroyImage.argtypes = [ctypes.POINTER(_XImage)]
        img = self.lib.XGetImage(self.d, self.root, 0, 0, width, height, 0xFFFFFFFF, 2)
        if not img:
            raise RuntimeError("XGetImage failed")
        im = img.contents
        bpl = im.bytes_per_line
        bpp = max(1, im.bits_per_pixel // 8)
        raw = ctypes.string_at(im.data, bpl * height)
        rows = bytearray()
        for y in range(height):
            off = y * bpl
            row = raw[off:off + width * bpp]
            rgb = bytearray(width * 3)
            rgb[0::3] = row[2::bpp]
            rgb[1::3] = row[1::bpp]
            rgb[2::3] = row[0::bpp]
            rows += b"\x00" + rgb
        self.lib.XDestroyImage(img)

        def chunk(tag: bytes, data: bytes) -> bytes:
            return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

        png = b"\x89PNG\r\n\x1a\n"
        png += chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
        png += chunk(b"IDAT", zlib.compress(bytes(rows), 6))
        png += chunk(b"IEND", b"")
        os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
        with open(path, "wb") as f:
            f.write(png)


# --------------------------------------------------------------------------- commands

def main():
    parser = argparse.ArgumentParser(description="Send mouse input to an X display and save screenshots.")
    parser.add_argument("--display", default=os.environ.get("DISPLAY", ":99"))
    sub = parser.add_subparsers(dest="cmd", required=True)

    p = sub.add_parser("wait-window", help="wait for a window whose title contains the given text")
    p.add_argument("title", nargs="?", default="Cardomancer")
    p.add_argument("timeout", nargs="?", type=float, default=30.0)

    p = sub.add_parser("screenshot", help="capture the root window to a PNG")
    p.add_argument("path")
    p.add_argument("--width", type=int, default=1280)
    p.add_argument("--height", type=int, default=720)

    p = sub.add_parser("move", help="move the mouse pointer")
    p.add_argument("x", type=int)
    p.add_argument("y", type=int)

    p = sub.add_parser("click", help="move and click the left mouse button")
    p.add_argument("x", type=int)
    p.add_argument("y", type=int)
    p.add_argument("--button", type=int, default=1)

    p = sub.add_parser("drag", help="press, move in steps, and release the left mouse button")
    p.add_argument("x1", type=int)
    p.add_argument("y1", type=int)
    p.add_argument("x2", type=int)
    p.add_argument("y2", type=int)
    p.add_argument("--steps", type=int, default=15)
    p.add_argument("--hold", type=float, default=0.15, help="seconds to hold before moving")

    args = parser.parse_args()

    if args.cmd == "wait-window":
        screen = XScreen(args.display)
        wid, name = screen.wait_window(args.title, args.timeout)
        print("window %d: %s" % (wid, name))
        return

    if args.cmd == "screenshot":
        screen = XScreen(args.display)
        screen.screenshot(args.path, args.width, args.height)
        print("screenshot:", args.path)
        return

    xt = XTest(args.display)
    try:
        if args.cmd == "move":
            xt.move(args.x, args.y)
            time.sleep(0.2)
        elif args.cmd == "click":
            xt.move(args.x, args.y)
            time.sleep(0.15)
            xt.button(True, args.button)
            time.sleep(0.08)
            xt.button(False, args.button)
            time.sleep(0.2)
        elif args.cmd == "drag":
            xt.move(args.x1, args.y1)
            time.sleep(0.25)
            xt.button(True, 1)
            time.sleep(args.hold)
            steps = max(1, args.steps)
            for i in range(1, steps + 1):
                x = args.x1 + (args.x2 - args.x1) * i // steps
                y = args.y1 + (args.y2 - args.y1) * i // steps
                xt.move(x, y)
                time.sleep(0.03)
            time.sleep(0.2)
            xt.button(False, 1)
            time.sleep(0.25)
    finally:
        xt.close()


if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        print("x11_input: " + str(exc), file=sys.stderr)
        sys.exit(1)
