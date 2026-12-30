#!/usr/bin/env python3
"""Generira izvirne slike za grafično različico igre Kača: Kraljevska pot.

Skript je razvojno orodje (Python 3 + Pillow); končni PNG-ji so shranjeni v
src/Kaca.Gui/Assets in za zagon igre Python ni potreben.

Zagon: python3 tools/generate_assets.py
"""
from __future__ import annotations

import math
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "src" / "Kaca.Gui" / "Assets"
SIZE = 192
SS = 2  # supersample za maske


# ---------------------------------------------------------------------------
# Barvne in matematične pomožne funkcije
# ---------------------------------------------------------------------------

def clamp(v, lo=0.0, hi=1.0):
    return lo if v < lo else hi if v > hi else v


def hex_rgb(value: str):
    value = value.lstrip("#")
    return (int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16))


def mix(a, b, t):
    t = clamp(t)
    return (
        a[0] + (b[0] - a[0]) * t,
        a[1] + (b[1] - a[1]) * t,
        a[2] + (b[2] - a[2]) * t,
    )


def mul(a, f):
    return (a[0] * f, a[1] * f, a[2] * f)


def add(a, b):
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def lighten(a, t):
    return mix(a, (255, 255, 255), t)


def darken(a, t):
    return mix(a, (0, 0, 0), t)


def smoothstep(e0, e1, x):
    if e0 == e1:
        return 0.0 if x < e0 else 1.0
    t = clamp((x - e0) / (e1 - e0))
    return t * t * (3 - 2 * t)


def rgb8(c):
    return (int(round(clamp(c[0], 0, 255))), int(round(clamp(c[1], 0, 255))), int(round(clamp(c[2], 0, 255))))


def rgba(c, a=255):
    c = rgb8(c)
    return (c[0], c[1], c[2], int(clamp(a, 0, 255)))


# ---------------------------------------------------------------------------
# Skini (enake palete kot v Kaca.Core/Skins/SkinCatalog.cs)
# ---------------------------------------------------------------------------

SKINS = [
    {"id": "skin-zelena", "head": "#4ADE80", "body": "#22C55E", "alt": "#15803D", "accent": "#BBF7D0", "pattern": "blotch"},
    {"id": "skin-bakrena", "head": "#E8A06A", "body": "#C8753F", "alt": "#8B4A24", "accent": "#FFD8B0", "pattern": "bands"},
    {"id": "skin-srebrna", "head": "#F1F5F9", "body": "#CBD5E1", "alt": "#8492A6", "accent": "#FFFFFF", "pattern": "diamond"},
    {"id": "skin-zlata", "head": "#FFD447", "body": "#F5B700", "alt": "#A66A00", "accent": "#FFF3B0", "pattern": "bands"},
    {"id": "skin-smaragdna", "head": "#34D399", "body": "#10B981", "alt": "#065F46", "accent": "#A7F3D0", "pattern": "diamond"},
    {"id": "skin-safirna", "head": "#60A5FA", "body": "#3B82F6", "alt": "#1E3A8A", "accent": "#BFDBFE", "pattern": "bands"},
    {"id": "skin-rubinska", "head": "#FB7185", "body": "#EF4444", "alt": "#7F1D1D", "accent": "#FECDD3", "pattern": "diamond"},
    {"id": "skin-kraljevska", "head": "#C084FC", "body": "#8B5CF6", "alt": "#4C1D95", "accent": "#FFD447", "pattern": "blotch", "crest": True},
    {"id": "skin-cesarska", "head": "#FFD447", "body": "#DC2626", "alt": "#7F1D1D", "accent": "#FFFBEB", "pattern": "imperial", "ruff": True},
    {"id": "skin-carska", "head": "#FFFFFF", "body": "#FFD447", "alt": "#7C3AED", "accent": "#7DF9FF", "pattern": "bands", "aurora": True},
]

DRAGON = {
    "id": "dragon",
    "head": "#FF7A66",
    "body": "#C81E1E",
    "alt": "#6B0F14",
    "accent": "#FFB347",
    "pattern": "diamond",
    "dragon": True,
}


def prepare_skin(skin):
    out = dict(skin)
    for key in ("head", "body", "alt", "accent"):
        out[key] = hex_rgb(skin[key])
    if "aurora" in skin and isinstance(skin["aurora"], bool):
        out["aurora"] = [hex_rgb(c) for c in ("#FF4D6D", "#FF9F1C", "#FFD447", "#2EE6A6", "#4DA6FF", "#9B5CFF")]
    return out


# ---------------------------------------------------------------------------
# Kača: barve, maske in slike
# ---------------------------------------------------------------------------

def skin_pattern(skin, u, v):
    kind = skin["pattern"]
    if kind == "bands":
        du = abs(((u % 64.0) - 32.0) / 32.0)
        inside = smoothstep(0.42, 0.24, du)
        rim = math.exp(-((du - 0.46) / 0.07) ** 2)
    elif kind == "diamond":
        du = abs(((u % 96.0) - 48.0) / 48.0)
        rad = du / 0.62 + abs(v) / 0.62
        inside = smoothstep(1.0, 0.76, rad)
        rim = math.exp(-((rad - 0.96) / 0.08) ** 2)
    else:
        du = ((u % 96.0) - 48.0) / 48.0
        rad = (du / 0.68) ** 2 + (v / 0.60) ** 2
        inside = smoothstep(1.0, 0.72, rad)
        rim = math.exp(-((rad - 0.94) / 0.09) ** 2)
    return inside, rim


def snake_color(skin, u, v_signed, v_abs, spec=0.0, outline=0.0):
    body, alt, accent, head = skin["body"], skin["alt"], skin["accent"], skin["head"]
    v_abs = clamp(v_abs)
    lit = math.sqrt(max(0.0, 1.0 - v_abs * v_abs))

    col = mix(body, alt, 0.16 + 0.64 * v_abs)
    col = mix(col, lighten(body, 0.32), 0.36 * lit)
    col = add(col, mul(head, 0.10 * lit))

    inside, rim = skin_pattern(skin, u, v_signed)
    if skin["pattern"] == "imperial":
        pat, rimc = (255, 251, 235), (255, 214, 130)
    elif isinstance(skin.get("aurora"), list):
        aur = skin["aurora"]
        idx = int(u // 18.0) % len(aur)
        pat = aur[idx]
        rimc = lighten(aur[(idx + 1) % len(aur)], 0.35)
    else:
        pat, rimc = darken(alt, 0.38), accent
    col = mix(col, pat, 0.58 * inside)
    col = mix(col, rimc, 0.42 * rim)

    # luske: diamantna mreža (16 px po dolžini, zvezna po u: 192 / 16 = 12)
    sa = (u / 16.0 + v_signed * 2.5) % 1.0
    sb = (u / 16.0 - v_signed * 2.5) % 1.0
    da = min(sa, 1.0 - sa)
    db = min(sb, 1.0 - sb)
    boundary = max(1.0 - smoothstep(0.02, 0.11, da), 1.0 - smoothstep(0.02, 0.11, db))
    hi = smoothstep(0.08, 0.24, da) * smoothstep(0.08, 0.24, db)
    col = mix(col, darken(col, 0.45), 0.34 * boundary)
    col = add(col, mul(accent, 0.10 * hi * (0.35 + 0.65 * lit)))
    col = add(col, mul(accent, 0.40 * spec))

    if skin.get("dragon") and v_abs > 0.9:
        col = mix(col, (255, 176, 64), smoothstep(0.90, 1.0, v_abs))
    if outline > 0:
        col = mix(col, darken(alt, 0.68), 0.80 * outline)
    return rgb8(col)


def render_tube(skin, kind):
    out = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    px = out.load()
    half = 55.5
    dragon = bool(skin.get("dragon"))
    pi2 = math.pi / 2.0

    for y in range(SIZE):
        for x in range(SIZE):
            if kind == "body":
                u = float(x)
                v = (y - 95.5) / half
                limit = 1.0
                if dragon:
                    ph = (u % 32.0) / 32.0
                    limit = 1.0 + 0.17 * (1.0 - abs(ph * 2.0 - 1.0))
            else:  # corner: lok od levega roba do spodnjega roba
                dx = x - 0.0
                dy = y - 192.0
                r = math.hypot(dx, dy)
                theta = math.atan2(-dy, dx)
                if theta < -0.06 or theta > pi2 + 0.06:
                    continue
                tc = clamp(theta, 0.0, pi2)
                u = (pi2 - tc) * 96.0
                v = (r - 96.0) / half
                limit = 1.0
                if dragon:
                    ph = (u % 32.0) / 32.0
                    limit = 1.0 + 0.17 * (1.0 - abs(ph * 2.0 - 1.0))

            av = abs(v)
            if av > limit + 0.04:
                continue
            alpha = clamp((limit + 0.04 - av) / 0.04)
            if av > 1.0:
                col = mix((255, 176, 64), (150, 52, 30), smoothstep(1.0, limit, av) * 0.55)
            else:
                v_signed = v if not dragon else clamp(v, -1.0, 1.0)
                col = snake_color(
                    skin,
                    u,
                    v_signed,
                    min(av, 1.0),
                    spec=0.0,
                    outline=smoothstep(0.86, 1.0, av / max(limit, 1.0)),
                )
            c8 = rgb8(col)
            px[x, y] = (c8[0], c8[1], c8[2], int(alpha * 255))
    return out


def distance_map(mask):
    w, h = mask.size
    pix = mask.load()
    inf = 1e6
    dist = [[0.0 if pix[x, y] < 110 else inf for x in range(w)] for y in range(h)]
    for y in range(h):
        row = dist[y]
        prev = dist[y - 1] if y > 0 else None
        for x in range(w):
            v = row[x]
            if v == 0:
                continue
            if x > 0 and row[x - 1] + 1 < v:
                v = row[x - 1] + 1
            if prev is not None:
                t = prev[x] + 1
                if t < v:
                    v = t
                if x > 0:
                    t = prev[x - 1] + 1.414
                    if t < v:
                        v = t
                if x < w - 1:
                    t = prev[x + 1] + 1.414
                    if t < v:
                        v = t
            row[x] = v
    for y in range(h - 1, -1, -1):
        row = dist[y]
        nxt = dist[y + 1] if y < h - 1 else None
        for x in range(w - 1, -1, -1):
            v = row[x]
            if v == 0:
                continue
            if x < w - 1 and row[x + 1] + 1 < v:
                v = row[x + 1] + 1
            if nxt is not None:
                t = nxt[x] + 1
                if t < v:
                    v = t
                if x < w - 1:
                    t = nxt[x + 1] + 1.414
                    if t < v:
                        v = t
                if x > 0:
                    t = nxt[x - 1] + 1.414
                    if t < v:
                        v = t
            row[x] = v
    return dist


def shade_sprite(mask192, skin, radius=57.0):
    w, h = mask192.size
    alpha = mask192.load()
    dist = distance_map(mask192)
    blur = mask192.filter(ImageFilter.GaussianBlur(4))
    bp = blur.load()
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = out.load()
    for y in range(h):
        for x in range(w):
            a = alpha[x, y]
            if a < 4:
                continue
            dval = dist[y][x]
            v_abs = clamp(1.0 - dval / radius)
            gx = (bp[min(x + 2, w - 1), y] - bp[max(x - 2, 0), y]) / 255.0
            gy = (bp[x, min(y + 2, h - 1)] - bp[x, max(y - 2, 0)]) / 255.0
            gl = math.hypot(gx, gy)
            spec = (max(0.0, (gx * 0.55 + gy * 0.83) / gl) ** 1.6) if gl > 1e-6 else 0.0
            v_signed = clamp((y - 95.5) / 96.0, -1.0, 1.0) * min(1.0, v_abs * 1.6)
            outline = 1.0 - smoothstep(0.8, 4.5, dval)
            col = snake_color(
                skin,
                float(x),
                v_signed,
                v_abs,
                spec * (1.0 if v_abs < 0.94 else 0.25),
                outline,
            )
            px[x, y] = (col[0], col[1], col[2], a)
    return out


def mask_head(skin):
    m = Image.new("L", (SIZE * SS, SIZE * SS), 0)
    d = ImageDraw.Draw(m)
    s = SS
    d.rounded_rectangle([-24 * s, (96 - 56) * s, 120 * s, (96 + 56) * s], radius=44 * s, fill=255)
    d.ellipse([80 * s, 32 * s, 174 * s, 160 * s], fill=255)
    d.ellipse([110 * s, 22 * s, 162 * s, 170 * s], fill=255)
    d.ellipse([136 * s, 52 * s, 184 * s, 140 * s], fill=255)
    return m.resize((SIZE, SIZE), Image.LANCZOS)


def norm_color(c):
    if c is None:
        return None
    if len(c) == 4:
        return rgba(c[:3], c[3])
    return rgba(c, 255)


def ellipse_xy(d, cx, cy, rx, ry, fill, s=SS, outline=None, width=0):
    box = [(cx - rx) * s, (cy - ry) * s, (cx + rx) * s, (cy + ry) * s]
    fill = norm_color(fill)
    outline = norm_color(outline)
    if outline is not None and width:
        d.ellipse(box, fill=fill, outline=outline, width=int(width * s))
    else:
        d.ellipse(box, fill=fill)


def draw_arc_band(d, cx, cy, rx, ry, start, end, width, fill, outline=None):
    s = SS
    box = [(cx - rx) * s, (cy - ry) * s, (cx + rx) * s, (cy + ry) * s]
    fill = norm_color(fill)
    outline = norm_color(outline)
    if outline is not None:
        d.arc(box, start, end, fill=outline, width=int((width + 4.5) * s))
    d.arc(box, start, end, fill=fill, width=int(width * s))


def make_head(skin):
    img = shade_sprite(mask_head(skin), skin, radius=58.0)
    ov = Image.new("RGBA", (SIZE * SS, SIZE * SS), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)

    # krona (Kraljevska): zlat obroč okoli glave
    if skin.get("crest"):
        gold = (255, 208, 70, 255)
        dark = (80, 48, 8, 255)
        draw_arc_band(od, 86, 96, 46, 70, -52, 52, 9.5, gold, dark)
        draw_arc_band(od, 86, 96, 42.5, 65, -46, 46, 2.2, (255, 246, 190, 220), None)
        for ang in (-36, 0, 36):
            a = math.radians(ang)
            gx = 86 + 46 * math.cos(a)
            gy = 96 + 70 * math.sin(a)
            ellipse_xy(od, gx, gy, 4.6, 4.6, (220, 38, 60, 255))
            ellipse_xy(od, gx - 1.2, gy - 1.4, 1.5, 1.5, (255, 220, 220, 230))

    # hermelinov ovratnik (Cesarska)
    if skin.get("ruff"):
        ivory = (255, 251, 235, 255)
        dark = (60, 50, 40, 255)
        draw_arc_band(od, 80, 96, 44, 64, -62, 62, 12.5, ivory, dark)
        draw_arc_band(od, 80, 96, 44, 64, -58, 58, 3.0, (255, 255, 255, 240), None)
        rnd = random.Random(77)
        for ang in (-50, -37, -24, -11, 2, 15, 28, 41, 52):
            a = math.radians(ang)
            gx = 80 + 44 * math.cos(a)
            gy = 96 + 64 * math.sin(a)
            for _ in range(2):
                sx = gx + rnd.uniform(-3.2, 3.2)
                sy = gy + rnd.uniform(-3.2, 3.2)
                od.ellipse(
                    [(sx - 1.1) * SS, (sy - 1.1) * SS, (sx + 1.1) * SS, (sy + 1.1) * SS],
                    fill=(28, 26, 30, 235),
                )

    # zmajevi rogovi
    if skin.get("dragon"):
        for mirror in (1, -1):
            def P(x, y):
                yy = y if mirror == 1 else 192 - y
                return (x * SS, yy * SS)

            pts = [P(132, 38), P(112, 22), P(98, 10), P(84, 2), P(80, 6), P(96, 20), P(112, 38), P(126, 50)]
            od.polygon([P(136, 40), P(116, 24), P(100, 10), P(82, 0), P(88, 16), P(104, 34), P(122, 52)],
                       fill=(70, 20, 20, 255))
            od.polygon([P(131, 38), P(112, 23), P(98, 11), P(86, 4), P(92, 17), P(107, 33), P(124, 48)],
                       fill=(233, 216, 180, 255))
            od.line([P(126, 36), P(108, 22), P(96, 12)], fill=(255, 244, 220, 220), width=int(2.2 * SS))

    # oči
    iris_base = (255, 196, 60) if skin.get("dragon") else mix(skin["accent"], (255, 200, 70), 0.55)
    iris_dark = darken(iris_base, 0.55)
    for ey in (51.0, 141.0):
        ellipse_xy(od, 139, ey, 15.5, 15.5, (18, 16, 22, 230))
        ellipse_xy(od, 139, ey, 12.0, 12.0, iris_dark)
        ellipse_xy(od, 139, ey, 10.2, 10.2, iris_base)
        ellipse_xy(od, 139, ey, 8.6, 8.6, mix(iris_base, (255, 240, 180), 0.35))
        # navpična zenica
        od.ellipse(
            [(139 - 2.8) * SS, (ey - 8.6) * SS, (139 + 2.8) * SS, (ey + 8.6) * SS],
            fill=(10, 8, 12, 255),
        )
        ellipse_xy(od, 135.4, ey - 4.2, 3.2, 3.2, (255, 255, 255, 235))
        ellipse_xy(od, 142.4, ey + 4.2, 1.5, 1.5, (255, 255, 255, 150))
        # veka / obroba
        od.arc([(139 - 15.5) * SS, (ey - 15.5) * SS, (139 + 15.5) * SS, (ey + 15.5) * SS],
               -150, -30 if ey < 96 else 30, fill=(12, 12, 16, 220), width=int(2.0 * SS))

    # nosnici
    for ny in (84.0, 108.0):
        od.ellipse(
            [(173 - 2.7) * SS, (ny - 2.0) * SS, (173 + 2.7) * SS, (ny + 2.0) * SS],
            fill=(20, 16, 18, 230),
        )
    # rahel madež na gobcu
    ellipse_xy(od, 166, 96, 5.0, 9.0, (255, 255, 255, 36))

    ov192 = ov.resize((SIZE, SIZE), Image.LANCZOS)
    return Image.alpha_composite(img, ov192)


def make_tail(skin):
    m = Image.new("L", (SIZE * SS, SIZE * SS), 0)
    d = ImageDraw.Draw(m)
    s = SS
    top, bot = [], []
    for xi in range(-24, 190, 2):
        if xi <= 36:
            hw = 56.0
        else:
            t = min(1.0, (xi - 36) / 152.0)
            hw = 56.0 * (1.0 - t ** 1.6)
        top.append((xi * s, (96 - hw) * s))
        bot.append((xi * s, (96 + hw) * s))
    d.polygon(top + bot[::-1], fill=255)
    m192 = m.resize((SIZE, SIZE), Image.LANCZOS)
    img = shade_sprite(m192, skin, radius=56.0)
    if skin.get("dragon"):
        ov = Image.new("RGBA", (SIZE * SS, SIZE * SS), (0, 0, 0, 0))
        od = ImageDraw.Draw(ov)
        for xi in range(48, 150, 26):
            t = (xi - 36) / 152.0
            hw = 56.0 * (1.0 - t ** 1.6)
            for sign in (-1, 1):
                yy = 96 + sign * max(4.0, hw - 2)
                tri = [(xi * s, yy * s), ((xi + 9) * s, yy * s), ((xi + 4) * s, (yy + sign * 11) * s)]
                od.polygon(tri, fill=(255, 176, 64, 255))
        img = Image.alpha_composite(img, ov.resize((SIZE, SIZE), Image.LANCZOS))
    return img


def generate_snakes():
    base = ASSETS / "snakes"
    for raw in SKINS + [DRAGON]:
        skin = prepare_skin(raw)
        folder = base / skin["id"]
        folder.mkdir(parents=True, exist_ok=True)
        render_tube(skin, "body").save(folder / "body.png")
        render_tube(skin, "corner").save(folder / "corner.png")
        make_head(skin).save(folder / "head.png")
        make_tail(skin).save(folder / "tail.png")
        print("snake", skin["id"])


# ---------------------------------------------------------------------------
# Tla (9 tem x 4 različice)
# ---------------------------------------------------------------------------

THEMES = {
    "travnik": {
        "base": "#3F7A3C", "light": "#609A50", "dark": "#2C592B", "style": "grass",
    },
    "sadovnjak": {
        "base": "#4C7C3C", "light": "#76A052", "dark": "#34572A", "style": "orchard",
    },
    "most": {
        "base": "#6E727C", "light": "#8D929C", "dark": "#474B55", "style": "flagstone",
    },
    "vrtinci": {
        "base": "#26395D", "light": "#3F5D96", "dark": "#151F3A", "style": "vortex",
    },
    "noc": {
        "base": "#22372E", "light": "#355548", "dark": "#13211C", "style": "night",
    },
    "led": {
        "base": "#8DC5E6", "light": "#CDEBFA", "dark": "#5B97BC", "style": "ice",
    },
    "rudnik": {
        "base": "#3A2E2A", "light": "#5A463C", "dark": "#1F1815", "style": "mine",
    },
    "labirint": {
        "base": "#5A5368", "light": "#7C7390", "dark": "#393447", "style": "labyrinth",
    },
    "prestol": {
        "base": "#2B1C31", "light": "#4B3054", "dark": "#160E1C", "style": "throne",
    },
}


def add_poly(draw, pts, fill):
    draw.polygon(pts, fill=fill)


def make_floor(name, variant, index):
    spec = THEMES[name]
    base = hex_rgb(spec["base"])
    light = hex_rgb(spec["light"])
    dark = hex_rgb(spec["dark"])
    style = spec["style"]
    rnd = random.Random(5000 + index * 97 + variant * 13)
    img = Image.new("RGBA", (128, 128), rgba(base))
    d = ImageDraw.Draw(img, "RGBA")

    # veliki mehki madeži
    for _ in range(18):
        x, y = rnd.uniform(0, 128), rnd.uniform(0, 128)
        r = rnd.uniform(12, 34)
        c = light if rnd.random() < 0.45 else dark
        d.ellipse([x - r, y - r, x + r, y + r], fill=rgba(c, rnd.uniform(14, 34)))
    img = img.filter(ImageFilter.GaussianBlur(3.2))
    d = ImageDraw.Draw(img, "RGBA")

    if style in ("grass", "orchard", "night"):
        blade_dark = dark if style != "night" else (12, 24, 20)
        for _ in range(90):
            x, y = rnd.uniform(0, 128), rnd.uniform(0, 128)
            ln = rnd.uniform(4, 10)
            bend = rnd.uniform(-3, 3)
            c = light if rnd.random() < (0.55 if style != "night" else 0.35) else blade_dark
            d.line([(x, y), (x + bend, y - ln)], fill=rgba(c, rnd.uniform(70, 140)), width=1)
        if style == "orchard":
            for _ in range(rnd.randint(2, 4)):
                x, y = rnd.uniform(10, 118), rnd.uniform(10, 118)
                col = rnd.choice([(214, 74, 54), (238, 170, 60), (244, 208, 86), (255, 240, 220)])
                ang = rnd.uniform(0, math.pi)
                leaf = [
                    (x + math.cos(ang) * 5, y + math.sin(ang) * 5),
                    (x - math.sin(ang) * 2.2, y + math.cos(ang) * 2.2),
                    (x - math.cos(ang) * 5, y - math.sin(ang) * 5),
                    (x + math.sin(ang) * 2.2, y - math.cos(ang) * 2.2),
                ]
                d.polygon(leaf, fill=rgba(col, 190))
            for _ in range(2):
                x, y = rnd.uniform(8, 120), rnd.uniform(8, 120)
                d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=(255, 244, 220, 200))
        if style == "night":
            for _ in range(4):
                x, y = rnd.uniform(8, 120), rnd.uniform(8, 120)
                d.ellipse([x - 1.5, y - 1.5, x + 1.5, y + 1.5], fill=(140, 220, 230, 150))
            for _ in range(2):
                x, y = rnd.uniform(10, 118), rnd.uniform(10, 118)
                d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=(120, 150, 190, 90))

    elif style in ("flagstone", "labyrinth"):
        joint = (26, 28, 34, 120) if style == "flagstone" else (20, 18, 28, 130)
        bevel = lighten(light, 0.25)
        # zamaknjene plošče
        offset = [0, 32, 64, 96][variant % 4]
        rows = [(0, 44), (44, 88), (88, 128)]
        for ri, (y0, y1) in enumerate(rows):
            if y0 > 0:
                d.line([(0, y0), (128, y0)], fill=joint, width=2)
                d.line([(0, y0 + 2), (128, y0 + 2)], fill=rgba(bevel, 70), width=1)
            split = (offset + ri * 24) % 128
            for sx in (split, (split + 64) % 128):
                d.line([(sx, y0), (sx, y1)], fill=joint, width=2)
                d.line([(sx + 2, y0), (sx + 2, y1)], fill=rgba(bevel, 55), width=1)
        for _ in range(2):
            x, y = rnd.uniform(10, 118), rnd.uniform(10, 118)
            pts = [(x, y), (x + rnd.uniform(6, 18), y + rnd.uniform(-5, 5)), (x + rnd.uniform(18, 34), y + rnd.uniform(-9, 9))]
            d.line(pts, fill=rgba(dark, 150), width=1)
        if style == "labyrinth":
            for _ in range(6):
                x, y = rnd.uniform(6, 122), rnd.uniform(6, 122)
                d.ellipse([x - 1.2, y - 1.2, x + 1.2, y + 1.2], fill=(232, 198, 110, 150))

    elif style == "vortex":
        cx, cy = rnd.uniform(20, 108), rnd.uniform(20, 108)
        for k in range(4):
            r = 18 + k * 13 + rnd.uniform(-3, 3)
            col = light if k % 2 == 0 else (130, 96, 220)
            start = rnd.uniform(0, 360)
            d.arc([cx - r, cy - r, cx + r, cy + r], start, start + rnd.uniform(140, 260),
                  fill=rgba(col, 85), width=3)
        for _ in range(10):
            x, y = rnd.uniform(0, 128), rnd.uniform(0, 128)
            d.ellipse([x - 1.3, y - 1.3, x + 1.3, y + 1.3], fill=(190, 220, 255, 130))

    elif style == "ice":
        for _ in range(7):
            x, y = rnd.uniform(0, 128), rnd.uniform(0, 128)
            a = rnd.uniform(0, math.pi)
            ln = rnd.uniform(20, 46)
            pts = [(x, y)]
            for s in range(1, 4):
                pts.append((x + math.cos(a + rnd.uniform(-0.5, 0.5)) * ln * s / 3,
                            y + math.sin(a + rnd.uniform(-0.5, 0.5)) * ln * s / 3))
            d.polygon(pts + [(pts[-1][0] + 12, pts[-1][1] + 14), (x + 15, y + 11)],
                      fill=rgba(light if rnd.random() < 0.5 else dark, rnd.uniform(26, 55)))
        for _ in range(3):
            x, y = rnd.uniform(8, 120), rnd.uniform(8, 120)
            ang = rnd.uniform(0, math.pi)
            ln = rnd.uniform(14, 40)
            ex, ey = x + math.cos(ang) * ln, y + math.sin(ang) * ln
            mx, my = (x + ex) / 2 + rnd.uniform(-7, 7), (y + ey) / 2 + rnd.uniform(-7, 7)
            d.line([(x, y), (mx, my), (ex, ey)], fill=(245, 252, 255, 170), width=1)
        for _ in range(6):
            x, y = rnd.uniform(6, 122), rnd.uniform(6, 122)
            d.line([(x - 2, y), (x + 2, y)], fill=(255, 255, 255, 190), width=1)
            d.line([(x, y - 2), (x, y + 2)], fill=(255, 255, 255, 190), width=1)

    elif style == "mine":
        for _ in range(16):
            x, y = rnd.uniform(0, 128), rnd.uniform(0, 128)
            w, h = rnd.uniform(7, 20), rnd.uniform(5, 14)
            pts = [(x + rnd.uniform(-w, w), y + rnd.uniform(-h, h)) for _ in range(5)]
            c = dark if rnd.random() < 0.55 else light
            d.polygon(pts, fill=rgba(c, rnd.uniform(45, 110)))
        if variant % 2 == 1:
            x, y = rnd.uniform(30, 98), rnd.uniform(30, 98)
            pts = [(x, y), (x + 14, y - 9), (x + 24, y + 5), (x + 38, y - 2)]
            d.line(pts, fill=(255, 120, 40, 150), width=2)
            d.line(pts, fill=(255, 210, 110, 200), width=1)
        for _ in range(8):
            x, y = rnd.uniform(4, 124), rnd.uniform(4, 124)
            d.ellipse([x - 1.2, y - 1.2, x + 1.2, y + 1.2], fill=(255, 170, 80, 120))

    elif style == "throne":
        for _ in range(3):
            x, y = rnd.uniform(10, 118), rnd.uniform(10, 118)
            pts = [(x, y), (x + rnd.uniform(20, 46), y + rnd.uniform(-22, 22))]
            d.line(pts, fill=(255, 196, 84, 95), width=1)
            d.line([(pts[0][0], pts[0][1] + 1), (pts[1][0], pts[1][1] + 1)], fill=(180, 50, 80, 80), width=1)
        for _ in range(4):
            x, y = rnd.uniform(8, 120), rnd.uniform(8, 120)
            d.line([(x, y), (x + rnd.uniform(-14, 14), y + rnd.uniform(-14, 14))], fill=(220, 190, 240, 35), width=1)
        for _ in range(10):
            x, y = rnd.uniform(0, 128), rnd.uniform(0, 128)
            d.ellipse([x - 1.1, y - 1.1, x + 1.1, y + 1.1], fill=(240, 200, 120, 110))

    # nežna vinjeta + zrnavost
    px = img.load()
    for y in range(128):
        for x in range(128):
            n = rnd.uniform(-3.5, 3.5)
            edge = 1.0 - 0.07 * (((x - 64) ** 2 + (y - 64) ** 2) / (64.0 * 64.0))
            r, g, b, a = px[x, y]
            px[x, y] = (
                int(clamp((r + n) * edge, 0, 255)),
                int(clamp((g + n) * edge, 0, 255)),
                int(clamp((b + n) * edge, 0, 255)),
                255,
            )
    folder = ASSETS / "floors"
    folder.mkdir(parents=True, exist_ok=True)
    img.convert("RGB").save(folder / f"{name}_{variant}.png")


# ---------------------------------------------------------------------------
# Predmeti
# ---------------------------------------------------------------------------

def finish_sprite(img384, name, blur_outline=None):
    img = img384.resize((SIZE, SIZE), Image.LANCZOS)
    img.save(ASSETS / "objects" / name)


def make_apple():
    w = SIZE * SS
    mask = Image.new("L", (w, w), 0)
    d = ImageDraw.Draw(mask)
    s = SS
    d.ellipse([70 * s, 64 * s, 124 * s, 154 * s], fill=255)
    d.ellipse([66 * s, 70 * s, 122 * s, 156 * s], fill=255)
    d.ellipse([42 * s, 80 * s, 102 * s, 164 * s], fill=255)
    d.ellipse([90 * s, 80 * s, 150 * s, 164 * s], fill=255)
    # zareza na vrhu
    d.ellipse([87 * s, 52 * s, 107 * s, 74 * s], fill=0)
    m192 = mask.resize((SIZE, SIZE), Image.LANCZOS)

    base, light, dark, hot = (198, 28, 38), (255, 120, 96), (92, 10, 20), (255, 210, 160)
    alpha = m192.load()
    dist = distance_map(m192)
    blur = m192.filter(ImageFilter.GaussianBlur(4))
    bp = blur.load()
    out = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    px = out.load()
    for y in range(SIZE):
        for x in range(SIZE):
            a = alpha[x, y]
            if a < 4:
                continue
            dv = dist[y][x]
            v_abs = clamp(1.0 - dv / 44.0)
            gx = (bp[min(x + 2, SIZE - 1), y] - bp[max(x - 2, 0), y]) / 255.0
            gy = (bp[x, min(y + 2, SIZE - 1)] - bp[x, max(y - 2, 0)]) / 255.0
            gl = math.hypot(gx, gy)
            spec = (max(0.0, (gx * 0.55 + gy * 0.83) / gl) ** 2.0) if gl > 1e-6 else 0.0
            lit = math.sqrt(max(0.0, 1.0 - v_abs * v_abs))
            col = mix(base, dark, 0.25 + 0.55 * v_abs)
            col = mix(col, light, 0.34 * lit ** 1.4)
            # toplo rumenkast odsev na desni strani
            if x > 100:
                col = mix(col, (240, 150, 50), 0.18 * clamp((x - 100) / 44.0) * smoothstep(0.2, 0.9, v_abs))
            col = add(col, mul(hot, 0.55 * spec))
            col = mix(col, (66, 6, 14), 1.0 - smoothstep(0.5, 3.6, dv))
            # navpične črte lupine
            streak = 0.5 + 0.5 * math.sin(x * 0.9 + math.sin(y * 0.11) * 1.5)
            col = mix(col, dark, 0.08 * streak * smoothstep(0.2, 0.7, v_abs))
            px[x, y] = (*(rgb8(col)), a)

    # visok sijaj
    hi = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    hd = ImageDraw.Draw(hi)
    hd.ellipse([62 * s, 84 * s, 82 * s, 104 * s], fill=(255, 250, 240, 150))
    hd.ellipse([58 * s, 100 * s, 66 * s, 112 * s], fill=(255, 240, 230, 100))
    hi192 = hi.resize((SIZE, SIZE), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.6))
    out = Image.alpha_composite(out, Image.composite(hi192, Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0)), m192))

    # pecelj in list
    ov = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    od.line([(96 * s, 62 * s), (97 * s, 48 * s), (102 * s, 34 * s)], fill=(70, 42, 20, 255), width=5 * s)
    od.line([(96 * s, 62 * s), (97 * s, 48 * s), (102 * s, 34 * s)], fill=(128, 80, 40, 255), width=2 * s)
    leaf = [(100 * s, 46 * s), (118 * s, 28 * s), (140 * s, 30 * s), (128 * s, 48 * s), (110 * s, 54 * s)]
    od.polygon(leaf, fill=(30, 110, 46, 255), outline=(14, 60, 24, 255))
    od.line([(103 * s, 47 * s), (132 * s, 34 * s)], fill=(110, 200, 110, 230), width=2 * s)
    od.line([(105 * s, 46 * s), (114 * s, 36 * s)], fill=(80, 170, 90, 180), width=1 * s)
    ov192 = ov.resize((SIZE, SIZE), Image.LANCZOS)
    out = Image.alpha_composite(out, ov192)
    out.save(ASSETS / "objects" / "apple.png")


def shade_boulder(mask384, base, light, dark, accent, radius):
    m192 = mask384.resize((SIZE, SIZE), Image.LANCZOS)
    alpha = m192.load()
    dist = distance_map(m192)
    blur = m192.filter(ImageFilter.GaussianBlur(5))
    bp = blur.load()
    out = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    px = out.load()
    for y in range(SIZE):
        for x in range(SIZE):
            a = alpha[x, y]
            if a < 4:
                continue
            dv = dist[y][x]
            v_abs = clamp(1.0 - dv / radius)
            gx = (bp[min(x + 2, SIZE - 1), y] - bp[max(x - 2, 0), y]) / 255.0
            gy = (bp[x, min(y + 2, SIZE - 1)] - bp[x, max(y - 2, 0)]) / 255.0
            gl = math.hypot(gx, gy)
            spec = (max(0.0, (gx * 0.55 + gy * 0.83) / gl) ** 1.8) if gl > 1e-6 else 0.0
            lit = math.sqrt(max(0.0, 1.0 - v_abs * v_abs))
            col = mix(base, dark, 0.15 + 0.6 * v_abs)
            col = mix(col, light, 0.36 * lit)
            col = add(col, mul(accent, 0.25 * spec))
            # drobna zrnavost kamna
            grain = (((x * 73 + y * 37) ^ (x * y)) % 17) / 17.0 - 0.5
            col = add(col, mul((255, 255, 255), 0.07 * grain))
            col = mix(col, dark, 1.0 - smoothstep(0.6, 3.4, dv))
            px[x, y] = (*(rgb8(col)), a)
    return out


def make_rock(variant):
    w = SIZE * SS
    s = SS
    rnd = random.Random(300 + variant * 41)
    mask = Image.new("L", (w, w), 0)
    d = ImageDraw.Draw(mask)
    cx, cy = 96, 100
    pts = []
    n = 9
    for i in range(n):
        ang = 2 * math.pi * i / n + rnd.uniform(-0.16, 0.16)
        rx = (57 if variant != 2 else 62) * rnd.uniform(0.86, 1.05)
        ry = (48 if variant == 1 else 52) * rnd.uniform(0.86, 1.05)
        pts.append(((cx + math.cos(ang) * rx) * s, (cy + math.sin(ang) * ry) * s))
    d.polygon(pts, fill=255)
    base = [(112, 116, 124), (122, 110, 100), (100, 108, 122)][variant]
    light = [(172, 178, 186), (186, 166, 146), (158, 170, 188)][variant]
    dark = [(52, 58, 68), (62, 48, 40), (46, 52, 68)][variant]
    accent = (232, 236, 242)
    img = shade_boulder(mask, base, light, dark, accent, 52.0)

    ov = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    od = ImageDraw.Draw(ov)
    # fasete
    for _ in range(4):
        px = rnd.uniform(56, 128) * s
        py = rnd.uniform(58, 132) * s
        r1 = rnd.uniform(14, 30) * s
        poly = [
            (px + rnd.uniform(-r1, r1), py + rnd.uniform(-r1, r1)),
            (px + rnd.uniform(-r1, r1), py + rnd.uniform(-r1, r1)),
            (px + rnd.uniform(-r1, r1), py + rnd.uniform(-r1, r1)),
        ]
        c = light if rnd.random() < 0.45 else dark
        od.polygon(poly, fill=rgba(c, 46))
    # razpoke
    for _ in range(2):
        x, y = rnd.uniform(62, 114) * s, rnd.uniform(66, 112) * s
        pts2 = [(x, y)]
        for _ in range(3):
            x += rnd.uniform(-16, 16) * s
            y += rnd.uniform(4, 16) * s
            pts2.append((x, y))
        od.line(pts2, fill=(20, 22, 28, 130), width=int(1.3 * s))
    # mah
    for _ in range(5):
        x, y = rnd.uniform(62, 132) * s, rnd.uniform(124, 144) * s
        od.ellipse([x - 5 * s, y - 3 * s, x + 5 * s, y + 3 * s], fill=(74, 122, 58, 110))
    ov192 = ov.resize((SIZE, SIZE), Image.LANCZOS)
    img = Image.alpha_composite(img, ov192)
    # rob
    img.save(ASSETS / "objects" / f"rock_{variant}.png")


def make_ice():
    w = SIZE * SS
    s = SS
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    d = ImageDraw.Draw(img, "RGBA")
    d.rounded_rectangle([10 * s, 10 * s, 182 * s, 182 * s], radius=22 * s,
                        fill=(124, 196, 232, 165), outline=(214, 242, 255, 235), width=5 * s)
    d.polygon([(18 * s, 30 * s), (88 * s, 18 * s), (58 * s, 92 * s), (22 * s, 110 * s)],
              fill=(224, 246, 255, 90))
    d.polygon([(110 * s, 172 * s), (170 * s, 110 * s), (176 * s, 172 * s)], fill=(70, 140, 190, 75))
    d.line([(24 * s, 24 * s), (168 * s, 168 * s)], fill=(240, 252, 255, 110), width=2 * s)
    d.line([(160 * s, 26 * s), (50 * s, 160 * s)], fill=(240, 252, 255, 80), width=2 * s)
    # razpoke
    for pts in ([(60 * s, 22 * s), (74 * s, 60 * s), (58 * s, 86 * s), (82 * s, 120 * s)],
                [(132 * s, 36 * s), (120 * s, 70 * s), (144 * s, 98 * s)]):
        d.line(pts, fill=(248, 254, 255, 220), width=2 * s)
    d.ellipse([34 * s, 28 * s, 46 * s, 40 * s], fill=(255, 255, 255, 190))
    img.resize((SIZE, SIZE), Image.LANCZOS).save(ASSETS / "objects" / "ice.png")


def make_portal(name, color):
    w = SIZE * SS
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    d = ImageDraw.Draw(img, "RGBA")
    c = hex_rgb(color)
    # zunanji sij
    glow = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow, "RGBA")
    gd.ellipse([20 * SS, 20 * SS, 172 * SS, 172 * SS], fill=rgba(c, 90))
    gd.ellipse([50 * SS, 50 * SS, 142 * SS, 142 * SS], fill=rgba(lighten(c, 0.4), 120))
    glow = glow.filter(ImageFilter.GaussianBlur(10 * SS))
    img = Image.alpha_composite(img, glow)
    d = ImageDraw.Draw(img, "RGBA")
    dark = darken(c, 0.55)
    # temeljni obroč
    d.ellipse([26 * SS, 26 * SS, 166 * SS, 166 * SS], outline=rgba(dark, 220), width=11 * SS)
    d.ellipse([26 * SS, 26 * SS, 166 * SS, 166 * SS], outline=rgba(c, 235), width=7 * SS)
    d.ellipse([38 * SS, 38 * SS, 154 * SS, 154 * SS], outline=rgba(lighten(c, 0.55), 150), width=2 * SS)
    # vrtinčni loki
    for k, (r, start, span, width) in enumerate(
        [(52, 20, 120, 5), (52, 200, 110, 5), (38, 100, 100, 4), (38, 280, 90, 4), (24, 30, 130, 3), (24, 210, 120, 3)]
    ):
        d.arc([88 - r - 2 * SS, 96 - r - 2 * SS, 88 + r + 2 * SS, 96 + r + 2 * SS],
              start, start + span, fill=rgba(lighten(c, 0.35 + 0.1 * k), 210), width=width * SS)
    # jedro
    glow2 = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    gd2 = ImageDraw.Draw(glow2, "RGBA")
    gd2.ellipse([74 * SS, 82 * SS, 102 * SS, 110 * SS], fill=(255, 255, 255, 230))
    glow2 = glow2.filter(ImageFilter.GaussianBlur(4 * SS))
    img = Image.alpha_composite(img, glow2)
    img.resize((SIZE, SIZE), Image.LANCZOS).save(ASSETS / "objects" / f"portal_{name}.png")


def make_vent(state):
    w = SIZE * SS
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    d = ImageDraw.Draw(img, "RGBA")
    rnd = random.Random(900)
    # kamniti obroč
    pts = []
    for i in range(14):
        ang = 2 * math.pi * i / 14
        r = 76 + rnd.uniform(-5, 5)
        pts.append(((96 + math.cos(ang) * r) * SS, (98 + math.sin(ang) * r * 0.92) * SS))
    d.polygon(pts, fill=(62, 54, 52, 255))
    pts2 = []
    for i in range(14):
        ang = 2 * math.pi * i / 14
        r = 66 + rnd.uniform(-4, 4)
        pts2.append(((96 + math.cos(ang) * r) * SS, (98 + math.sin(ang) * r * 0.92) * SS))
    d.polygon(pts2, fill=(24, 18, 18, 255))
    d.ellipse([62 * SS, 64 * SS, 130 * SS, 132 * SS], fill=(12, 9, 11, 255))
    # razpoke
    cracks = [
        [(96, 98), (84, 82), (72, 76)], [(96, 98), (112, 84), (122, 72)],
        [(96, 98), (88, 116), (76, 124)], [(96, 98), (110, 112), (124, 118)],
        [(96, 98), (96, 74)], [(96, 98), (64, 96)],
    ]
    if state == "calm":
        for pts3 in cracks:
            d.line([(x * SS, y * SS) for x, y in pts3], fill=(58, 34, 26, 220), width=2 * SS)
        for _ in range(5):
            x, y = rnd.uniform(80, 112), rnd.uniform(86, 112)
            d.ellipse([(x - 2) * SS, (y - 2) * SS, (x + 2) * SS, (y + 2) * SS], fill=(255, 130, 40, 200))
    elif state == "warning":
        glow = Image.new("RGBA", (w, w), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow, "RGBA")
        for pts3 in cracks:
            gd.line([(x * SS, y * SS) for x, y in pts3], fill=(255, 110, 20, 230), width=8 * SS)
        glow = glow.filter(ImageFilter.GaussianBlur(5 * SS))
        img = Image.alpha_composite(img, glow)
        d = ImageDraw.Draw(img, "RGBA")
        for pts3 in cracks:
            d.line([(x * SS, y * SS) for x, y in pts3], fill=(255, 170, 40, 255), width=3 * SS)
        d.ellipse([84 * SS, 86 * SS, 108 * SS, 110 * SS], fill=(255, 214, 100, 210))
    else:  # eruption
        glow = Image.new("RGBA", (w, w), (0, 0, 0, 0))
        gd = ImageDraw.Draw(glow, "RGBA")
        gd.ellipse([22 * SS, 14 * SS, 170 * SS, 150 * SS], fill=(255, 90, 20, 170))
        glow = glow.filter(ImageFilter.GaussianBlur(12 * SS))
        img = Image.alpha_composite(img, glow)
        d = ImageDraw.Draw(img, "RGBA")
        # plameni
        flames = [
            ([(96, 146), (60, 120), (72, 92), (80, 104), (86, 60), (102, 88), (108, 36), (122, 84), (132, 68), (134, 110), (126, 146)],
             (214, 44, 18, 255)),
            ([(96, 144), (72, 122), (82, 100), (88, 112), (96, 72), (106, 104), (114, 60), (122, 106), (120, 144)],
             (255, 126, 26, 255)),
            ([(96, 142), (82, 124), (90, 108), (96, 92), (104, 112), (110, 100), (112, 130), (106, 142)],
             (255, 214, 80, 255)),
            ([(96, 140), (90, 128), (96, 112), (102, 128), (102, 140)], (255, 250, 200, 255)),
        ]
        for poly, col in flames:
            d.polygon([(x * SS, y * SS) for x, y in poly], fill=col)
        for _ in range(8):
            x, y = rnd.uniform(40, 152), rnd.uniform(20, 120)
            d.ellipse([(x - 2) * SS, (y - 2) * SS, (x + 2) * SS, (y + 2) * SS], fill=(255, 210, 90, 220))
    # obročni poudarki
    d = ImageDraw.Draw(img, "RGBA")
    d.arc([20 * SS, 22 * SS, 172 * SS, 172 * SS], 200, 255, fill=(150, 132, 120, 190), width=4 * SS)
    img.resize((SIZE, SIZE), Image.LANCZOS).save(ASSETS / "objects" / f"vent_{state}.png")


def make_guard():
    w = SIZE * SS
    s = SS
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    d = ImageDraw.Draw(img, "RGBA")
    # noge
    leg_dark = (66, 30, 12, 255)
    leg_mid = (150, 76, 24, 255)
    for side in (-1, 1):
        for i, (bx, ang) in enumerate([(82, -52), (96, -78), (112, -104)]):
            a = math.radians(ang if side == 1 else -ang)
            kx = bx + math.cos(a) * 26 * (1 if side == 1 else 1)
            ky = 96 + side * 26 + math.sin(a) * 10
            if side == -1:
                ky = 96 - 26 - math.sin(math.radians(-ang)) * 10
            pts = [(bx * s, (96 + side * 20) * s),
                   ((bx + 14) * s, (96 + side * 40) * s),
                   ((bx + 10) * s, (96 + side * 58) * s)]
            d.line(pts, fill=leg_dark, width=9 * s, joint="curve")
            d.line(pts, fill=leg_mid, width=4 * s, joint="curve")
            tx, ty = pts[-1]
            d.ellipse([tx - 3 * s, ty - 3 * s, tx + 3 * s, ty + 3 * s], fill=(255, 196, 90, 255))

    # trebuh in oprsje
    d.ellipse([44 * s, 52 * s, 122 * s, 140 * s], fill=(48, 22, 12, 255))
    d.ellipse([48 * s, 56 * s, 118 * s, 136 * s], fill=(120, 60, 22, 255))
    d.ellipse([56 * s, 60 * s, 114 * s, 132 * s], fill=(186, 96, 30, 255))
    # ščitasta zunanjost
    d.ellipse([60 * s, 64 * s, 110 * s, 126 * s], fill=(224, 126, 36, 255))
    d.ellipse([68 * s, 68 * s, 104 * s, 104 * s], fill=(250, 174, 72, 255))
    # členki na ščitu
    for yy in (82, 96, 110):
        d.arc([62 * s, (yy - 16) * s, 108 * s, (yy + 16) * s], 110, 250, fill=(120, 58, 18, 200), width=3 * s)
    d.ellipse([74 * s, 70 * s, 96 * s, 90 * s], fill=(255, 226, 150, 110))

    # oprsje in glava
    d.ellipse([108 * s, 62 * s, 148 * s, 130 * s], fill=(66, 32, 14, 255))
    d.ellipse([110 * s, 64 * s, 146 * s, 128 * s], fill=(206, 108, 30, 255))
    d.ellipse([118 * s, 68 * s, 142 * s, 100 * s], fill=(248, 160, 60, 255))
    d.ellipse([126 * s, 66 * s, 166 * s, 126 * s], fill=(52, 26, 12, 255))
    d.ellipse([128 * s, 68 * s, 162 * s, 124 * s], fill=(164, 82, 26, 255))
    d.ellipse([134 * s, 72 * s, 158 * s, 100 * s], fill=(228, 130, 42, 255))
    # oči
    for ey in (86, 108):
        d.ellipse([146 * s, (ey - 6) * s, 158 * s, (ey + 6) * s], fill=(30, 20, 10, 255))
        d.ellipse([148 * s, (ey - 4) * s, 156 * s, (ey + 4) * s], fill=(255, 226, 70, 255))
        d.ellipse([149 * s, (ey - 3) * s, 152 * s, (ey) * s], fill=(255, 255, 230, 230))
    # klešče
    for side in (-1, 1):
        y0 = 96 + side * 16
        pincer = [
            (160 * s, y0 * s), (174 * s, (96 + side * 22) * s),
            (188 * s, (96 + side * 10) * s), (180 * s, (96 + side * 6) * s),
            (170 * s, (96 + side * 12) * s), (160 * s, (96 + side * 8) * s),
        ]
        d.polygon(pincer, fill=(60, 28, 12, 255))
        pincer_in = [
            (162 * s, y0 * s), (174 * s, (96 + side * 19) * s),
            (184 * s, (96 + side * 10) * s), (178 * s, (96 + side * 8) * s),
            (170 * s, (96 + side * 14) * s), (162 * s, (96 + side * 10) * s),
        ]
        d.polygon(pincer_in, fill=(238, 146, 50, 255))
    # tipalnice
    d.line([(152 * s, 70 * s), (176 * s, 52 * s)], fill=(60, 30, 14, 220), width=3 * s)
    d.line([(152 * s, 122 * s), (176 * s, 140 * s)], fill=(60, 30, 14, 220), width=3 * s)
    img.resize((SIZE, SIZE), Image.LANCZOS).save(ASSETS / "objects" / "guard.png")


def make_fog():
    folder = ASSETS / "objects"
    for variant in range(2):
        rnd = random.Random(700 + variant * 31)
        img = Image.new("RGBA", (128, 128), (7, 11, 22, 236))
        d = ImageDraw.Draw(img, "RGBA")
        for _ in range(10):
            x, y = rnd.uniform(0, 128), rnd.uniform(0, 128)
            r = rnd.uniform(20, 50)
            c = (26, 36, 62) if rnd.random() < 0.6 else (44, 58, 92)
            d.ellipse([x - r, y - r, x + r, y + r], fill=rgba(c, rnd.uniform(18, 44)))
        img = img.filter(ImageFilter.GaussianBlur(5))
        img.save(folder / f"fog_{variant}.png")


def make_icon():
    size = 256
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(img, "RGBA")
    for i in range(size // 2, 0, -1):
        t = i / (size // 2)
        col = mix((24, 92, 58), (8, 22, 18), t)
        d.ellipse([128 - i, 128 - i, 128 + i, 128 + i], fill=rgba(col, 255))
    d.ellipse([8, 8, 248, 248], outline=(255, 208, 70, 255), width=7)
    d.ellipse([18, 18, 238, 238], outline=(255, 236, 160, 130), width=2)
    head_path = ASSETS / "snakes" / "skin-zelena" / "head.png"
    head = Image.open(head_path).convert("RGBA").resize((236, 236), Image.LANCZOS).rotate(-18, resample=Image.BICUBIC, expand=False)
    # izrez na krog
    mask = Image.new("L", (size, size), 0)
    md = ImageDraw.Draw(mask)
    md.ellipse([20, 20, 236, 236], fill=255)
    layer = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    layer.alpha_composite(head, (10, 18))
    layer.putalpha(Image.composite(layer.getchannel("A"), Image.new("L", (size, size), 0), mask))
    img = Image.alpha_composite(img, layer)
    img.save(ASSETS / "icon.png")


# ---------------------------------------------------------------------------
# Zagon
# ---------------------------------------------------------------------------

def main():
    for sub in ("snakes", "floors", "objects", "Fonts"):
        (ASSETS / sub).mkdir(parents=True, exist_ok=True)
    generate_snakes()
    for name in THEMES:
        for v in range(4):
            make_floor(name, v, list(THEMES).index(name))
        print("floor", name)
    make_apple()
    print("apple")
    for v in range(3):
        make_rock(v)
    print("rocks")
    make_ice()
    make_portal("a", "#38BDF8")
    make_portal("b", "#F472B6")
    make_portal("c", "#A78BFA")
    print("portals")
    for state in ("calm", "warning", "eruption"):
        make_vent(state)
    print("vents")
    make_guard()
    make_fog()
    print("guard, fog")
    make_icon()
    print("icon")
    print("Končano:", ASSETS)


if __name__ == "__main__":
    main()
