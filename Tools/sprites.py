"""
Gerador da pixel art original do jogo FAÍSCA.
Todos os sprites são desenhados por código (nenhum asset de terceiros).
Saída: PNGs individuais (1 frame por arquivo, 16 px = 1 unidade na Unity).
"""
import os
import random
import sys

from PIL import Image

PAL = {
    ".": None,
    "k": (26, 28, 44),     # contorno
    "d": (51, 60, 87),     # aço escuro
    "m": (86, 108, 134),   # aço médio
    "l": (148, 176, 194),  # aço claro
    "w": (244, 244, 244),  # branco
    "o": (239, 125, 87),   # laranja
    "O": (177, 62, 83),    # vermelho escuro
    "y": (255, 205, 117),  # amarelo
    "Y": (250, 163, 27),   # âmbar
    "c": (115, 239, 247),  # ciano
    "C": (65, 166, 246),   # azul
    "b": (41, 54, 111),    # azul escuro
    "g": (167, 240, 112),  # verde claro
    "G": (56, 183, 100),   # verde
    "n": (37, 113, 121),   # verde-azulado
    "r": (228, 59, 68),    # vermelho
    "p": (93, 39, 93),     # roxo
    "u": (60, 38, 68),     # roxo escuro
    "s": (115, 62, 57),    # ferrugem
    "S": (190, 104, 64),   # ferrugem clara
}


class Canvas:
    def __init__(self, w=16, h=16):
        self.w, self.h = w, h
        self.px = [[None] * w for _ in range(h)]

    def set(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[y][x] = PAL[c] if isinstance(c, str) else c

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, c)

    def box(self, x0, y0, x1, y1, fill, outline="k"):
        self.rect(x0, y0, x1, y1, outline)
        if x1 - x0 >= 2 and y1 - y0 >= 2:
            self.rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, fill)

    def stamp(self, rows, ox=0, oy=0):
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch != ".":
                    self.set(ox + x, oy + y, ch)

    def flip(self):
        c = Canvas(self.w, self.h)
        for y in range(self.h):
            c.px[y] = list(reversed(self.px[y]))
        return c

    def image(self):
        im = Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))
        for y in range(self.h):
            for x in range(self.w):
                if self.px[y][x]:
                    im.putpixel((x, y), self.px[y][x] + (255,))
        return im


# ---------------------------------------------------------------- personagem
def player(bob=0, legs=((5, 0), (9, 0)), arm=0, eye="open", spark=1, back=False, hurt=False,
           arms_up=False):
    c = Canvas()
    o = bob  # deslocamento vertical do tronco (positivo = para baixo)
    body = "r" if hurt else "o"
    shade = "O"
    # pernas
    for lx, lift in legs:
        top = 13 + o
        bot = 15 - lift
        c.rect(lx, top, lx + 1, bot, "d")
        c.rect(lx, bot, lx + 1, bot, "k")
    # antena + faísca
    c.rect(7, 1 + o, 7, 2 + o, "d")
    if spark >= 1:
        c.set(7, 0 + o, "y")
    if spark >= 2:
        c.set(6, 0 + o, "Y")
        c.set(8, 0 + o, "Y")
        c.set(7, -1 + o, "Y")
    # cabeça
    c.box(3, 3 + o, 12, 9 + o, "l")
    c.rect(4, 8 + o, 11, 8 + o, "m")
    c.set(4, 4 + o, "w")
    c.set(5, 4 + o, "w")
    if back:
        c.rect(5, 5 + o, 10, 6 + o, "m")
        c.set(6, 5 + o, "d")
        c.set(9, 5 + o, "d")
    else:
        c.rect(5, 5 + o, 11, 7 + o, "b")
        c.set(12, 6 + o, "k")
        if eye == "open":
            c.rect(9, 5 + o, 10, 6 + o, "c")
            c.set(10, 5 + o, "w")
        elif eye == "blink":
            c.rect(9, 6 + o, 10, 6 + o, "c")
        elif eye == "x":
            c.set(9, 5 + o, "r"); c.set(10, 6 + o, "r")
            c.set(10, 5 + o, "r"); c.set(9, 6 + o, "r")
        elif eye == "down":
            c.rect(9, 6 + o, 10, 7 + o, "c")
            c.set(10, 6 + o, "w")
    # corpo
    c.box(4, 10 + o, 11, 12 + o, body)
    c.rect(5, 12 + o, 10, 12 + o, shade) if True else None
    c.rect(4, 12 + o, 11, 12 + o, "k")
    c.rect(5, 11 + o, 10, 11 + o, body)
    c.set(7, 11 + o, "y")
    c.set(8, 11 + o, "Y")
    # braços
    if arms_up:
        c.rect(2, 7 + o, 2, 10 + o, "m"); c.set(2, 6 + o, "k")
        c.rect(13, 7 + o, 13, 10 + o, "m"); c.set(13, 6 + o, "k")
    else:
        c.rect(12, 10 + o + arm, 12, 11 + o + arm, "m")
        c.set(12, 12 + o + arm, "k")
        c.rect(3, 10 + o - arm, 3, 11 + o - arm, "m")
        c.set(3, 12 + o - arm, "k")
    return c


def player_frames():
    f = {}
    f["Player_idle"] = [
        player(0, spark=1),
        player(0, spark=2),
        player(1, legs=((5, 0), (9, 0)), spark=1),
        player(1, spark=2, eye="blink"),
    ]
    run_legs = [((4, 0), (10, 0)), ((5, 1), (9, 0)), ((7, 2), (7, 0)),
                ((10, 0), (4, 0)), ((9, 0), (5, 1)), ((7, 0), (7, 2))]
    run_bob = [0, -1, -1, 0, -1, -1]
    run_arm = [1, 0, -1, -1, 0, 1]
    f["Player_run"] = [player(run_bob[i] + 1 if run_bob[i] == 0 else 0, run_legs[i], run_arm[i], spark=1 + (i % 2))
                       for i in range(6)]
    f["Player_jump"] = [player(0, ((5, 2), (9, 1)), spark=2, arms_up=True)]
    f["Player_fall"] = [player(0, ((4, 0), (10, 0)), spark=1, eye="down", arms_up=True)]
    f["Player_climb"] = [
        player(0, ((5, 0), (9, 2)), back=True, arms_up=True),
        player(0, ((5, 2), (9, 0)), back=True, arms_up=True),
    ]
    f["Player_hurt"] = [player(0, ((4, 1), (10, 1)), eye="x", spark=0, hurt=True, arms_up=True)]
    return f


# ---------------------------------------------------------------- inimigos
def ferrugem(frame, turbo=False):
    c = Canvas()
    body, light, dark = ("s", "S", "u") if not turbo else ("p", "r", "u")
    bob = 1 if frame % 2 else 0
    # cúpula
    c.box(3, 5 + bob, 12, 11 + bob, body)
    c.rect(4, 6 + bob, 11, 6 + bob, light)
    c.set(4, 7 + bob, light)
    # olho
    c.rect(8, 7 + bob, 10, 9 + bob, "k")
    c.set(9, 8 + bob, "r" if not turbo else "y")
    # parafusos
    c.set(5, 9 + bob, dark)
    # esteiras
    c.box(2, 12, 13, 15, "d")
    for i in range(4):
        x = 3 + ((i * 3 + frame) % 10)
        c.set(x, 13, "l")
        c.set(15 - x, 14, "m")
    if turbo:
        # chama de escape
        fl = [(0, 9), (1, 8), (1, 10)] if frame % 2 == 0 else [(0, 10), (1, 9), (0, 8)]
        for x, y in fl:
            c.set(x, y + bob, "Y")
        c.set(2, 9 + bob, "y")
        # chifres
        c.set(5, 4 + bob, "k"); c.set(10, 4 + bob, "k")
    return c


def drone(frame):
    c = Canvas()
    # hélice
    widths = [7, 4, 1, 4]
    w = widths[frame % 4]
    c.rect(8 - w, 1, 7 + w, 1, "l")
    c.rect(7, 2, 8, 3, "d")
    # corpo
    c.box(3, 4, 12, 11, "C")
    c.rect(4, 5, 11, 5, "c")
    c.rect(4, 10, 11, 10, "b")
    # olho
    c.box(6, 6, 9, 9, "k")
    c.rect(7, 7, 8, 8, "r" if frame % 2 == 0 else "O")
    # garras
    c.set(4, 12, "k"); c.set(4, 13, "m")
    c.set(11, 12, "k"); c.set(11, 13, "m")
    # luz
    c.set(12, 4, "y" if frame < 2 else "Y")
    return c


# ---------------------------------------------------------------- itens
def energy_cell(frame):
    c = Canvas()
    widths = [3, 2, 1, 0, 1, 2]
    w = widths[frame % 6]
    cx = 8
    x0, x1 = cx - 1 - w, cx + w
    if w == 0:
        x0, x1 = cx - 1, cx
    c.rect(x0 + (1 if w >= 2 else 0), 2, x1 - (1 if w >= 2 else 0), 2, "k")  # terminal
    c.box(x0, 3, x1, 13, "c")
    if x1 - x0 >= 3:
        c.rect(x0 + 1, 4, x0 + 1, 12, "w")
        c.rect(x0 + 1, 9, x1 - 1, 12, "C")
        c.rect(x0 + 1, 9, x0 + 1, 12, "c")
        # raio
        mx = (x0 + x1) // 2
        c.set(mx, 5, "y"); c.set(mx, 6, "y"); c.set(mx - 1 if x1 - x0 > 3 else mx, 7, "y")
        c.set(mx + (1 if x1 - x0 > 3 else 0), 7, "Y")
    else:
        c.rect(x0, 3, x1, 13, "k")
        c.rect(x0, 4, x0, 12, "c")
    return c


def heart(frame):
    rows = [
        "..kk...kk.",
        ".krrk.krrk",
        "krwrrkrrrk",
        "krrrrrrrrk",
        "krrrrrrrOk",
        ".krrrrrOk.",
        "..krrrOk..",
        "...krOk...",
        "....kk....",
    ]
    c = Canvas()
    oy = 3 if frame in (0, 3) else 4
    c.stamp(rows, 3, oy)
    if frame == 1:
        c.set(3, 2, "y"); c.set(13, 3, "y")
    if frame == 2:
        c.set(2, 5, "y"); c.set(14, 4, "y")
    # bolt
    c.set(8, oy + 3, "y"); c.set(7, oy + 4, "y"); c.set(8, oy + 4, "y"); c.set(7, oy + 5, "y")
    return c


def checkpoint(on, frame=0):
    c = Canvas(16, 32)
    # base
    c.box(4, 28, 11, 31, "d")
    c.rect(5, 29, 10, 29, "m")
    # poste
    c.rect(7, 10, 8, 27, "m")
    c.rect(7, 10, 7, 27, "l")
    # lâmpada
    lamp = ("G" if frame % 2 else "g") if on else "d"
    c.box(4, 3, 11, 10, lamp)
    c.rect(5, 4, 10, 4, "w" if on else "m")
    if on:
        glow = "g" if frame % 2 == 0 else "G"
        c.set(2, 6, glow); c.set(13, 6, glow); c.set(7, 1, glow); c.set(8, 1, glow)
        if frame % 2 == 0:
            c.set(1, 6, "G"); c.set(14, 6, "G")
    # antena
    c.set(7, 2, "k"); c.set(8, 2, "k")
    return c


def exit_door(frame):
    c = Canvas(32, 32)
    # moldura
    c.box(4, 2, 27, 31, "d")
    c.rect(5, 3, 26, 3, "m")
    c.rect(4, 0, 27, 1, "k")
    c.rect(6, 0, 25, 0, "Y")
    # listras de alerta
    for x in range(4, 28):
        c.set(x, 1, "y" if ((x + frame) // 2) % 2 == 0 else "k")
    # portal
    c.rect(8, 6, 23, 31, "b")
    rnd = random.Random(frame)
    for y in range(6, 32):
        phase = (y + frame * 2) % 8
        col = "C" if phase < 2 else ("c" if phase < 3 else None)
        if col:
            for x in range(8, 24):
                if (x + y + frame) % 3 == 0:
                    c.set(x, y, col)
    for _ in range(6):
        c.set(rnd.randint(9, 22), rnd.randint(7, 30), "w")
    # luzes laterais
    for y in range(8, 30, 4):
        on = ((y // 4) + frame) % 4 == 0
        c.set(5, y, "g" if on else "n")
        c.set(26, y, "g" if on else "n")
    return c


# ---------------------------------------------------------------- tiles
def metal_tile(top, left, right, seed=0):
    c = Canvas()
    c.rect(0, 0, 15, 15, "d")
    rnd = random.Random(seed)
    # painéis
    c.rect(0, 7, 15, 7, "k")
    c.rect(7, 0, 7, 15, "k")
    for (x, y) in ((2, 2), (12, 2), (2, 12), (12, 12)):
        c.set(x, y, "m")
    for _ in range(3):
        c.set(rnd.randint(1, 14), rnd.randint(1, 14), "b")
    if top:
        c.rect(0, 0, 15, 2, "m")
        c.rect(0, 0, 15, 0, "l")
        c.rect(0, 3, 15, 3, "k")
        for x in range(0, 16, 4):
            c.set(x + 1, 1, "w")
    if left:
        c.rect(0, 0, 0, 15, "k")
        c.rect(1, 1 if top else 0, 1, 15, "m")
    if right:
        c.rect(15, 0, 15, 15, "k")
    if top and left:
        c.set(0, 0, None)
    if top and right:
        c.set(15, 0, None)
    return c


def crate():
    c = Canvas()
    c.box(0, 0, 15, 15, "S")
    c.rect(1, 1, 14, 1, "y")
    c.rect(2, 2, 13, 13, "s")
    for i in range(12):
        c.set(2 + i, 2 + i, "S")
        c.set(13 - i, 2 + i, "S")
    c.box(0, 0, 15, 15, None) if False else None
    c.rect(0, 0, 15, 0, "k"); c.rect(0, 15, 15, 15, "k")
    c.rect(0, 0, 0, 15, "k"); c.rect(15, 0, 15, 15, "k")
    return c


def girder(kind):
    c = Canvas()
    c.rect(0, 0, 15, 4, "Y")
    c.rect(0, 0, 15, 0, "y")
    c.rect(0, 5, 15, 5, "k")
    for x in range(0, 16):
        if (x // 2) % 2 == 0:
            c.set(x, 2, "k")
            c.set(x, 3, "k")
    # treliça
    for i in range(6):
        c.set(i * 2 + 2, 6 + (i % 3), "s")
    if kind == "left":
        c.rect(0, 0, 0, 5, "k")
    if kind == "right":
        c.rect(15, 0, 15, 5, "k")
    return c


def ladder():
    c = Canvas()
    c.rect(2, 0, 3, 15, "Y")
    c.rect(12, 0, 13, 15, "Y")
    c.rect(2, 0, 2, 15, "y")
    c.rect(12, 0, 12, 15, "y")
    for y in (3, 11):
        c.rect(4, y, 11, y, "m")
        c.rect(4, y + 1, 11, y + 1, "k")
    return c


def ladder_top():
    c = ladder()
    c.rect(0, 0, 15, 2, "Y")
    c.rect(0, 0, 15, 0, "y")
    c.rect(0, 3, 15, 3, "k")
    c.set(0, 1, "k"); c.set(15, 1, "k")
    return c


def logo(font_path):
    """Logo 'FAÍSCA' em pixel art, desenhado com os glifos da fonte própria."""
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import pixelfont as pf
    text = "FAISCA"
    scale = 3
    glyph_w = sum(pf.width(ch) + 1 for ch in text)
    W = glyph_w * scale + 16
    H = 9 * scale + 14
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ox, oy = 8, 2 * scale + 4
    layers = [((26, 28, 44), 2, 2), ((177, 62, 83), 1, 1), (None, 0, 0)]
    for color, dx, dy in layers:
        x = ox
        for ch in text:
            for gx, gy in pf.bitmap(ch):
                for sx in range(scale):
                    for sy in range(scale):
                        px, py = x + gx * scale + sx + dx, oy + gy * scale + sy + dy
                        if 0 <= px < W and 0 <= py < H:
                            if color is None:
                                t = (gy * scale + sy + 2 * scale) / (9 * scale)
                                col = (255, int(236 - 90 * t), int(150 - 120 * t))
                            else:
                                col = color
                            im.putpixel((px, py), col + (255,))
            x += (pf.width(ch) + 1) * scale
    # faísca sobre o I
    sx = ox + (pf.width("F") + 1 + pf.width("A") + 1) * scale + 1 * scale
    for px, py, col in [(0, -1, (255, 255, 255)), (-1, 0, (255, 205, 117)), (1, 0, (255, 205, 117)), (0, -2, (250, 163, 27)),
                        (-2, 0, (250, 163, 27)), (2, 0, (250, 163, 27)), (0, 1, (255, 205, 117))]:
        x0, y0 = sx + px * 2 + 2, 1 + (px * 0) + (py + 2) * 2
        for a in range(2):
            for b in range(2):
                if 0 <= x0 + a < W and 0 <= y0 + b < H:
                    im.putpixel((x0 + a, y0 + b), col + (255,))
    return im


def spikes(up=True):
    c = Canvas()
    shape = ["..k.", ".kwk", ".klk", "kllk", "klmk", "kmmk", "kmdk", "kddk"]
    for i in range(4):
        c.stamp(shape, i * 4, 8)
    c.rect(0, 15, 15, 15, "k")
    return c if up else Canvas_flip_v(c)


def Canvas_flip_v(c):
    n = Canvas(c.w, c.h)
    n.px = list(reversed(c.px))
    return n


def sludge(top, frame=0):
    c = Canvas()
    c.rect(0, 0, 15, 15, "G")
    rnd = random.Random(7)
    for _ in range(10):
        c.set(rnd.randint(0, 15), rnd.randint(3 if top else 0, 15), "n")
    if top:
        c.rect(0, 0, 15, 15, "G")
        for x in range(16):
            y = 2 + (1 if (x + frame) % 6 < 3 else 0)
            c.rect(x, 0, x, y - 1, None)
            c.set(x, y, "g")
        for _ in range(8):
            c.set(rnd.randint(0, 15), rnd.randint(5, 15), "n")
        c.set(4, 6, "g"); c.set(11, 9, "g")
    return c


def moving_platform():
    c = Canvas(48, 16)
    c.box(0, 0, 47, 7, "m")
    c.rect(1, 1, 46, 1, "l")
    for x in range(1, 47):
        if ((x // 3) % 2) == 0:
            c.rect(x, 4, x, 6, "y")
        else:
            c.rect(x, 4, x, 6, "k")
    # propulsores
    for x0 in (6, 38):
        c.box(x0, 8, x0 + 3, 10, "d")
        c.set(x0 + 1, 11, "c"); c.set(x0 + 2, 11, "c"); c.set(x0 + 1, 12, "C")
    return c


def pixel():
    c = Canvas(2, 2)
    c.rect(0, 0, 1, 1, "w")
    return c


def dust():
    c = Canvas(4, 4)
    c.rect(1, 0, 2, 3, "w"); c.rect(0, 1, 3, 2, "w")
    return c


# ---------------------------------------------------------------- fundos
def background_layers():
    W, H = 480, 216
    sky = Image.new("RGBA", (8, H))
    top, bot = (20, 18, 40), (93, 39, 93)
    for y in range(H):
        t = y / (H - 1)
        col = tuple(int(top[i] + (bot[i] - top[i]) * t ** 1.4) for i in range(3))
        for x in range(8):
            sky.putpixel((x, y), col + (255,))
    # estrelas numa camada própria
    stars = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rnd = random.Random(3)
    for _ in range(90):
        x, y = rnd.randrange(W), rnd.randrange(int(H * 0.6))
        b = rnd.choice([(244, 244, 244), (148, 176, 194), (255, 205, 117)])
        stars.putpixel((x, y), b + (255,))
    # lua
    for y in range(-10, 11):
        for x in range(-10, 11):
            if x * x + y * y <= 100:
                stars.putpixel((380 + x, 40 + y), (255, 236, 200, 255) if (x + 3) ** 2 + (y - 2) ** 2 > 30 else (240, 214, 170, 255))
    # cidade distante
    far = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rnd = random.Random(11)
    x = 0
    while x < W:
        bw = rnd.randint(14, 34)
        bh = rnd.randint(50, 130)
        col = (45, 30, 70, 255)
        for xx in range(x, min(W, x + bw)):
            for yy in range(H - bh, H):
                far.putpixel((xx, yy), col)
        # janelas apagadas/acesas
        for wy in range(H - bh + 5, H - 4, 6):
            for wx in range(x + 3, x + bw - 3, 5):
                if rnd.random() < 0.18 and wx + 1 < W:
                    for dx in range(2):
                        for dy in range(2):
                            far.putpixel((wx + dx, wy + dy), (255, 205, 117, 255) if rnd.random() < 0.5 else (115, 62, 90, 255))
        x += bw + rnd.randint(0, 6)
    # fábrica (camada próxima)
    near = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rnd = random.Random(23)
    base = (24, 22, 42, 255)
    for xx in range(W):
        for yy in range(H - 40, H):
            near.putpixel((xx, yy), base)
    x = 10
    while x < W - 20:
        kind = rnd.choice(["chimney", "tank", "hall", "hall"])
        if kind == "chimney":
            cw, chh = rnd.randint(8, 12), rnd.randint(90, 140)
            for xx in range(x, x + cw):
                for yy in range(H - chh, H):
                    near.putpixel((xx, yy), base)
            for xx in range(x, x + cw):
                near.putpixel((xx, H - chh + 6), (228, 59, 68, 255))
            x += cw + rnd.randint(8, 20)
        elif kind == "tank":
            r = rnd.randint(14, 22)
            cy = H - 40
            for yy in range(-r, r):
                for xx in range(-r, r):
                    if xx * xx + yy * yy <= r * r and 0 <= x + r + xx < W:
                        near.putpixel((x + r + xx, cy + yy), base)
            x += 2 * r + rnd.randint(6, 14)
        else:
            hw, hh = rnd.randint(40, 70), rnd.randint(55, 80)
            for xx in range(x, min(W, x + hw)):
                roof = H - hh - (abs((xx - x) % 20 - 10) if rnd.random() < 2 else 0)
                for yy in range(roof, H):
                    near.putpixel((xx, yy), base)
            for wx in range(x + 4, min(W - 3, x + hw - 4), 7):
                if rnd.random() < 0.5:
                    for dy in range(4):
                        near.putpixel((wx, H - hh + 15 + dy), (65, 166, 246, 255))
                        near.putpixel((wx + 1, H - hh + 15 + dy), (65, 166, 246, 255))
            x += hw + rnd.randint(4, 12)
    return {"BG_sky": sky, "BG_stars": stars, "BG_city": far, "BG_factory": near}


# ---------------------------------------------------------------- saída
def save(c, path, scale=1):
    im = c.image() if isinstance(c, Canvas) else c
    if scale != 1:
        im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
    im.save(path)


def generate(root):
    spr = os.path.join(root, "Sprites")
    dirs = {k: os.path.join(spr, k) for k in ["Player", "Enemies", "Items", "Tiles", "Background", "FX"]}
    for d in dirs.values():
        os.makedirs(d, exist_ok=True)
    out = []

    def put(folder, name, canvas):
        p = os.path.join(dirs[folder], name + ".png")
        save(canvas, p)
        out.append(p)

    for name, frames in player_frames().items():
        for i, fr in enumerate(frames):
            put("Player", f"{name}_{i}", fr)
    for i in range(4):
        put("Enemies", f"Ferrugem_walk_{i}", ferrugem(i))
        put("Enemies", f"Turbo_walk_{i}", ferrugem(i, turbo=True))
        put("Enemies", f"Drone_fly_{i}", drone(i))
    for i in range(6):
        put("Items", f"Cell_spin_{i}", energy_cell(i))
    for i in range(4):
        put("Items", f"Life_pulse_{i}", heart(i))
        put("Items", f"Door_idle_{i}", exit_door(i))
    put("Items", "Checkpoint_off_0", checkpoint(False))
    for i in range(2):
        put("Items", f"Checkpoint_on_{i}", checkpoint(True, i))
    n = 0
    for t in (0, 1):
        for l in (0, 1):
            for r in (0, 1):
                put("Tiles", f"Tile_metal_{t}{l}{r}", metal_tile(t, l, r, seed=n))
                n += 1
    put("Tiles", "Tile_crate", crate())
    for k in ("left", "mid", "right"):
        put("Tiles", f"Tile_girder_{k}", girder(k))
    put("Tiles", "Tile_ladder", ladder())
    put("Tiles", "Tile_ladder_top", ladder_top())
    put("Tiles", "Tile_spikes_up", spikes(True))
    put("Tiles", "Tile_spikes_down", spikes(False))
    put("Tiles", "Tile_sludge_top", sludge(True))
    put("Tiles", "Tile_sludge_fill", sludge(False))
    put("Tiles", "MovingPlatform", moving_platform())
    put("FX", "FX_pixel", pixel())
    put("FX", "FX_dust", dust())
    for name, im in background_layers().items():
        p = os.path.join(dirs["Background"], name + ".png")
        im.save(p)
        out.append(p)
    # cópias para a interface (carregadas via Resources)
    ui = os.path.join(root, "..", "Resources", "UI")
    os.makedirs(ui, exist_ok=True)
    import shutil
    for folder, names in [("Items", ["Life_pulse_0", "Life_pulse_1"] + [f"Cell_spin_{i}" for i in range(6)]),
                          ("Player", [f"Player_idle_{i}" for i in range(4)]), ("FX", ["FX_pixel"])]:
        for n in names:
            shutil.copy(os.path.join(dirs[folder], n + ".png"), os.path.join(ui, n + ".png"))
    lg = logo(None)
    lg.resize((lg.width * 4, lg.height * 4), Image.NEAREST).save(os.path.join(ui, "Logo.png"))
    return out


if __name__ == "__main__":
    root = sys.argv[1]
    files = generate(root)
    print(len(files), "sprites gerados")
