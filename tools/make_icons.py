"""Draws the default pace note icon set.

Usage (needs Pillow):  python3 tools/make_icons.py PaceNoteAssets/default

Each icon is a dark tile with a curved arrow showing the corner's direction and tightness, coloured
by severity, plus the call ("3", "HP", ...) underneath. Patterson numbers: 6 = fastest, 1 = slowest.
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont

SIZE = 384
SS = 4  # supersampling for smooth edges
FONT = "/System/Library/Fonts/Supplemental/DIN Condensed Bold.ttf"
FALLBACK_FONT = "/System/Library/Fonts/Supplemental/Arial Bold.ttf"

# key: (label, sweep degrees, radius in units of the lead-in length, accent colour)
SHAPES = {
    "6":  ("6",  25, 3.2, (110, 200, 255)),
    "5":  ("5",  42, 2.1, (80, 220, 150)),
    "4":  ("4",  60, 1.5, (190, 230, 70)),
    "3":  ("3",  80, 1.05, (255, 212, 50)),
    "2":  ("2",  100, 0.75, (255, 150, 40)),
    "1":  ("1",  118, 0.5, (255, 95, 50)),
    "Sq": ("SQ", 90, 0.08, (255, 60, 70)),
    "Ac": ("AC", 135, 0.3, (255, 60, 70)),
    "Hp": ("HP", 180, 0.42, (255, 60, 70)),
    "":   ("",   90, 0.7, (235, 235, 235)),  # generic "L" / "R"
}


def arrow_path(sweep_deg, radius, lead=1.0, exit_len=0.55, steps=48):
    """Right-turning path in unit space, y up: straight lead-in, arc, short exit."""
    pts = [(0.0, 0.0), (0.0, lead)]
    sweep = math.radians(sweep_deg)
    cx, cy = radius, lead  # arc centre to the right of the lead-in
    for i in range(1, steps + 1):
        a = math.pi - sweep * i / steps
        pts.append((cx + radius * math.cos(a), cy + radius * math.sin(a)))
    hx, hy = math.sin(sweep), math.cos(sweep)  # heading after the arc
    ex, ey = pts[-1]
    pts.append((ex + hx * exit_len, ey + hy * exit_len))
    return pts, (hx, hy)


def draw_icon(key, direction, path):
    label, sweep, radius, accent = SHAPES[key]
    s = SIZE * SS
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    # Tile.
    m = 10 * SS
    d.rounded_rectangle([m, m, s - m, s - m], radius=48 * SS, fill=(16, 18, 24, 215),
                        outline=accent + (255,), width=7 * SS)

    # Arrow geometry, mirrored for left turns.
    pts, (hx, hy) = arrow_path(sweep, radius)
    flip = -1 if direction == "L" else 1
    pts = [(x * flip, y) for x, y in pts]
    hx *= flip

    head_len, head_w = 0.42, 0.62
    tip = (pts[-1][0] + hx * head_len, pts[-1][1] + hy * head_len)
    all_pts = pts + [tip,
                     (pts[-1][0] - hy * head_w / 2, pts[-1][1] + hx * head_w / 2),
                     (pts[-1][0] + hy * head_w / 2, pts[-1][1] - hx * head_w / 2)]

    has_label = bool(label)
    box_top, box_bottom = (0.11 * s, (0.63 if has_label else 0.86) * s)
    box_left, box_right = 0.16 * s, 0.84 * s
    xs = [p[0] for p in all_pts]
    ys = [p[1] for p in all_pts]
    w, h = max(xs) - min(xs), max(ys) - min(ys)
    scale = min((box_right - box_left) / max(w, 1e-6), (box_bottom - box_top) / max(h, 1e-6))
    scale = min(scale, (box_bottom - box_top) / 1.6)  # keep gentle arrows from getting huge
    ox = (box_left + box_right) / 2 - (min(xs) + w / 2) * scale
    oy = (box_top + box_bottom) / 2 + (min(ys) + h / 2) * scale

    def px(p):
        return (ox + p[0] * scale, oy - p[1] * scale)

    stroke = int(34 * SS)
    line = [px(p) for p in pts]
    # Stamp round dabs densely along the path: smooth, even stroke without wide-line join artifacts.
    r = stroke / 2
    step = max(1.0, r / 6)
    for (ax, ay), (bx, by) in zip(line, line[1:]):
        n = max(1, int(math.hypot(bx - ax, by - ay) / step))
        for i in range(n + 1):
            x, y = ax + (bx - ax) * i / n, ay + (by - ay) * i / n
            d.ellipse([x - r, y - r, x + r, y + r], fill=accent + (255,))
    # Arrowhead: wider than the stroke, tip ahead of the line end.
    end = pts[-1]
    hw = max(head_w * scale, stroke * 2.1) / scale / 2
    hl = max(head_len * scale, stroke * 1.6) / scale
    tip = (end[0] + hx * hl, end[1] + hy * hl)
    left = (end[0] - hy * hw, end[1] + hx * hw)
    right = (end[0] + hy * hw, end[1] - hx * hw)
    d.polygon([px(tip), px(left), px(right)], fill=accent + (255,))

    # Label: the call in big type, the direction smaller beside it.
    if has_label:
        font_path = FONT if os.path.exists(FONT) else FALLBACK_FONT
        big = ImageFont.truetype(font_path, int(132 * SS))
        small = ImageFont.truetype(font_path, int(70 * SS))
        main_w = d.textlength(label, font=big)
        dir_w = d.textlength(direction, font=small)
        gap = 10 * SS
        total = main_w + gap + dir_w
        baseline = 0.92 * s
        x = (s - total) / 2
        d.text((x, baseline), label, font=big, fill=(255, 255, 255, 255), anchor="ls")
        d.text((x + main_w + gap, baseline), direction, font=small, fill=accent + (255,), anchor="ls")

    img = img.resize((SIZE, SIZE), Image.LANCZOS)
    img.save(path)


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for key in SHAPES:
        for direction in ("L", "R"):
            draw_icon(key, direction, os.path.join(out, f"{key}{direction}.png"))
    print(f"Wrote {len(SHAPES) * 2} icons to {out}")


if __name__ == "__main__":
    main()
