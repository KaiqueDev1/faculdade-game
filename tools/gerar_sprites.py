"""
Gera toda a arte pixel art do jogo Faísca: A Última Brasa (personagem, inimigos,
itens, cenário dos 4 biomas e fundos). Arte original, criada por código para este
projeto, liberada como CC0.

Uso:  python3 tools/gerar_sprites.py   (salva em Assets/Art/)
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Art")
OUT = os.path.dirname(os.path.abspath(__file__))

OUTLINE = (40, 16, 12, 255)


def save(img, *path):
    p = os.path.join(ROOT, *path)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    img.save(p)
    return p


def outline(img, color=OUTLINE):
    """Contorno de 1 pixel em volta de tudo que não é transparente."""
    w, h = img.size
    src = img.load()
    out = img.copy()
    o = out.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] > 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] > 0 and src[nx, ny][:3] != color[:3]:
                    o[x, y] = color
                    break
    return out


def ell(d, box, **kw):
    x0, y0, x1, y1 = box
    if x1 >= x0 and y1 >= y0:
        d.ellipse([x0, y0, x1, y1], **kw)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


# ---------------------------------------------------------------- Faísca (jogador)

BODY = (255, 128, 24, 255)
BODY_LIGHT = (255, 196, 64, 255)
CORE = (255, 240, 170, 255)
LEG = (120, 44, 20, 255)


def draw_faisca(sway=0, bob=0, legs=((12, 0), (18, 0)), tip=9, squash=0, arms=None,
                eyes=True, palette=None, scale=1.0, lean=0):
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    body, light, core = palette or (BODY, BODY_LIGHT, CORE)

    cx = 16 + lean
    by = 21 + bob  # centro do corpo
    rx = int(round((7 + squash) * scale))
    ry = int(round((7 - squash) * scale))

    # pernas
    for lx, ly in legs:
        d.rectangle([lx + lean, 27 + ly, lx + 1 + lean, 30], fill=LEG)
        d.rectangle([lx - 1 + lean, 30, lx + 2 + lean, 30], fill=LEG)

    # chama (ponta) — polígono que balança
    th = int(tip * scale)
    top = (cx + sway, by - ry - th)
    d.polygon([(cx - rx + 1, by - 2), top, (cx + rx - 1, by - 2)], fill=body)
    d.polygon([(cx - rx + 4, by - 1), (cx + sway // 2, by - ry - th // 2), (cx + rx - 4, by - 1)], fill=light)

    # corpo
    ell(d, [cx - rx, by - ry, cx + rx, by + ry], fill=body)
    ell(d, [cx - rx + 2, by - ry + 3, cx + rx - 2, by + ry - 1], fill=light)
    ell(d, [cx - 2, by + 1, cx + 3, by + ry - 2], fill=core)

    # braços
    if arms:
        for ax, ay in arms:
            d.rectangle([ax + lean, ay, ax + 1 + lean, ay + 2], fill=body)

    # olhos (virado para a direita)
    if eyes:
        for ex in (cx + 1, cx + 5):
            d.rectangle([ex, by - 3, ex + 1, by - 1], fill=(255, 255, 255, 255))
            d.point((ex + 1, by - 2), fill=(30, 10, 5, 255))
            d.point((ex + 1, by - 1), fill=(30, 10, 5, 255))
    return outline(img)


def player_frames():
    anims = {}
    anims["idle"] = [draw_faisca(sway=s, bob=b, tip=t) for s, b, t in
                     [(-1, 0, 9), (0, 0, 10), (1, 1, 9), (0, 1, 8)]]
    walk = []
    for i in range(6):
        ph = i / 6 * 2 * math.pi
        l1 = int(round(math.sin(ph) * 2))
        l2 = -l1
        walk.append(draw_faisca(sway=-1 + (i % 2), bob=(1 if i % 3 == 0 else 0),
                                legs=((12 + l1, -abs(l1) // 2), (18 + l2, -abs(l2) // 2)), tip=9))
    anims["walk"] = walk
    run = []
    for i in range(6):
        ph = i / 6 * 2 * math.pi
        l1 = int(round(math.sin(ph) * 3))
        run.append(draw_faisca(sway=-3, bob=(1 if i % 3 == 0 else 0), lean=1,
                               legs=((12 + l1, -abs(l1) // 2), (18 - l1, -abs(l1) // 2)), tip=10 + (i % 2)))
    anims["run"] = run
    anims["jump"] = [draw_faisca(sway=0, bob=-1, squash=-1, legs=((13, -2), (17, -2)), tip=6, arms=[(8, 16), (23, 16)]),
                     draw_faisca(sway=0, bob=-1, squash=-1, legs=((13, -2), (17, -2)), tip=7, arms=[(8, 15), (23, 15)])]
    anims["fall"] = [draw_faisca(sway=1, bob=0, squash=0, legs=((12, 0), (19, 0)), tip=12, arms=[(7, 13), (24, 13)]),
                     draw_faisca(sway=-1, bob=0, squash=0, legs=((12, 0), (19, 0)), tip=13, arms=[(7, 12), (24, 12)])]
    climb = []
    for i in range(4):
        up = i % 2 == 0
        climb.append(draw_faisca(sway=0, bob=0, eyes=False, tip=8,
                                 legs=((12, -2 if up else 0), (18, 0 if up else -2)),
                                 arms=[(8, 11 if up else 14), (23, 14 if up else 11)]))
    anims["climb"] = climb
    white = ((255, 255, 255, 255), (255, 220, 220, 255), (255, 255, 255, 255))
    anims["hurt"] = [draw_faisca(palette=white, squash=2, tip=5), draw_faisca(squash=1, tip=7)]
    grey = ((120, 110, 105, 255), (160, 150, 140, 255), (200, 120, 80, 255))
    anims["death"] = [draw_faisca(squash=1, tip=6),
                      draw_faisca(palette=grey, squash=2, tip=4, scale=0.85),
                      draw_faisca(palette=grey, squash=3, tip=2, scale=0.65, eyes=False),
                      draw_faisca(palette=grey, squash=3, tip=0, scale=0.4, eyes=False)]
    return anims


# ---------------------------------------------------------------- inimigos

def draw_cinzento(step=0, squash=0, dead=0):
    """Cinzento: um monte de cinza com olhos de brasa (patrulheiro)."""
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    base = (110, 108, 115, 255)
    light = (150, 148, 156, 255)
    dark = (70, 68, 76, 255)
    h = 13 - squash - dead * 3
    w = 12 + squash + dead * 2
    top = 31 - h * 2 + 6
    if h > 1:
        ell(d, [16 - w, top, 16 + w, 31 + h // 2], fill=base)
        d.rectangle([16 - w, 28, 16 + w, 31], fill=base)
        ell(d, [16 - w + 3, top + 3, 16 + w - 6, top + 10], fill=light)
        # pedrinhas
        for px, py in ((8, 26), (22, 24), (14, 29)):
            d.point((px, py), fill=dark)
        # pés
        d.rectangle([9 + step, 30, 12 + step, 31], fill=dark)
        d.rectangle([20 - step, 30, 23 - step, 31], fill=dark)
        if dead < 2:
            ey = top + 9 + squash
            for ex in (19, 24):
                d.rectangle([ex, ey, ex + 2, ey + 1], fill=(255, 80, 30, 255))
                d.point((ex + 1, ey), fill=(255, 220, 120, 255))
            d.line([(18, ey - 2), (22, ey - 1)], fill=dark)
    img = outline(img, (30, 28, 34, 255))
    if dead:
        rnd = random.Random(dead)
        dd = ImageDraw.Draw(img)
        for _ in range(dead * 5):
            x, y = rnd.randint(2, 29), rnd.randint(8, 30)
            dd.point((x, y), fill=(150, 148, 156, 200))
    return img


def draw_fumacento(wing=0, dead=0):
    """Fumacento: morcego de fumaça (voador)."""
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    body = (88, 60, 120, 255)
    light = (130, 96, 170, 255)
    wingc = (60, 40, 90, 255)
    cy = 16 + dead * 2
    s = 1 - dead * 0.22
    wy = [-8, -3, 3, -3][wing % 4]
    if s > 0.2:
        # asas
        d.polygon([(14, cy - 1), (3, cy + wy), (6, cy + wy + 4), (10, cy + 3)], fill=wingc)
        d.polygon([(18, cy - 1), (29, cy + wy), (26, cy + wy + 4), (22, cy + 3)], fill=wingc)
        r = int(7 * s)
        ell(d, [16 - r, cy - r, 16 + r, cy + r], fill=body)
        ell(d, [16 - r + 2, cy - r + 1, 16 + r - 3, cy], fill=light)
        # orelhas
        d.polygon([(12, cy - r + 1), (12, cy - r - 3), (15, cy - r + 1)], fill=body)
        d.polygon([(17, cy - r + 1), (20, cy - r - 3), (20, cy - r + 1)], fill=body)
        if dead < 2:
            for ex in (17, 20):
                d.rectangle([ex, cy - 2, ex + 1, cy - 1], fill=(255, 230, 90, 255))
    img = outline(img, (25, 15, 35, 255))
    if dead:
        rnd = random.Random(10 + dead)
        dd = ImageDraw.Draw(img)
        for _ in range(dead * 6):
            x, y = rnd.randint(3, 28), rnd.randint(4, 28)
            dd.point((x, y), fill=(130, 96, 170, 180))
    return img


# ---------------------------------------------------------------- itens

def draw_brasa(f):
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    glow = [0, 1, 2, 1][f]
    d.polygon([(8, 1 - glow // 2), (13, 8), (8, 15), (3, 8)], fill=(255, 110, 20, 255))
    d.polygon([(8, 4), (11, 8), (8, 12), (5, 8)], fill=(255, 190, 60, 255))
    d.rectangle([7, 7, 8, 9], fill=(255, 250, 200, 255))
    if glow == 2:
        d.point((12, 3), fill=(255, 230, 120, 255))
    return outline(img, (90, 30, 10, 255))


def draw_fragmento(f):
    img = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    sw = [-1, 0, 1, 0][f]
    d.polygon([(12 + sw, 1), (18, 10), (16, 20), (8, 20), (6, 10)], fill=(40, 190, 230, 255))
    d.polygon([(12 + sw, 5), (15, 11), (14, 18), (10, 18), (9, 11)], fill=(140, 240, 255, 255))
    d.rectangle([11, 12, 12, 15], fill=(255, 255, 255, 255))
    if f == 1:
        d.point((19, 4), fill=(220, 255, 255, 255))
        d.point((4, 15), fill=(220, 255, 255, 255))
    return outline(img, (10, 50, 80, 255))


def draw_coracao(f):
    img = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    o = 0 if f == 0 else 1
    ell(d, [2 - o, 3 - o, 8, 9], fill=(235, 40, 70, 255))
    ell(d, [8, 3 - o, 14 + o, 9], fill=(235, 40, 70, 255))
    d.polygon([(2 - o, 7), (8, 14 + o), (14 + o, 7)], fill=(235, 40, 70, 255))
    d.rectangle([4, 4, 5, 5], fill=(255, 180, 190, 255))
    return outline(img, (80, 10, 25, 255))


# ---------------------------------------------------------------- cenário

BIOMES = {
    # topo, topo claro, terra, terra escura, pedrinha
    "floresta": ((96, 140, 70), (140, 180, 90), (110, 82, 60), (84, 60, 44), (140, 110, 80)),
    "gelo": ((210, 235, 250), (255, 255, 255), (90, 120, 160), (64, 90, 130), (150, 190, 220)),
    "ruinas": ((150, 140, 120), (190, 180, 155), (120, 105, 95), (90, 78, 72), (160, 145, 120)),
    "fornalha": ((70, 50, 50), (110, 70, 60), (60, 36, 36), (40, 24, 26), (255, 110, 30)),
}


def tile_fill(b, seed):
    top, topl, dirt, dirtd, peb = BIOMES[b]
    rnd = random.Random(seed)
    img = Image.new("RGBA", (32, 32), dirt + (255,))
    d = ImageDraw.Draw(img)
    for _ in range(22):
        x, y = rnd.randint(0, 31), rnd.randint(0, 31)
        d.point((x, y), fill=dirtd + (255,))
    for _ in range(4):
        x, y = rnd.randint(1, 29), rnd.randint(1, 29)
        d.rectangle([x, y, x + 1, y + 1], fill=peb + (255,))
        d.point((x, y + 2), fill=dirtd + (255,))
    if b == "ruinas":  # tijolos
        for y in (0, 10, 21):
            d.line([(0, y), (31, y)], fill=dirtd + (255,))
        for y, off in ((0, 0), (10, 8), (21, 0)):
            for x in range(off, 32, 16):
                d.line([(x, y), (x, y + 10)], fill=dirtd + (255,))
    if b == "fornalha":  # veios de lava
        d.line([(3, 20), (10, 24), (16, 22), (25, 28)], fill=(220, 80, 20, 255))
        d.point((10, 24), fill=(255, 200, 80, 255))
    return img


def tile_top(b, seed):
    top, topl, dirt, dirtd, peb = BIOMES[b]
    rnd = random.Random(seed)
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # metade de baixo é terra, em cima a "grama"
    d.rectangle([0, 10, 31, 31], fill=dirt + (255,))
    for _ in range(12):
        x, y = rnd.randint(0, 31), rnd.randint(14, 31)
        d.point((x, y), fill=dirtd + (255,))
    d.rectangle([0, 4, 31, 11], fill=top + (255,))
    d.line([(0, 4), (31, 4)], fill=topl + (255,))
    # bordinha irregular
    for x in range(32):
        h = rnd.choice([0, 0, 1, 2])
        d.line([(x, 11), (x, 11 + h)], fill=top + (255,))
    if b == "floresta":
        for x in range(1, 32, 5):
            d.line([(x, 4), (x, 1 + rnd.randint(0, 2))], fill=topl + (255,))
    if b == "gelo":
        for x in range(2, 32, 7):
            d.line([(x, 12), (x, 15 + rnd.randint(0, 3))], fill=(230, 245, 255, 255))
    if b == "fornalha":
        for x in range(0, 32, 6):
            d.point((x + 2, 8), fill=(255, 120, 40, 255))
    d.line([(0, 3), (31, 3)], fill=tuple(int(c * 0.5) for c in top) + (255,))
    return img


def tile_platform(b):
    top, topl, dirt, dirtd, peb = BIOMES[b]
    img = Image.new("RGBA", (32, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 31, 15], fill=dirt + (255,))
    d.rectangle([0, 0, 31, 4], fill=top + (255,))
    d.line([(0, 0), (31, 0)], fill=topl + (255,))
    d.line([(0, 15), (31, 15)], fill=dirtd + (255,))
    d.line([(15, 5), (15, 15)], fill=dirtd + (255,))
    d.line([(31, 5), (31, 15)], fill=dirtd + (255,))
    return img


def tile_moving():
    img = Image.new("RGBA", (32, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 31, 15], fill=(150, 110, 60, 255))
    d.rectangle([0, 0, 31, 3], fill=(230, 180, 70, 255))
    for x in (4, 27):
        d.rectangle([x, 6, x + 1, 7], fill=(80, 50, 30, 255))
    d.line([(0, 15), (31, 15)], fill=(80, 50, 30, 255))
    return img


def tile_falling():
    img = Image.new("RGBA", (32, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, 31, 15], fill=(140, 100, 70, 255))
    d.rectangle([0, 0, 31, 3], fill=(180, 140, 100, 255))
    d.line([(6, 4), (10, 9), (8, 15)], fill=(70, 45, 30, 255))
    d.line([(22, 4), (19, 10), (24, 15)], fill=(70, 45, 30, 255))
    d.line([(0, 15), (31, 15)], fill=(70, 45, 30, 255))
    return img


def tile_spikes():
    img = Image.new("RGBA", (32, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for i in range(4):
        x = i * 8
        d.polygon([(x, 15), (x + 4, 1), (x + 7, 15)], fill=(190, 195, 210, 255))
        d.line([(x + 4, 2), (x + 4, 14)], fill=(240, 240, 250, 255))
    d.rectangle([0, 14, 31, 15], fill=(90, 90, 100, 255))
    return outline(img, (40, 40, 50, 255))


def tile_vine():
    img = Image.new("RGBA", (16, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for y in range(32):
        x = 7 + int(round(math.sin(y / 32 * 2 * math.pi) * 2))
        d.rectangle([x, y, x + 2, y], fill=(70, 120, 40, 255))
    for y in (4, 14, 24):
        x = 7 + int(round(math.sin(y / 32 * 2 * math.pi) * 2))
        side = 1 if y != 14 else -1
        ell(d, [x + side * 3 - 2, y - 2, x + side * 3 + 3, y + 2], fill=(110, 170, 60, 255))
    return img


def draw_fogueira(f, lit):
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # lenha
    d.polygon([(5, 30), (8, 26), (27, 29), (25, 31)], fill=(110, 70, 40, 255))
    d.polygon([(27, 30), (23, 26), (5, 29), (7, 31)], fill=(130, 85, 50, 255))
    # pedras
    for x in (3, 10, 17, 24):
        ell(d, [x, 28, x + 5, 31], fill=(110, 105, 110, 255))
    if lit:
        sw = [-1, 1, 0, 2][f]
        h = [14, 17, 15, 16][f]
        d.polygon([(9, 28), (16 + sw, 28 - h), (23, 28)], fill=(255, 110, 20, 255))
        d.polygon([(12, 28), (16 - sw, 28 - h + 5), (20, 28)], fill=(255, 190, 60, 255))
        d.polygon([(14, 28), (16, 28 - h + 9), (18, 28)], fill=(255, 245, 190, 255))
    else:
        d.point((16, 25), fill=(90, 90, 90, 255))
        d.point((15, 22), fill=(110, 110, 110, 180))
    return outline(img, (40, 20, 12, 255))


def draw_saida(f, locked=False):
    img = Image.new("RGBA", (48, 80), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    stone = (120, 115, 125, 255)
    dark = (80, 76, 86, 255)
    d.rectangle([2, 16, 45, 79], fill=stone)
    ell(d, [2, 2, 45, 40], fill=stone)
    for y in range(20, 80, 10):
        d.line([(2, y), (8, y)], fill=dark)
        d.line([(39, y), (45, y)], fill=dark)
    # portal
    col = [(255, 140, 30), (255, 170, 50), (255, 200, 80), (255, 170, 50)][f]
    if locked:
        col = (70, 60, 80)
    ell(d, [9, 9, 38, 38], fill=col + (255,))
    d.rectangle([9, 24, 38, 79], fill=col + (255,))
    inner = lerp(col, (255, 250, 220), 0.5)
    ell(d, [15, 16 + f, 32, 34], fill=inner + (255,))
    d.rectangle([15, 26, 32, 79], fill=inner + (255,))
    return outline(img, (30, 26, 34, 255))


# ---------------------------------------------------------------- fundos

BG = {
    "floresta": ((150, 160, 165), (90, 100, 105), (60, 75, 65), "arvores"),
    "gelo": ((40, 60, 100), (20, 30, 60), (70, 100, 140), "picos"),
    "ruinas": ((190, 150, 150), (110, 90, 120), (90, 80, 100), "colunas"),
    "fornalha": ((120, 30, 20), (40, 10, 10), (70, 25, 20), "vulcao"),
    "menu": ((50, 25, 30), (15, 8, 12), (40, 20, 25), "arvores"),
}


def background(name):
    sky_top, sky_bot, sil, kind = BG[name]
    w, h = 384, 216
    img = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(img)
    for y in range(h):
        d.line([(0, y), (w, y)], fill=lerp(sky_bot, sky_top, 1 - y / h) + (255,))
    rnd = random.Random(name)
    far = lerp(sil, sky_top, 0.45)
    if kind == "arvores":
        for layer, color, base in ((0, far, 150), (1, sil, 175)):
            for x in range(-10, w + 10, rnd.randint(14, 22) if layer else 12):
                th = rnd.randint(40, 90) - layer * 10
                tw = rnd.randint(10, 18)
                d.polygon([(x - tw, base), (x, base - th), (x + tw, base)], fill=color + (255,))
                d.rectangle([x - 1, base, x + 1, base + 6], fill=color + (255,))
            d.rectangle([0, base, w, h], fill=color + (255,))
    elif kind == "picos":
        for layer, color, base in ((0, far, 140), (1, sil, 175)):
            pts = [(0, h)]
            x = 0
            while x < w + 40:
                pts.append((x, base - rnd.randint(30, 90 - layer * 20)))
                x += rnd.randint(25, 45)
                pts.append((x, base - rnd.randint(0, 15)))
                x += rnd.randint(10, 25)
            pts.append((w, h))
            d.polygon(pts, fill=color + (255,))
        for _ in range(60):
            d.point((rnd.randint(0, w), rnd.randint(0, 90)), fill=(230, 240, 255, 255))
    elif kind == "colunas":
        ell(d, [280, 25, 330, 75], fill=(255, 230, 200, 255))
        for layer, color, base in ((0, far, 160), (1, sil, 185)):
            for x in range(10 + layer * 25, w, 70):
                ch = rnd.randint(50, 110)
                if rnd.random() < 0.3:
                    ch //= 2
                d.rectangle([x, base - ch, x + 14, base], fill=color + (255,))
                d.rectangle([x - 3, base - ch - 4, x + 17, base - ch], fill=color + (255,))
            d.rectangle([0, base, w, h], fill=color + (255,))
    elif kind == "vulcao":
        d.polygon([(90, 200), (180, 60), (215, 60), (310, 200)], fill=far + (255,))
        d.polygon([(180, 60), (197, 75), (215, 60)], fill=(255, 120, 30, 255))
        for _ in range(40):
            x, y = rnd.randint(0, w), rnd.randint(0, 150)
            d.point((x, y), fill=(255, rnd.randint(100, 200), 40, 255))
        pts = [(0, h)]
        for x in range(0, w + 30, 30):
            pts.append((x, 180 - rnd.randint(0, 25)))
        pts.append((w, h))
        d.polygon(pts, fill=sil + (255,))
    if name == "menu":
        for _ in range(50):
            x, y = rnd.randint(0, w), rnd.randint(0, h)
            d.point((x, y), fill=(255, rnd.randint(80, 180), 30, 255))
    return img


# ---------------------------------------------------------------- principal

def main():
    sheets = {}
    for name, frames in player_frames().items():
        for i, f in enumerate(frames):
            save(f, "Player", f"faisca_{name}_{i}.png")
        sheets["faisca_" + name] = frames

    cin = {"walk": [draw_cinzento(step=s, squash=q) for s, q in ((0, 0), (1, 1), (0, 0), (-1, -1))],
           "die": [draw_cinzento(dead=i) for i in (1, 2, 3, 4)]}
    fum = {"fly": [draw_fumacento(wing=i) for i in range(4)],
           "die": [draw_fumacento(wing=2, dead=i) for i in (1, 2, 3, 4)]}
    for name, frames in cin.items():
        for i, f in enumerate(frames):
            save(f, "Enemies", f"cinzento_{name}_{i}.png")
        sheets["cinzento_" + name] = frames
    for name, frames in fum.items():
        for i, f in enumerate(frames):
            save(f, "Enemies", f"fumacento_{name}_{i}.png")
        sheets["fumacento_" + name] = frames

    for i in range(4):
        save(draw_brasa(i), "Items", f"brasa_{i}.png")
        save(draw_fragmento(i), "Items", f"fragmento_{i}.png")
    for i in range(2):
        save(draw_coracao(i), "Items", f"coracao_{i}.png")

    for b in BIOMES:
        save(tile_fill(b, 1), "Tiles", f"{b}_terra.png")
        save(tile_top(b, 2), "Tiles", f"{b}_topo.png")
        save(tile_platform(b), "Tiles", f"{b}_plataforma.png")
    save(tile_moving(), "Tiles", "plataforma_movel.png")
    save(tile_falling(), "Tiles", "plataforma_cai.png")
    save(tile_spikes(), "Tiles", "espinhos.png")
    save(tile_vine(), "Tiles", "cipo.png")

    save(draw_fogueira(0, False), "Objects", "fogueira_apagada.png")
    for i in range(4):
        save(draw_fogueira(i, True), "Objects", f"fogueira_acesa_{i}.png")
        save(draw_saida(i), "Objects", f"saida_{i}.png")
    save(draw_saida(0, locked=True), "Objects", "saida_trancada.png")

    for name in BG:
        save(background(name), "Backgrounds", f"fundo_{name}.png")

    # Folha de prévia (só para conferir)
    preview = Image.new("RGBA", (32 * 10 * 4, 32 * 12 * 4), (60, 60, 70, 255))
    y = 0
    for key, frames in sheets.items():
        for i, f in enumerate(frames):
            preview.paste(f.resize((128, 128), Image.NEAREST), (i * 128, y * 128), f.resize((128, 128), Image.NEAREST))
        y += 1
    preview.save(os.path.join(OUT, "_previa_personagens.png"))


if __name__ == "__main__":
    main()
