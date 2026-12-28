"""Generates every sprite for Heartbreak Run. Run from the project root:
    python AgentScripts/make_art.py [contact_sheet.png]
Characters are drawn from a small 2D rig so every frame shares one style. 128 px = 1 unit."""
import glob
import math
import os
import random
import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

S = 4
OUT = "Assets/Sprites"
INK = "#1B1B2F"
PAL = dict(cyan="#2EC4F0", red="#E5383B", gold="#FFC857", coral="#FF6B8A", cream="#FFF4E0",
           skin="#FFD3B0", hair="#6B3F2A", steel="#8FA6C4")


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    return "#%02x%02x%02x" % tuple(round(a[i] + (b[i] - a[i]) * t) for i in range(3))


def rot(x, y, deg):
    r = math.radians(deg)
    return x * math.cos(r) - y * math.sin(r), x * math.sin(r) + y * math.cos(r)


def limb(p, a, l):
    """Point l away from p; 0 degrees hangs down, positive swings forward (right)."""
    r = math.radians(a)
    return p[0] + math.sin(r) * l, p[1] - math.cos(r) * l


def smooth(pts, n=8):
    out, m = [], len(pts)
    for i in range(m):
        p0, p1, p2, p3 = (pts[(i + k - 1) % m] for k in range(4))
        for j in range(n):
            t = j / n
            out.append(tuple(.5 * (2 * p1[k] + (p2[k] - p0[k]) * t + (2 * p0[k] - 5 * p1[k] + 4 * p2[k] - p3[k]) * t * t
                                   + (3 * p1[k] - p0[k] - 3 * p2[k] + p3[k]) * t ** 3) for k in (0, 1)))
    return out


class Canvas:
    def __init__(self, w, h, ox=None, oy=0, k=1.0):
        self.w, self.h, self.k = w, h, k
        self.ox = w / 2 if ox is None else ox
        self.oy = oy
        self.dy = 0
        self.img = Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))

    def pt(self, p):
        return (self.ox + p[0] * self.k) * S, (self.h - self.oy - (p[1] + self.dy) * self.k) * S

    def _stamp(self, fn, col, ol, shade):
        size = self.img.size
        if ol:
            m = Image.new("L", size, 0)
            fn(ImageDraw.Draw(m), ol)
            self.img.paste(Image.new("RGBA", size, rgb(INK) + (255,)), (0, 0), m)
        m = Image.new("L", size, 0)
        fn(ImageDraw.Draw(m), 0)
        self.img.paste(Image.new("RGBA", size, rgb(col) + (255,)), (0, 0), m)
        if shade:
            d = int(shade * self.k * S)
            sh = ImageChops.subtract(m, ImageChops.offset(m, d, -d))
            self.img.paste(Image.new("RGBA", size, rgb(mix(col, "#1a1440", .28)) + (255,)), (0, 0), sh)

    def line(self, pts, width, col, ol=3, shade=0):
        q = [self.pt(p) for p in pts]

        def fn(d, g):
            w = (width + 2 * g) * self.k * S
            d.line(q, fill=255, width=max(1, int(w)), joint="curve")
            for x, y in q:
                d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=255)
        self._stamp(fn, col, ol, shade)

    def poly(self, pts, col, ol=3, shade=0, curve=False):
        q = [self.pt(p) for p in (smooth(pts) if curve else pts)]

        def fn(d, g):
            d.polygon(q, fill=255)
            if g:
                w = 2 * g * self.k * S
                d.line(q + [q[0], q[1]], fill=255, width=int(w), joint="curve")
                for x, y in q:
                    d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=255)
        self._stamp(fn, col, ol, shade)

    def oval(self, c, rx, ry, col, ol=3, shade=0, a=0):
        pts = []
        for t in range(36):
            dx, dy = rot(rx * math.cos(t * math.pi / 18), ry * math.sin(t * math.pi / 18), a)
            pts.append((c[0] + dx, c[1] + dy))
        self.poly(pts, col, ol, shade)

    def save(self, name):
        path = f"{OUT}/{name}.png"
        os.makedirs(os.path.dirname(path), exist_ok=True)
        im = self.img.resize((self.w, self.h), Image.LANCZOS)
        im.save(path)
        return im


# ------------------------------------------------------------------ characters
LEG, TORSO, HEAD = 21, 38, 33
STAND = dict(lean=0, legs=((6, 2), (-7, -9)), arms=((12, 26), (-12, 4)), head=0, bob=0)


def face(c, hp, mood, lash=False):
    ex, ey = hp[0] + 9, hp[1] - 2
    for dx in (0, 15):
        if mood == "laugh":
            c.line([(ex + dx - 5, ey - 2), (ex + dx, ey + 3), (ex + dx + 5, ey - 2)], 2.8, INK, 0)
            continue
        if mood == "shut":
            c.line([(ex + dx - 4, ey), (ex + dx + 4, ey - 1)], 2.6, INK, 0)
            continue
        c.oval((ex + dx, ey), 3.9, 6.6, INK, 0)
        c.oval((ex + dx + 1.4, ey + 2.6), 1.5, 2, "#FFFFFF", 0)
        if lash:
            c.line([(ex + dx - 4, ey + 6), (ex + dx + 4.5, ey + 7.5)], 2.4, INK, 0)
    if mood in ("angry", "laugh"):
        c.line([(ex - 5, ey + 13), (ex + 4, ey + 8)], 2.8, INK, 0)
        c.line([(ex + 11, ey + 8), (ex + 20, ey + 13)], 2.8, INK, 0)
    elif mood == "sad":
        c.line([(ex - 5, ey + 10), (ex + 4, ey + 14)], 2.8, INK, 0)
        c.line([(ex + 11, ey + 14), (ex + 20, ey + 10)], 2.8, INK, 0)


def mouth(c, hp, mood):
    x, y = hp[0] + 16, hp[1] - 16
    if mood in ("sad", "shut"):
        c.line([(x - 5, y - 2), (x, y + 1), (x + 5, y - 2)], 2.4, INK, 0)
    elif mood == "shout":
        c.oval((x, y), 5, 6, "#7A1F2B", 2)
    elif mood == "laugh":
        c.poly([(x - 12, y + 6), (x + 11, y + 7), (x + 8, y - 6), (x, y - 10), (x - 8, y - 6)], "#7A1F2B", 2.4)
        c.poly([(x - 10, y + 5), (x + 9, y + 6), (x + 8, y + 1.5), (x - 8.5, y + .5)], "#FFFFFF", 0)
        c.oval((x, y - 6.5), 4.5, 2.4, PAL["coral"], 0)
    elif mood == "angry":
        c.line([(x - 5, y), (x + 5, y)], 2.4, INK, 0)
    else:
        c.line([(x - 5, y + 1), (x, y - 2), (x + 5, y + 1)], 2.4, INK, 0)


OUTFITS = {
    "suit": dict(top="#34406B", leg="#2A3458", arm="#34406B", shoe="#1F1A24", hand=PAL["skin"]),
    "black": dict(top="#33323F", leg="#282733", arm="#33323F", shoe="#16151C", hand=PAL["skin"]),
    "armor": dict(top="#33323F", leg="#282733", arm="#33323F", shoe="#3D4C69", hand="#3D4C69"),
    "ninja": dict(top="#33323F", leg="#282733", arm="#33323F", shoe="#3D4C69", hand="#3D4C69"),
    "bare": dict(top="#33323F", leg="#282733", arm="#33323F", shoe="#3D4C69", hand="#3D4C69"),
    "lina": dict(top=PAL["coral"], leg=PAL["skin"], arm=PAL["skin"], shoe="#C43D5F", hand=PAL["skin"]),
    "guard": dict(top="#B5303F", leg="#3A2A3A", arm="#8E2433", shoe="#241A28", hand="#3A2A3A"),
    "boss": dict(top="#3E2A5C", leg="#2A1D40", arm="#4B3470", shoe="#1A1228", hand="#1A1228"),
}


def knife(c, h, a=90):
    c.line([h, limb(h, a, 8)], 5, PAL["gold"], 2.2)
    b = limb(h, a, 9)
    c.poly([limb(b, a + 90, 5), limb(b, a, 26), limb(b, a - 90, 5)], "#DDE7F2", 2.4)


def katana(c, h, a):
    c.line([limb(h, a + 180, 9), limb(h, a, 8)], 6, PAL["red"], 2.4)
    b, t = limb(h, a, 12), limb(h, a + 4, 74)
    c.poly([limb(b, a + 90, 3.5), limb(limb(h, a + 2, 52), a + 90, 4.5), t, limb(b, a - 90, 3.5)], "#DDE7F2", 2.4)
    c.line([limb(b, a + 90, 8), limb(b, a - 90, 8)], 4, PAL["gold"], 2.2)


def cowl(c, x, y, k=1.0):
    """The ninja mask when nobody is wearing it."""
    c.poly([(x - 20 * k, y - 12 * k), (x - 22 * k, y + 8 * k), (x, y + 20 * k), (x + 22 * k, y + 8 * k), (x + 19 * k, y - 13 * k), (x, y - 8 * k)], "#33323F", 3, 4, True)
    c.line([(x - 20 * k, y + 5 * k), (x + 20 * k, y + 5 * k)], 8 * k, PAL["red"], 2.6)
    c.oval((x + 4 * k, y + 5 * k), 5 * k, 4.5 * k, PAL["steel"], 2)


def tumbler(c, h):
    x, y = h[0] + 6, h[1] - 4
    c.poly([(x - 8, y + 19), (x - 6, y), (x + 7, y), (x + 9, y + 19)], "#E4F1FA", 2.4)
    c.poly([(x - 6.5, y + 11), (x - 5, y + 1.5), (x + 6, y + 1.5), (x + 7.5, y + 11)], "#E8963A", 0)


def figure(c, kind, pose, mood="happy", ph=0.0):
    o = OUTFITS[kind]
    p = {**STAND, **pose}
    hip = (0, LEG * 2 + 6)
    legs = []
    for a1, a2 in p["legs"]:
        knee = limb(hip, a1, LEG)
        legs.append((hip, knee, limb(knee, a2, LEG), a2))
    c.dy = -min(min(l[1][1], l[2][1]) for l in legs) + 6 + p["bob"]

    def T(x, y):
        q = rot(x, y, -p["lean"])
        return hip[0] + q[0], hip[1] + q[1]

    hp = T(2, TORSO + HEAD * .82)
    wave = math.sin(ph * 2 * math.pi)
    armored = kind in ("armor", "ninja", "bare", "guard")
    trim = PAL["gold"] if kind == "guard" else PAL["steel"]

    def leg(i):
        h, k, f, a2 = legs[i]
        col = o["leg"] if i == 0 else mix(o["leg"], INK, .35)
        h = (h[0] + (4 if i == 0 else -4), h[1])
        c.line([h, k, f], 9 if kind == "lina" else 12, col)
        toe = p.get("toe", a2 * .8)
        t = rot(9, 0, toe if toe < 0 else toe * .3)
        c.line([(f[0] - 1, f[1] - 1), (f[0] + t[0], f[1] + t[1] - 1)], 10, o["shoe"])

    def arm(i):
        a1, a2 = p["arms"][i]
        s = T(8 if i == 0 else -9, TORSO - 8)
        e = limb(s, a1, 17)
        h = limb(e, a2, 17)
        col = o["arm"] if i == 0 else mix(o["arm"], INK, .3)
        c.line([s, e, h], 8 if kind == "lina" else 10.5, col)
        if armored:
            c.line([((e[0] + h[0]) / 2, (e[1] + h[1]) / 2), h], 11, trim, 2.5)
        c.oval(h, 6.2, 6.2, o["hand"], 2.6)
        return h

    # behind the body
    if kind == "lina":
        c.poly([(hp[0] - 4, hp[1] + 32), (hp[0] - 36, hp[1] + 14), (hp[0] - 40 - 4 * wave, hp[1] - 24), (hp[0] - 30 - 6 * wave, hp[1] - 58),
                (hp[0] - 8, hp[1] - 52), (hp[0] + 6, hp[1] - 20)], "#3B2338", 3, 4, True)
    if kind in ("ninja", "bare"):
        if p.get("fast"):
            tail = [T(-6, TORSO), T(-26, TORSO + 4 + 5 * wave), T(-46, TORSO - 2 - 6 * wave), T(-66, TORSO + 3 + 8 * wave)]
        else:
            tail = [T(-6, TORSO), T(-18, TORSO - 10), T(-24 - 3 * wave, TORSO - 24), T(-28 + 3 * wave, TORSO - 38)]
        c.line(tail, 9, PAL["cyan"], 3, 2)
        c.line([T(24, 2), T(-34, TORSO - 4)], 7, "#5A5780")
        if "katana" not in p:
            c.line([T(-38, TORSO - 2), T(-56, TORSO + 8)], 7, PAL["red"])
            c.oval(T(-36, TORSO - 3), 3.5, 8, PAL["gold"], 2.5, 0, 28)
    if kind == "boss":
        c.poly([T(-14, TORSO + 4), T(-34, 10 + 4 * wave), T(-46 - 5 * wave, -32), T(-20, -26 + 3 * wave), T(6, -30), T(16, TORSO)],
               "#2A1D40", 3, 5, True)
    arm(1)
    leg(1)
    leg(0)

    # torso
    w, b = (19, 15) if kind in ("guard", "boss") else (15, 12)
    if kind == "lina":
        c.poly([T(-12, 10), T(-25 - 2 * wave, -20), T(-8, -23), T(8, -22), T(25 - 2 * wave, -19), T(12, 10)], PAL["coral"], 3, 5)
        c.poly([T(-11, TORSO - 2), T(-10, 8), T(10, 8), T(11, TORSO - 2)], PAL["coral"], 3, 4)
        c.line([T(-11, 9), T(11, 9)], 5, PAL["cream"], 0)
    else:
        c.poly([T(-w, TORSO - 1), T(-b, -3), T(b, -3), T(w, TORSO - 1)], o["top"], 3, 5)
    if kind == "suit":
        c.poly([T(1, TORSO), T(7, 14), T(14, TORSO)], "#FFFFFF", 0)
        c.poly([T(6, TORSO - 2), T(5, 20), T(8, 14), T(11, 20), T(10, TORSO - 2)], PAL["red"], 0)
    if kind in ("armor", "ninja", "bare"):
        c.poly([T(-13, TORSO - 2), T(-12, 14), T(2, 9), T(14, 14), T(15, TORSO - 2)], PAL["steel"], 2.6, 5)
        c.line([T(2, 11), T(2, TORSO - 3)], 2, mix(PAL["steel"], INK, .5), 0)
        c.line([T(-12, 3), T(12, 3)], 6, PAL["red"], 2.4)
    if kind == "guard":
        for yy in (28, 18, 8):
            c.line([T(-w + 1, yy), T(w - 1, yy)], 2.4, PAL["gold"], 0)
    if kind == "boss":
        c.line([T(-b, 4), T(b, 4)], 7, PAL["gold"], 2.4)
        c.line([T(-9, TORSO - 2), T(6, 8)], 4, "#6A4A9C", 0)
    if kind in ("ninja", "bare"):
        c.line([T(-10, TORSO), T(13, TORSO - 1)], 12, PAL["cyan"], 3, 3)

    if p.get("wound"):
        c.poly([T(-9, 26), T(-3, 33), T(6, 30), T(10, 22), T(5, 12), T(2, 4), T(-2, 13), T(-8, 18)], "#8E1526", 0, 0, True)

    # head
    x, y = hp
    if kind in ("suit", "black", "armor", "bare"):
        c.oval(hp, HEAD, HEAD * .94, PAL["skin"], 3, 5)
        c.poly([(x - 34, y - 6), (x - 37, y + 14), (x - 22, y + 34), (x + 4, y + 41), (x + 28, y + 30), (x + 34, y + 12), (x + 22, y + 17),
                (x + 12, y + 12), (x - 2, y + 18), (x - 14, y + 8), (x - 20, y - 4), (x - 26, y - 14)], PAL["hair"], 3, 4, True)
        c.oval((x - 15, y - 5), 6, 7, PAL["skin"], 2.4)
        face(c, hp, mood)
        mouth(c, hp, mood)
    elif kind == "lina":
        c.oval(hp, HEAD, HEAD * .94, PAL["skin"], 3, 5)
        c.poly([(x - 33, y - 14), (x - 36, y + 12), (x - 20, y + 33), (x + 6, y + 38), (x + 29, y + 26), (x + 33, y + 6), (x + 18, y + 14),
                (x + 2, y + 20), (x - 14, y + 12), (x - 22, y - 6)], "#3B2338", 3, 4, True)
        for a in range(5):
            q = rot(0, 6, a * 72)
            c.oval((x - 14 + q[0], y + 26 + q[1]), 4.5, 4.5, PAL["cream"], 1.5)
        c.oval((x - 14, y + 26), 3.4, 3.4, PAL["gold"], 0)
        face(c, hp, mood, lash=True)
        mouth(c, hp, mood)
        c.oval((x + 3, y - 13), 4, 2.5, "#FF9DA8", 0)
        c.oval((x + 28, y - 13), 3, 2.5, "#FF9DA8", 0)
    elif kind == "ninja":
        for off in (4, -6):
            base = (x - 30, y + 12)
            if p.get("fast"):
                pts = [base, (base[0] - 16, base[1] + off + 5 * wave), (base[0] - 32, base[1] + off * 1.6 - 6 * wave)]
            else:
                pts = [base, (base[0] - 9, base[1] - 10 + off), (base[0] - 12 - 3 * wave, base[1] - 26 + off)]
            c.line(pts, 6.5, PAL["red"], 2.6)
        c.oval(hp, HEAD, HEAD * .96, "#33323F", 3, 6)
        c.poly([(x - 8, y + 8), (x + 12, y + 11), (x + 31, y + 7), (x + 32, y - 8), (x + 12, y - 12), (x - 8, y - 9)], PAL["skin"], 2.4, 0, True)
        c.line([(x - 31, y + 12), (x - 8, y + 17), (x + 14, y + 17), (x + 31, y + 12)], 8, PAL["red"], 2.6)
        c.oval((x + 14, y + 17), 7, 5.5, PAL["steel"], 2)
        face(c, hp, "happy" if mood == "angry" else mood)
    elif kind == "guard":
        c.oval(hp, HEAD, HEAD * .94, "#3A2A3A", 3, 5)
        c.poly([(x - 38, y - 8), (x - 34, y + 18), (x - 14, y + 36), (x + 14, y + 36), (x + 32, y + 18), (x + 37, y + 6), (x + 4, y + 10),
                (x - 18, y + 6), (x - 22, y - 14)], "#B5303F", 3, 5)
        c.poly([(x + 2, y + 18), (x - 6, y + 46), (x + 10, y + 30), (x + 28, y + 46), (x + 20, y + 17)], PAL["gold"], 2.6, 2)
        for dx in (8, 23):
            c.poly([(x + dx - 6, y + 4), (x + dx + 6, y - 1), (x + dx + 3, y - 6), (x + dx - 5, y - 4)], PAL["gold"], 0)
    elif kind == "boss":
        c.poly([(x - 40, y - 20), (x - 38, y + 16), (x - 12, y + 42), (x + 18, y + 38), (x + 37, y + 14), (x + 34, y - 20), (x, y - 34)],
               "#4B3470", 3, 6, True)
        c.oval((x + 8, y - 1), 24, 26, "#1A1228", 2)
        c.oval((x + 10, y - 1), 21, 23, PAL["cream"], 2, 4)
        c.poly([(x - 3, y + 7), (x + 8, y + 3), (x + 6, y - 2), (x - 2, y - 1)], PAL["red"], 1.6)
        c.poly([(x + 13, y + 3), (x + 24, y + 7), (x + 22, y - 1), (x + 14, y - 2)], PAL["red"], 1.6)
        if mood == "laugh":  # the mask splits into a jagged grin
            c.poly([(x - 5, y - 5), (x + 10, y - 8), (x + 26, y - 5), (x + 20, y - 17), (x + 10, y - 21), (x + 1, y - 17)], "#1A1228", 1.6)
            for dx in (0, 7, 14):
                c.poly([(x + dx - 1, y - 7), (x + dx + 5, y - 7), (x + dx + 2, y - 12)], PAL["cream"], 0)
        else:
            c.line([(x + 3, y - 13), (x + 9, y - 10), (x + 18, y - 13)], 2.6, INK, 0)
        if p.get("hurt"):  # plasters from the fight
            c.line([(x - 26, y + 14), (x - 10, y + 28)], 8, "#F0C9A0", 2.4)
            c.line([(x - 25, y + 28), (x - 11, y + 14)], 8, "#F0C9A0", 2.4)

    # front arm and what it holds
    h = arm(0)
    if armored:
        c.oval(T(9, TORSO - 6), 8.5, 7, trim, 2.6, 3)
    if kind == "boss":
        c.oval(T(10, TORSO - 6), 10, 8, "#6A4A9C", 2.6, 3)
    if p.get("ring"):
        c.poly([(h[0] + 2, h[1] - 1), (h[0] + 16, h[1] - 1), (h[0] + 16, h[1] + 9), (h[0] + 2, h[1] + 9)], PAL["red"], 2.4)
        c.oval((h[0] + 9, h[1] + 15), 4, 4, PAL["gold"], 2)
        c.oval((h[0] + 9, h[1] + 20), 3, 3, "#E8FBFF", 1.6)
    if "katana" in p:
        katana(c, h, p["katana"])
    if p.get("mask"):
        cowl(c, h[0] + 3, h[1] - 12, .8)
    if p.get("glass"):
        tumbler(c, h)
        c.line([(h[0] + 1, h[1] + 1), (h[0] + 11, h[1] + 2)], 5, o["hand"], 2)
    if p.get("star"):
        shuriken(c, 15, (h[0] + 5, h[1] + 4))
    if p.get("knife"):
        knife(c, h, 60)
    if kind == "guard":
        a = p["arms"][0][1] + 78
        c.line([limb(h, a + 180, 22), limb(h, a, 34)], 5, "#7A5230")
        t = limb(h, a, 34)
        c.poly([limb(t, a + 90, 6), limb(h, a, 52), limb(t, a - 90, 6)], "#DDE7F2", 2.4)


def run_pose(i, n=8, amp=44, lean=10, arms=1.0, **kw):
    ph = i / n * 2 * math.pi

    def lg(q):
        th = 8 + amp * math.sin(q)
        return th, th - (14 + 66 * max(0, math.cos(q)))

    def ar(q):
        a = -42 * arms * math.sin(q)
        return a, a + 70 * arms
    return dict(lean=lean, legs=(lg(ph), lg(ph + math.pi)), arms=(ar(ph), ar(ph + math.pi)), bob=3 * abs(math.sin(ph)), **kw)


def frame(name, kind, pose, mood="happy", ph=0, size=256, k=1.18):
    c = Canvas(size, size, None, 16, k)
    figure(c, kind, pose, mood, ph)
    c.save("Characters/" + name)


def characters():
    def idle(i, **kw):
        s = math.sin(i / 4 * 2 * math.pi)
        return {**dict(lean=1.5 * s, arms=((12 + 2 * s, 28 + 4 * s), (-12, 4)), legs=((7, 1 - s), (-7, -9 + s))), **kw}

    for i in range(4):
        frame(f"ninja_idle_{i}", "ninja", idle(i), "angry", i / 4)
        for o, m in (("suit", "sad"), ("black", "sad"), ("armor", "angry")):
            frame(f"{o}_idle_{i}", o, idle(i), m, i / 4)
        frame(f"lina_idle_{i}", "lina", idle(i), "happy", i / 4)
        frame(f"lina_sad_{i}", "lina", idle(i, arms=((30, 70), (-8, 8))), "sad", i / 4)
        frame(f"boss_idle_{i}", "boss", idle(i), "angry", i / 4, 384, 1.7)
    for i in range(8):
        frame(f"ninja_run_{i}", "ninja", run_pose(i, fast=True, lean=16), "angry", i / 4)
        frame(f"suit_run_{i}", "suit", run_pose(i), "shout", i / 4)
        frame(f"boss_run_{i}", "boss", run_pose(i, 8, 34, 8, .7), "angry", i / 4, 384, 1.7)
        frame(f"boss_carry_{i}", "boss", {**run_pose(i, 8, 34, 4), "arms": ((150, 170), (-150, -172))}, "angry", i / 4, 384, 1.7)
    for i in range(6):
        frame(f"guard_walk_{i}", "guard", run_pose(i, 6, 26, 4, .25), "angry", i / 3)
    frame("ninja_jump_0", "ninja", dict(lean=6, legs=((62, -28), (-12, -58)), arms=((120, 150), (-60, -20)), fast=True), "angry", .2)
    frame("ninja_fall_0", "ninja", dict(lean=-2, legs=((34, -8), (-26, -44)), arms=((100, 130), (-100, -130)), fast=True), "angry", .6)
    throw = (((-70, 20), (30, 60), -8), ((150, 170), (-20, 20), 2), ((92, 88), (-50, -10), 18), ((60, 70), (-30, 0), 12))
    for i, (a, b, l) in enumerate(throw):
        frame(f"ninja_throw_{i}", "ninja", dict(lean=l, legs=((24, 6), (-22, -34)), arms=(a, b), fast=True), "angry", i / 4)
    frame("ninja_hurt_0", "ninja", dict(lean=-22, legs=((44, 20), (10, -20)), arms=((120, 150), (80, 120)), fast=True), "shut", .3)
    for i in range(2):
        frame(f"suit_kneel_{i}", "suit", dict(lean=2 + i, legs=((88, -2), (-12, -84)), arms=((74 + 2 * i, 96), (-10, 20)), ring=True, toe=0), "happy", i / 2)
        frame(f"lina_carried_{i}", "lina", dict(lean=8 - 16 * i, legs=((30 - 50 * i, 10), (-20 + 45 * i, -40)),
                                                arms=((140 - 30 * i, 160), (-130 + 40 * i, -150)), toe=-10), "shout", i / 2)
    for i, (a, l, kn) in enumerate((((-60, 10), -8, True), ((150, 175), 0, True), ((95, 88), 16, False))):
        frame(f"boss_throw_{i}", "boss", dict(lean=l, legs=((24, 6), (-22, -34)), arms=(a, (-30, 10)), knife=kn), "angry", i / 3, 384, 1.7)
    cutscene_frames(idle)
    frame("boss_hurt_0", "boss", dict(lean=-18, legs=((40, 16), (8, -20)), arms=((110, 140), (70, 110))), "angry", .4, 384, 1.7)


def cutscene_frames(idle):
    """Poses only the cutscenes use. "bare" is the ninja with the mask off."""
    for i, (a, l) in enumerate((((40, 130), 4), ((60, 120), 8), ((105, 120), -8))):
        frame(f"suit_tear_{i}", "suit", dict(lean=l, arms=(a, (-a[0], -a[1] + (0 if i == 2 else 160)))), "angry", i / 3)
    for i in range(2):
        frame(f"black_brace_{i}", "black", dict(lean=-5 - 2 * i, legs=((20, 2), (-20, -26)), arms=((98 + 4 * i, 112), (-98 - 4 * i, -112))), "angry", i / 2)
    for i, a in enumerate(((30, 90), (48, 150), (52, 160))):
        frame(f"armor_fist_{i}", "armor", dict(lean=2, arms=(a, (-16, 4))), "angry", i / 3)
    draw = (((170, 210), None, -6), ((165, 190), 200, -4), ((120, 110), 80, 14), ((84, 74), 62, 20), ((84, 74), 60, 20))
    for i, (a, k, l) in enumerate(draw):
        kw = {} if k is None else dict(katana=k)
        frame(f"ninja_draw_{i}", "ninja", dict(lean=l, legs=((34, 8), (-28, -38)), arms=(a, (-60, -20)), fast=True, **kw), "angry", i / 5, 384)
    frame("ninja_unmask_0", "ninja", dict(arms=((60, 140), (-12, 4))), "happy", 0)
    frame("ninja_unmask_1", "ninja", dict(lean=4, arms=((95, 165), (-12, 4))), "shut", .2)
    frame("ninja_unmask_2", "bare", dict(lean=-6, arms=((130, 110), (-14, 4)), mask=True), "shut", .4)
    frame("ninja_unmask_3", "bare", dict(lean=0, arms=((50, 60), (-12, 4)), mask=True), "happy", .6)
    for i in range(4):
        frame(f"bare_idle_{i}", "bare", idle(i), "happy", i / 4)
        frame(f"bare_sad_{i}", "bare", idle(i, arms=((6, 12), (-8, 2)), lean=5), "sad", i / 4)
        frame(f"bare_angry_{i}", "bare", idle(i, arms=((34, 60), (-30, 10)), star=True), "angry", i / 4)
        frame(f"bare_glass_{i}", "bare", idle(i, arms=((58 + math.sin(i * math.pi / 2), 112), (-12, 4))) | dict(glass=True), "sad", i / 4)
        frame(f"boss_glass_{i}", "boss", idle(i, arms=((58 + math.sin(i * math.pi / 2), 112), (-12, 4))) | dict(glass=True, hurt=True), "angry", i / 4, 384, 1.7)
    for i, a in enumerate(((60, 140), (82, 168), (84, 172), (60, 140))):
        frame(f"bare_sip_{i}", "bare", dict(lean=-3 * (i in (1, 2)), arms=(a, (-12, 4)), glass=True), "shut", i / 4)
        frame(f"boss_sip_{i}", "boss", dict(lean=-3 * (i in (1, 2)), arms=(a, (-12, 4)), glass=True, hurt=True), "angry", i / 4, 384, 1.7)
    for i, a in enumerate(((70, 118), (88, 104), (80, 108))):
        frame(f"bare_toast_{i}", "bare", dict(lean=4 * i, arms=(a, (-12, 4)), glass=True), "sad", i / 4)
        frame(f"boss_toast_{i}", "boss", dict(lean=4 * i, arms=(a, (-12, 4)), glass=True, hurt=True), "angry", i / 4, 384, 1.7)
    # Laughing: thrown back, shoulders pumping, a hand on the belly
    for i, (l, up) in enumerate(((-9, 0), (-14, 4), (-18, 1), (-13, 5))):
        laugh = dict(lean=l, bob=up, arms=((62 + 5 * up, 104 + 4 * up), (30, 95 - 3 * up)), glass=True)
        frame(f"bare_laugh_{i}", "bare", laugh, "laugh", i / 4)
        frame(f"boss_laugh_{i}", "boss", dict(laugh, hurt=True), "laugh", i / 4, 384, 1.7)
    frame("bare_throw_0", "bare", dict(lean=-8, legs=((24, 6), (-22, -34)), arms=((150, 190), (30, 60)), star=True), "angry", 0)
    frame("bare_throw_1", "bare", dict(lean=18, legs=((24, 6), (-22, -34)), arms=((92, 88), (-50, -10)), fast=True), "angry", .5)
    frame("lina_fall_0", "lina", dict(lean=-16, legs=((26, 8), (4, -18)), arms=((100, 130), (70, 110)), wound=True), "shout", .2)
    frame("lina_fall_1", "lina", dict(lean=0, legs=((7, 3), (-9, -14)), arms=((34, 52), (-46, -30)), wound=True, toe=-20), "shut", .2)
    for i in range(6):
        frame(f"lina_walk_{i}", "lina", run_pose(i, 6, 24, 2, .3), "sad", i / 3)


# ------------------------------------------------------------------ props
def car(full):
    """The getaway car, facing right. Wheels are separate sprites so they can spin."""
    k, ox, oy = 1.35, 288, 10
    c = Canvas(576, 264, ox, oy, k)
    c.poly([(-196, 34), (-198, 90), (-122, 106), (-86, 162), (54, 162), (100, 106), (180, 94), (197, 70), (197, 34)], "#33284E", 4, 10)
    windows = [[(-104, 108), (-74, 150), (-20, 150), (-20, 108)], [(-8, 108), (-8, 150), (46, 150), (80, 108)]]
    for w in windows:
        c.poly(w, "#4F6C8C", 3.5)
    if full:
        for w, x, kind, mood, kk in ((windows[0], -52, "lina", "shout", .86), (windows[1], 26, "boss", "angry", .74)):
            t = Canvas(576, 264, ox + x * k, oy + 127 * k - 118 * kk, kk)
            figure(t, kind, dict(arms=((120, 160), (-20, 0))) if kind == "lina" else {}, mood)
            m = Image.new("L", c.img.size, 0)
            ImageDraw.Draw(m).polygon([c.pt(q) for q in w], fill=255)
            c.img.paste(t.img, (0, 0), ImageChops.multiply(m, t.img.getchannel("A")))
    for w in windows:
        c.line([(w[0][0] + 22, 114), (w[0][0] + 40, 144)] if w is windows[0] else [(40, 114), (28, 144)], 4, "#A9C8E0", 0)
    c.line([(-192, 72), (192, 72)], 5, "#6A4A9C", 0)
    c.line([(-14, 44), (-14, 104)], 3, INK, 0)
    for x in (-34, 22):
        c.line([(x, 88), (x + 12, 88)], 4, PAL["steel"], 2)
    c.oval((190, 80), 8, 11, "#FFE9B0", 3)
    c.oval((-194, 80), 5, 10, PAL["red"], 3)
    c.line([(-200, 40), (200, 40)], 9, "#6C7A96", 3, 2)
    for x in (-118, 118):
        c.oval((x, 36), 36, 36, INK, 0)
    c.save("Props/car_full" if full else "Props/car")


def prop(name, w, h, fn, oy=0):
    c = Canvas(w, h, None, oy)
    fn(c)
    c.save("Props/" + name)


def star_pts(n, r1, r2, off=0.0):
    return [(math.cos(math.pi * i / n + off) * (r2 if i % 2 else r1), math.sin(math.pi * i / n + off) * (r2 if i % 2 else r1)) for i in range(2 * n)]


def heart_pts(r):
    ts = [i / 40 * 2 * math.pi for i in range(40)]
    return [(r * .062 * 16 * math.sin(t) ** 3,
             r * .062 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) + r * .1) for t in ts]


def shuriken(c, r, at=(0, 0)):
    c.poly([(x + at[0], y + at[1]) for x, y in star_pts(4, r, r * .36, math.pi / 4)], "#C9D8EA", 3, r * .12)
    c.oval(at, r * .2, r * .2, INK, 0)


def props():
    prop("shuriken", 64, 64, lambda c: shuriken(c, 26), 32)
    prop("knife", 64, 32, lambda c: knife(c, (-18, 0), 90), 16)

    def heart(c):
        c.poly(heart_pts(26), PAL["coral"], 4, 5)
        c.oval((-11, 13), 5, 4, "#FFFFFF", 0, 0, 30)
    prop("heart", 72, 72, heart, 36)
    prop("heart_empty", 72, 72, lambda c: c.poly(heart_pts(26), "#3A3A5C", 4), 36)

    def bundle(c):
        shuriken(c, 22, (-11, -8))
        shuriken(c, 22, (12, -6))
        shuriken(c, 24, (0, 10))
    prop("ammo", 88, 88, bundle, 44)

    def key(c):
        c.line([(0, 4), (0, -30)], 8, PAL["gold"], 3.5, 2)
        c.line([(0, -28), (11, -28)], 7, PAL["gold"], 3.5)
        c.line([(0, -17), (9, -17)], 7, PAL["gold"], 3.5)
        c.oval((0, 18), 17, 17, PAL["gold"], 3.5, 4)
        c.oval((0, 18), 7, 7, "#8A5A1E", 2)
    prop("key", 72, 88, key, 44)

    def spikes(c):
        for x in (-42, 0, 42):
            c.poly([(x - 20, 0), (x, 52), (x + 20, 0)], "#C9D8EA", 3.5, 8)
        c.line([(-60, 3), (60, 3)], 8, "#4A4A66", 3)
    prop("spikes", 144, 64, spikes, 3)

    def gate(opened):
        def fn(c):
            c.poly([(-84, 0), (-84, 196), (84, 196), (84, 0)], "#FFE9B0" if opened else "#3B2A4A", 4)
            if not opened:
                for x in range(-60, 61, 24):
                    c.line([(x, 4), (x, 190)], 8, "#6C7A96", 2.6, 2)
                for y in (50, 130):
                    c.line([(-76, y), (76, y)], 8, "#6C7A96", 2.6)
                c.line([(-13, 108), (-13, 124), (13, 124), (13, 108)], 6, "#C9D8EA", 3)
                c.poly([(-22, 72), (-22, 106), (22, 106), (22, 72)], PAL["gold"], 4, 5)
                c.oval((0, 92), 5, 5, INK, 0)
            for s in (-1, 1):
                c.line([(s * 88, 8), (s * 88, 206)], 22, PAL["red"], 4, 5)
                c.line([(s * 88, 8), (s * 88, 20)], 28, "#33323F", 4)
            c.line([(-104, 182), (104, 182)], 15, PAL["red"], 4, 4)
            c.poly([(-134, 212), (-124, 234), (124, 234), (134, 212)], "#33323F", 4, 5)
        return fn
    prop("gate_closed", 288, 256, gate(False), 6)
    prop("gate_open", 288, 256, gate(True), 6)

    def barrel(c):
        c.poly([(-30, 2), (-37, 40), (-31, 78), (31, 78), (37, 40), (30, 2)], "#8A3B2E", 4, 8, True)
        for y in (16, 62):
            c.line([(-31, y), (31, y)], 7, "#4A4A66", 2.6)
        c.oval((0, 78), 30, 8, "#2A1418", 4)
        c.oval((0, 78), 23, 5, "#FF9A3C", 0)
    prop("barrel", 96, 96, barrel, 5)

    def flame(c):
        c.poly([(0, 56), (12, 32), (21, 12), (13, -8), (0, -13), (-13, -8), (-21, 12), (-9, 28)], "#FF6A2B", 0, 0, True)
        c.poly([(1, 32), (9, 14), (7, -4), (0, -9), (-8, -4), (-9, 10)], PAL["gold"], 0, 0, True)
    prop("flame", 64, 80, flame, 16)

    def lantern(c):
        c.line([(-34, 4), (-34, 276)], 10, "#6E4026", 3.5, 3)
        c.line([(-58, 6), (-10, 6)], 12, "#6E4026", 3.5)
        c.line([(-46, 272), (40, 272)], 9, "#6E4026", 3.5)
        c.line([(30, 268), (30, 246)], 4, INK, 0)
        c.line([(16, 244), (44, 244)], 9, "#33323F", 3)
        c.oval((30, 212), 28, 32, "#FF8F4A", 4, 6)
        c.oval((32, 212), 12, 25, "#FFD98A", 0)
        c.line([(16, 178), (44, 178)], 8, "#33323F", 3)
        c.line([(30, 174), (30, 156)], 4, PAL["red"], 2)
    prop("lantern", 160, 320, lantern, 4)

    def lamp(c):
        c.line([(0, 4), (0, 290)], 9, "#39435C", 3, 3)
        c.line([(-16, 5), (16, 5)], 12, "#39435C", 3)
        c.line([(0, 290), (34, 304), (52, 290)], 7, "#39435C", 3)
        c.poly([(36, 288), (68, 288), (60, 256), (44, 256)], "#FFE9B0", 3.5, 4)
        c.line([(34, 290), (70, 290)], 8, "#39435C", 3)
    prop("lamp", 176, 320, lamp, 4)

    def tree(leaf, trunk):
        def fn(c):
            c.poly([(-13, 0), (-9, 90), (-30, 140), (0, 116), (28, 146), (10, 90), (16, 0)], trunk, 4, 6)
            for x, y, r in ((-46, 168, 46), (46, 172, 48), (0, 214, 60), (0, 160, 46)):
                c.oval((x, y), r, r * .9, leaf, 4, 10)
            for x, y, r in ((-40, 172, 36), (40, 176, 38), (0, 212, 52)):
                c.oval((x, y), r, r * .86, leaf, 0)
            for x, y in ((-22, 236), (14, 250), (36, 198), (-50, 190)):
                c.oval((x, y), 13, 8, mix(leaf, "#FFFFFF", .25), 0)
        return fn
    prop("tree", 224, 288, tree("#4FA84A", "#7A4E30"), 4)
    prop("tree_blossom", 224, 288, tree("#FF9DB5", "#5E3B3A"), 4)

    def dead(c):
        for pts, w in (([(0, 0), (2, 100), (-4, 190)], 20), ([(2, 100), (46, 160), (54, 214)], 11), ([(0, 130), (-44, 180), (-58, 238)], 10),
                       ([(-2, 180), (20, 236)], 9), ([(46, 160), (84, 176)], 7)):
            c.line(pts, w, "#33242E", 4, 3)
    prop("tree_dead", 224, 272, dead, 10)

    def bush(c):
        for x, y, r in ((-34, 18, 24), (34, 18, 26), (0, 30, 32)):
            c.oval((x, y), r, r * .85, "#5DB954", 3.5, 7)
        c.poly([(-50, 4), (-50, 16), (50, 16), (50, 4)], "#5DB954", 0)
        for x, y in ((-28, 24), (6, 38), (34, 20)):
            c.oval((x, y), 5, 5, PAL["cream"], 2)
    prop("bush", 144, 72, bush, 4)

    def grass(c):
        for x, hgt, l in ((-18, 20, -8), (-8, 30, -2), (2, 24, 4), (12, 32, 7), (20, 18, 10)):
            c.poly([(x - 4, 0), (x + l, hgt), (x + 4, 0)], "#6CC24A", 2.4)
    prop("grass", 72, 48, grass, 3)

    def house(wall, roof):
        def fn(c):
            c.poly([(-92, 0), (-92, 130), (92, 130), (92, 0)], wall, 4, 10)
            c.poly([(-116, 124), (-66, 208), (66, 208), (116, 124)], roof, 4, 8)
            for x in (-54, 54):
                c.poly([(x - 20, 58), (x - 20, 98), (x + 20, 98), (x + 20, 58)], "#FFE08A", 4)
                c.line([(x, 58), (x, 98)], 3, INK, 0)
                c.line([(x - 20, 78), (x + 20, 78)], 3, INK, 0)
            c.poly([(-18, 0), (-18, 60), (18, 60), (18, 0)], "#7A4E30", 4, 4)
            c.oval((10, 30), 3.4, 3.4, PAL["gold"], 0)
        return fn
    prop("house_a", 256, 224, house("#FFE3C2", "#D65A4A"), 4)
    prop("house_b", 256, 224, house("#CFE6EE", "#4F78B8"), 4)

    def pillar(hgt, broken):
        def fn(c):
            top = [(-8, hgt - 18), (8, hgt + 8), (24, hgt - 12)] if broken else [(24, hgt)]
            c.poly([(-26, 14), (-24, hgt)] + top + [(26, 14)], "#8C86B8", 4, 10)
            for x in (-10, 6):
                c.line([(x, 24), (x, hgt - 26)], 3, "#6A649A", 0)
            c.poly([(-36, 0), (-34, 18), (34, 18), (36, 0)], "#7A74A8", 4, 5)
            if not broken:
                c.poly([(-34, hgt), (-38, hgt + 22), (38, hgt + 22), (34, hgt)], "#7A74A8", 4, 5)
        return fn
    prop("pillar", 96, 320, pillar(282, False), 4)
    prop("pillar_broken", 96, 200, pillar(168, True), 4)

    def bench(c):
        for x in (-44, 44):
            c.line([(x, 2), (x, 34)], 8, "#39435C", 3)
        c.line([(-60, 36), (60, 36)], 11, "#A8683C", 3, 3)
        c.line([(-56, 62), (56, 62)], 11, "#A8683C", 3, 3)
    prop("bench", 144, 80, bench, 5)

    def stand(c):
        c.line([(0, 4), (0, 146)], 8, "#6E4026", 3)
        c.line([(-30, 5), (30, 5)], 10, "#6E4026", 3)
        c.line([(-34, 118), (34, 118)], 8, "#6E4026", 3)
        c.line([(-30, 48), (30, 62)], 6, "#6E4026", 3)
    prop("armor_stand", 128, 192, stand, 5)

    # What hangs on it, as separate pieces that fly onto the hero
    prop("piece_chest", 88, 88, lambda c: c.poly([(-30, 32), (-24, -24), (0, -32), (24, -24), (30, 32)], PAL["steel"], 3.5, 7), 44)
    prop("piece_mask", 72, 64, lambda c: cowl(c, 0, -2, 1.15), 32)

    def sheathed(c):
        c.line([(-50, -14), (22, 7)], 8, "#5A5780", 3, 2)
        c.line([(28, 9), (50, 16)], 8, PAL["red"], 3)
        c.line([(27, 2), (23, 15)], 5, PAL["gold"], 2.4)
    prop("piece_katana", 128, 64, sheathed, 32)

    def jacket(c):
        c.poly([(-22, 28), (-40, 4), (-34, -12), (-22, 2), (-20, -30), (20, -30), (22, 2), (34, -12), (40, 4), (22, 28)], "#34406B", 3.5, 6)
        c.poly([(-9, 28), (0, 2), (9, 28)], "#FFFFFF", 2)
        c.poly([(-3, 26), (-4, 8), (0, 1), (4, 8), (3, 26)], PAL["red"], 0)
    prop("piece_jacket", 104, 80, jacket, 40)

    def flower(c):
        for a in range(5):
            q = rot(0, 13, a * 72)
            c.oval(q, 9.5, 9.5, PAL["cream"], 3)
        c.oval((0, 0), 7, 7, PAL["gold"], 2)
    prop("flower", 64, 64, flower, 32)

    def blood(c):
        c.poly([(-118, 4), (-88, 11), (-40, 14), (20, 15), (74, 12), (116, 5), (84, -6), (52, -9), (40, -20), (33, -9), (-8, -9), (-20, -27), (-29, -9), (-70, -7)], "#8E1526", 0, 0, True)
        c.poly([(-86, 6), (-30, 10), (30, 10), (10, 6), (-40, 4)], "#C22A3C", 0, 0, True)
    prop("blood", 256, 64, blood, 32)

    car(False)
    car(True)

    def wheel(c):
        c.oval((0, 0), 42, 42, "#2A2833", 3)
        c.oval((0, 0), 25, 25, PAL["steel"], 3, 4)
        for a in range(5):
            c.line([rot(0, 7, a * 72), rot(0, 19, a * 72)], 6, "#4A4A66", 0)
        c.oval((0, 0), 6, 6, PAL["gold"], 2)
    prop("wheel", 96, 96, wheel, 48)

    def counter(c):
        c.poly([(-390, 0), (-390, 68), (390, 68), (390, 0)], "#5A3424", 4, 8)
        for x in range(-330, 331, 110):
            c.poly([(x - 42, 12), (x - 42, 52), (x + 42, 52), (x + 42, 12)], "#472719", 3)
        c.line([(-400, 74), (400, 74)], 16, "#A8683C", 4, 5)
    prop("bar_counter", 832, 96, counter, 4)

    def bar_lamp(c):
        c.line([(0, 190), (0, 62)], 4, INK, 0)
        c.oval((0, 22), 11, 12, "#FFE9B0", 3)
        c.poly([(-46, 24), (-18, 62), (18, 62), (46, 24)], PAL["red"], 4, 6)
    prop("bar_lamp", 112, 192, bar_lamp)

    def cloud(c):
        for x, y, r in ((-62, 30, 30), (-22, 44, 42), (30, 40, 38), (68, 28, 26)):
            c.oval((x, y), r, r * .8, "#FFFFFF", 0)
        c.poly([(-84, 8), (-84, 30), (86, 30), (86, 8)], "#FFFFFF", 0, 0, True)
    prop("cloud", 224, 96, cloud)

    def sign(c):
        c.line([(0, 2), (0, 60)], 9, "#7A4E30", 3)
        c.poly([(-38, 52), (-38, 92), (30, 92), (50, 72), (30, 52)], "#C98A50", 4, 5)
        c.line([(-22, 72), (20, 72)], 6, INK, 0)
        c.line([(8, 82), (22, 72), (8, 62)], 6, INK, 0)
    prop("sign", 112, 104, sign, 5)

    # soft white shapes, tinted by particles, lights and UI
    n = 128
    soft = Image.new("L", (n, n))
    soft.putdata([int(255 * max(0, 1 - math.hypot(x - 63.5, y - 63.5) / 63.5) ** 1.7) for y in range(n) for x in range(n)])
    im = Image.new("RGBA", (n, n), (255, 255, 255, 0))
    im.putalpha(soft)
    im.save(OUT + "/Props/soft.png")
    im = Image.new("RGBA", (8, 64))
    for y in range(64):
        for x in range(8):
            im.putpixel((x, y), (255, 255, 255, int(255 * y / 64 * max(0, 1 - abs(x - 3.5) / 3))))
    im.save(OUT + "/Props/rain.png")
    Image.new("RGBA", (16, 16), (255, 255, 255, 255)).save(OUT + "/Props/square.png")


def ui():
    os.makedirs(OUT + "/UI", exist_ok=True)

    def rounded(name, size, r, fill, border=0):
        im = Image.new("RGBA", (size * S, size * S), (255, 255, 255, 0))
        d = ImageDraw.Draw(im)
        edge = size * S - 1
        if border:
            d.rounded_rectangle((0, 0, edge, edge), r * S, fill=rgb(PAL["cream"]) + (255,))
        b = border * S
        d.rounded_rectangle((b, b, edge - b, edge - b), (r - border) * S, fill=fill)
        im.resize((size, size), Image.LANCZOS).save(f"{OUT}/UI/{name}.png")
    rounded("panel", 96, 26, rgb(INK) + (225,), 5)
    rounded("pill", 64, 31, (255, 255, 255, 255))
    rounded("button", 96, 26, rgb(PAL["red"]) + (255,), 5)
    rounded("round_button", 160, 79, rgb(INK) + (150,), 6)

    def icon(name, fn):
        c = Canvas(96, 96, None, 48)
        fn(c)
        c.save("UI/" + name)
    icon("icon_left", lambda c: c.poly([(-26, 0), (16, 26), (16, -26)], PAL["cream"], 3))
    icon("icon_right", lambda c: c.poly([(26, 0), (-16, 26), (-16, -26)], PAL["cream"], 3))
    icon("icon_jump", lambda c: c.poly([(0, 30), (28, -2), (11, -2), (11, -28), (-11, -28), (-11, -2), (-28, -2)], PAL["cream"], 3))
    icon("icon_throw", lambda c: shuriken(c, 34))

    def pause(c):
        for x in (-12, 12):
            c.line([(x, 18), (x, -18)], 10, PAL["cream"], 3)
    icon("icon_pause", pause)

    ic = Canvas(256, 256, None, 26, 1.5)
    bg = Image.new("RGBA", ic.img.size, rgb("#F2785C") + (255,))
    ImageDraw.Draw(bg).ellipse((90 * S, 20 * S, 246 * S, 176 * S), fill=rgb(PAL["gold"]) + (255,))
    ic.img = bg
    figure(ic, "ninja", run_pose(1, fast=True, lean=14), "angry", .2)
    ic.save("UI/app_icon")


# ------------------------------------------------------------------ tiles
THEMES = {
    "denial": dict(top="#6CC24A", lip="#4B9A3A", fill="#9A6642", dot="#7F5034"),
    "anger": dict(top="#7A4038", lip="#FF7A2E", fill="#4A2B33", dot="#5E3640"),
    "bargain": dict(top="#A59FD0", lip="#7A74A8", fill="#5E5890", dot="#4D477C"),
    "sadness": dict(top="#5C7596", lip="#44597A", fill="#2E3D58", dot="#25324A"),
    "dojo": dict(top="#C98A50", lip="#8E5730", fill="#6E4026", dot="#5B331D"),
}


def tiles():
    os.makedirs(OUT + "/Tiles", exist_ok=True)
    n = 128
    for name, t in THEMES.items():
        for part in ("top", "top_l", "top_r", "fill", "fill_b", "fill_l", "fill_r", "plat_l", "plat_m", "plat_r"):
            rnd = random.Random(name + part)
            im = Image.new("RGBA", (n * S, n * S), (0, 0, 0, 0))
            d = ImageDraw.Draw(im)

            def box(x0, y0, x1, y1, col, r=0):
                d.rounded_rectangle((x0 * S, y0 * S, x1 * S - 1, y1 * S - 1), r * S, fill=rgb(col) + (255,))

            if part.startswith("plat"):
                x0, x1 = (2 if part == "plat_l" else -40), (126 if part == "plat_r" else 168)
                box(x0, 0, x1, 46, INK, 14)
                box(x0 + 4, 4, x1 - 4, 42, t["lip"], 11)
                box(x0 + 4, 4, x1 - 4, 24, t["top"], 10)
                box(x0 + 12, 8, x1 - 12, 13, mix(t["top"], "#FFFFFF", .35), 2)
                for x in (32, 96):
                    box(x - 2, 28, x + 2, 42, mix(t["lip"], INK, .4))
            else:
                box(0, 0, n, n, t["fill"])
                if name in ("bargain", "sadness", "dojo"):
                    for row in range(4):
                        box(0, row * 32 + 29, n, row * 32 + 32, t["dot"])
                        for x in ((32, 96) if row % 2 else (0, 64)):
                            box(x, row * 32, x + 3, row * 32 + 32, t["dot"])
                else:
                    for _ in range(3 if part == "fill_b" else 5):
                        x, y, r = rnd.randint(20, 106), rnd.randint(62, 112), rnd.randint(5, 10)
                        box(x - r * 1.4, y - r, x + r * 1.4, y + r, t["dot"], r * .9)
                if part.startswith("top"):
                    for col, flat, ytop, ybot in ((t["lip"], 38, 22, 52), (t["top"], 26, 14, 38)):
                        box(0, 0, n, flat, col)
                        for i in range(4):
                            d.ellipse((i * 32 * S, ytop * S, (i * 32 + 32) * S, ybot * S), fill=rgb(col) + (255,))
                    box(0, 0, n, 5, INK)
                    box(0, 5, n, 11, mix(t["top"], "#FFFFFF", .35))
                if part.endswith("_l"):
                    box(0, 0, 5, n, INK)
                if part.endswith("_r"):
                    box(n - 5, 0, n, n, INK)
            im.resize((n, n), Image.BOX).save(f"{OUT}/Tiles/{name}_{part}.png")


# ------------------------------------------------------------------ backgrounds
def backgrounds():
    os.makedirs(OUT + "/Backgrounds", exist_ok=True)
    W, H = 2048, 1024

    def sky(name, stops, *extras):
        im = Image.new("RGB", (1024, 576))
        d = ImageDraw.Draw(im)
        for y in range(576):
            t = y / 575 * (len(stops) - 1)
            i = min(int(t), len(stops) - 2)
            d.line((0, y, 1024, y), fill=rgb(mix(stops[i], stops[i + 1], t - i)))
        im = im.convert("RGBA")
        for e in extras:
            e(im)
        im.convert("RGB").save(f"{OUT}/Backgrounds/{name}_sky.png")

    def disc(x, y, r, col, halo):
        def fn(im):
            m = Image.new("L", im.size, 0)
            ImageDraw.Draw(m).ellipse((x - r * 2.2, y - r * 2.2, x + r * 2.2, y + r * 2.2), fill=halo)
            m = m.filter(ImageFilter.GaussianBlur(r * .6))
            ImageDraw.Draw(m).ellipse((x - r, y - r, x + r, y + r), fill=255)
            lay = Image.new("RGBA", im.size, rgb(col) + (0,))
            lay.putalpha(m.filter(ImageFilter.GaussianBlur(.8)))
            im.alpha_composite(lay)
        return fn

    def stars(im):
        r = random.Random(4)
        d = ImageDraw.Draw(im)
        for _ in range(110):
            x, y, s = r.randint(0, 1023), r.randint(0, 330), r.choice((1, 1, 2))
            d.ellipse((x, y, x + s, y + s), fill=(200, 212, 240, 255))
    sky("dusk", ["#3B3A78", "#C75C86", "#FFB074", "#FFE0A0"], disc(720, 330, 48, "#FFF1C4", 90))
    sky("denial", ["#4DB6E8", "#9ADCF0", "#FDEFC8"], disc(790, 120, 46, "#FFF6C8", 110))
    sky("anger", ["#2A0F1E", "#7A1E28", "#E2502C", "#FFA04A"], disc(700, 350, 62, "#FFD08A", 110))
    sky("bargain", ["#241C48", "#54408A", "#A880B8", "#E8C0C0"], disc(300, 140, 44, "#FFF4E0", 80))
    sky("sadness", ["#0E1428", "#1C2A48", "#34486C"], stars, disc(760, 110, 36, "#DCE8FF", 70))

    def hills(col, seed, base, amp):
        """Periodic, so the layer tiles."""
        def fn(d, r):
            q = random.Random(seed)
            ph = [q.uniform(0, 6.28) for _ in range(3)]
            pts = []
            for x in range(0, W + 8, 8):
                a = x / W * 2 * math.pi
                pts.append((x, base - amp * (math.sin(a * 2 + ph[0]) * .5 + math.sin(a * 5 + ph[1]) * .3 + math.sin(a * 9 + ph[2]) * .12)))
            d.polygon(pts + [(W, H), (0, H)], fill=rgb(col) + (255,))
        return fn

    def city(col, win, hmin, hmax, wmin, wmax, roof="flat", lit=.35):
        def fn(d, r):
            x = 0
            while x < W:
                w = r.randint(wmin, wmax)
                if W - x - w < wmin:
                    w = W - x
                y = H - r.randint(hmin, hmax)
                c = rgb(mix(col, "#000000", r.uniform(0, .10))) + (255,)
                dark = rgb(mix(col, "#000000", .16)) + (255,)
                d.rectangle((x, y, x + w, H), fill=c)
                cx = x + w / 2
                if roof == "gable":
                    d.polygon([(x, y), (cx, y - w * .42), (x + w, y)], fill=c)
                elif roof == "pagoda":
                    d.rectangle((cx - 3, y - 80, cx + 3, y - 30), fill=c)
                    for k in range(3):
                        yy, ww = y + k * 74, w * (.62 + .17 * k)
                        d.polygon([(cx - ww / 2, yy), (cx - ww * .3, yy - 34), (cx + ww * .3, yy - 34), (cx + ww / 2, yy)], fill=dark)
                elif roof == "ruin":
                    d.polygon([(x, y + 2), (x + w * .2, y - r.randint(10, 50)), (x + w * .4, y - 4), (x + w * .65, y - r.randint(10, 60)), (x + w, y + 2)], fill=c)
                for wy in range(y + 34, H - 130, 58):
                    for wx in range(int(x) + 22, int(x + w) - 34, 46):
                        if r.random() < lit:
                            d.rectangle((wx, wy, wx + 17, wy + 25), fill=rgb(win) + (255,))
                x += w
        return fn

    def layer(name, *fns):
        im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        for f in fns:
            f(ImageDraw.Draw(im), random.Random(name))
        im.filter(ImageFilter.GaussianBlur(.8)).save(f"{OUT}/Backgrounds/{name}.png")

    layer("dusk_far", hills("#8C5A8E", 1, 560, 90))
    layer("dusk_near", city("#5E4278", "#FFD98A", 260, 400, 130, 210, "gable", .5), hills("#463463", 2, 850, 46))
    layer("denial_far", hills("#8CCBD8", 3, 520, 110), hills("#74B9B8", 4, 640, 80))
    layer("denial_near", city("#6AA6AE", "#FFF1C0", 230, 360, 130, 210, "gable", .45), hills("#58A06C", 5, 850, 50))
    layer("anger_far", hills("#8E2E30", 6, 480, 150), city("#6E2430", "#FF9A3C", 330, 560, 120, 210, "ruin", .12))
    layer("anger_near", city("#45182A", "#FF7A2E", 240, 420, 130, 230, "ruin", .22), hills("#331222", 7, 890, 40))
    layer("bargain_far", hills("#7A64A4", 8, 500, 130), hills("#6A5596", 9, 640, 90))
    layer("bargain_near", city("#4A3B78", "#FFC88A", 330, 480, 230, 300, "pagoda", .2), hills("#3B2F66", 10, 870, 44))
    layer("sadness_far", city("#22314F", "#6F86B0", 380, 680, 100, 190, "flat", .12))
    layer("sadness_near", city("#172238", "#FFD98A", 260, 470, 130, 230, "flat", .10), hills("#111A2C", 11, 930, 22))

    def dojo(d, r):
        d.rectangle((0, 0, W, H), fill=rgb("#4A2E24") + (255,))
        for x in range(0, W, 256):
            d.rectangle((x + 22, 150, x + 234, 800), fill=rgb("#E8CB98") + (255,))
            for k in (1, 2):
                d.rectangle((x + 22 + k * 70, 150, x + 28 + k * 70, 800), fill=rgb("#8E5730") + (255,))
            for k in (1, 2, 3):
                d.rectangle((x + 22, 150 + k * 162, x + 234, 156 + k * 162), fill=rgb("#8E5730") + (255,))
        d.rectangle((0, 96, W, 134), fill=rgb("#2E1A16") + (255,))
        d.rectangle((0, 800, W, H), fill=rgb("#38211A") + (255,))
    layer("dojo_near", dojo)

    def bar(d, r):
        d.rectangle((0, 0, W, H), fill=rgb("#3A2230") + (255,))
        for x in range(0, W, 64):
            d.rectangle((x, 0, x + 3, H), fill=rgb("#2E1A27") + (255,))
        glass = ("#5DA27A", "#C98A50", "#8FA6C4", "#B5303F", "#E8B04A", "#6A4A9C", "#4F78B8")
        for x0, x1 in ((300, 840), (1208, 1748)):
            d.rectangle((x0 - 16, 330, x1 + 16, 740), fill=rgb("#24141F") + (255,))
            for y in (470, 600, 730):
                x = x0 + 10
                while x < x1 - 40:
                    w, h = r.randint(20, 32), r.randint(56, 92)
                    col = rgb(r.choice(glass)) + (255,)
                    d.rounded_rectangle((x, y - h * .68, x + w, y), 5, fill=col)
                    d.rectangle((x + w * .33, y - h, x + w * .67, y - h * .6), fill=col)
                    d.rectangle((x + 4, y - h * .55, x + 7, y - 8), fill=(255, 255, 255, 255))
                    x += w + r.randint(7, 22)
                d.rectangle((x0 - 16, y, x1 + 16, y + 12), fill=rgb("#8E5730") + (255,))
        d.ellipse((924, 470, 1124, 670), fill=rgb("#8E5730") + (255,))
        d.ellipse((938, 484, 1110, 656), fill=rgb("#1C2A48") + (255,))
        d.ellipse((1010, 510, 1070, 570), fill=rgb("#DCE8FF") + (255,))
        d.rectangle((1020, 484, 1028, 656), fill=rgb("#8E5730") + (255,))
        d.rectangle((0, 770, W, 786), fill=rgb("#8E5730") + (255,))
        d.rectangle((0, 786, W, H), fill=rgb("#2A1620") + (255,))
    layer("bar_near", bar)


def sheet(path):
    """Contact sheet for review."""
    fs = sorted(glob.glob(OUT + "/Characters/*_0.png")) + sorted(glob.glob(OUT + "/Characters/ninja_*.png")) + sorted(glob.glob(OUT + "/Props/*.png"))
    fs = list(dict.fromkeys(fs))
    im = Image.new("RGB", (10 * 180, (len(fs) + 9) // 10 * 180), "#7FA6B8")
    for i, f in enumerate(fs):
        s = Image.open(f).convert("RGBA")
        s.thumbnail((176, 176))
        im.paste(s, (i % 10 * 180, i // 10 * 180), s)
    im.save(path)


if __name__ == "__main__":
    characters()
    props()
    ui()
    tiles()
    backgrounds()
    if len(sys.argv) > 1:
        sheet(sys.argv[1])
