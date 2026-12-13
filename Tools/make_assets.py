"""SASUKE ARENA 用のスプライト素材(PNG)を生成します。
  python Tools/make_assets.py
出力: Assets/Resources/Sprites/*.png (論理サイズの2倍の解像度)
差し替えたい場合は同名のPNGで上書きしてください (論理サイズ = 画像サイズ/2)。
"""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter, ImageChops

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'Sprites')
os.makedirs(OUT, exist_ok=True)
random.seed(7)


def hexc(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(4))


def save(img, name, w, h):
    """w,h = 論理サイズ。2倍解像度で保存"""
    img.resize((w * 2, h * 2), Image.LANCZOS).save(os.path.join(OUT, name + '.png'))


def vgrad(w, h, c1, c2):
    im = Image.new('RGBA', (w, h))
    d = ImageDraw.Draw(im)
    for y in range(h):
        d.line([(0, y), (w, y)], fill=lerp(c1, c2, y / max(1, h - 1)))
    return im


# ------------------------------------------------------------ background
def make_bg():
    w, h = 1920, 1080
    im = vgrad(w, h, hexc('#03050d'), hexc('#162645'))
    d = ImageDraw.Draw(im)
    for _ in range(160):
        x, y = random.randint(0, w), random.randint(0, 520)
        r = random.choice([1, 1, 2])
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, random.randint(60, 170)))
    # stands (silhouette + crowd)
    stand = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stand)
    sd.polygon([(0, 640), (w, 600), (w, 960), (0, 960)], fill=hexc('#090d18'))
    for row in range(6):
        y0 = 650 + row * 34 - row * 6
        for x in range(0, w, 22):
            yy = y0 + random.randint(-4, 4) + (x / w) * -36 + 36 * 0
            sd.ellipse([x, yy, x + 16, yy + 16], fill=hexc(random.choice(['#0d1424', '#10182c', '#0b111f'])))
    for _ in range(260):  # スマホ/ペンライト
        x, y = random.randint(0, w), random.randint(660, 900)
        c = random.choice([hexc('#ffd24a', 200), hexc('#7fd0ff', 200), hexc('#ff7a9a', 180)])
        sd.ellipse([x, y, x + 5, y + 5], fill=c)
    im = Image.alpha_composite(im, stand)
    # floodlight towers with glow + beams
    glow = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    for i in range(5):
        x = 200 + i * 380 - 140
        gd.polygon([(x - 18, 120), (x + 18, 120), (x + 260, h), (x - 260, h)], fill=(255, 240, 200, 26))
    glow = glow.filter(ImageFilter.GaussianBlur(22))
    im = Image.alpha_composite(im, glow)
    tw = ImageDraw.Draw(im)
    lights = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    ld = ImageDraw.Draw(lights)
    for i in range(5):
        x = 200 + i * 380 - 140
        tw.rectangle([x - 6, 130, x + 6, 640], fill=hexc('#0a0f1c'))
        tw.rectangle([x - 50, 90, x + 50, 130], fill=hexc('#141c30'))
        for k in range(5):
            ld.ellipse([x - 44 + k * 20, 100, x - 28 + k * 20, 118], fill=hexc('#fff4cf'))
    im = Image.alpha_composite(im, lights.filter(ImageFilter.GaussianBlur(10)))
    im = Image.alpha_composite(im, lights)
    # bottom darkening for readability
    shade = vgrad(w, h, (0, 0, 0, 0), (0, 0, 0, 110))
    im = Image.alpha_composite(im, shade)
    im.resize((1920, 1080), Image.LANCZOS).save(os.path.join(OUT, 'bg.png'))


def make_water():
    w, h = 1000, 70
    S = 2
    im = vgrad(w * S, h * S, hexc('#1768b0'), hexc('#06203d'))
    d = ImageDraw.Draw(im)
    for r in range(6):
        y0 = 6 + r * 11
        pts = [(x, (y0 + 3 * math.sin(x * 0.03 + r)) * S) for x in range(0, w * S, 4)]
        d.line(pts, fill=(170, 220, 255, 90 - r * 10), width=2)
    for _ in range(80):
        x, y = random.randint(0, w * S), random.randint(0, 20 * S)
        d.ellipse([x, y, x + 4, y + 2], fill=(255, 255, 255, 120))
    top = Image.new('RGBA', im.size, (0, 0, 0, 0))
    ImageDraw.Draw(top).rectangle([0, 0, w * S, 5], fill=(190, 230, 255, 150))
    im = Image.alpha_composite(im, top)
    save(im, 'water', w, h)


def make_ground():
    w, h = 1200, 120
    S = 2
    im = vgrad(w * S, h * S, hexc('#2a3b52'), hexc('#121b29'))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w * S, 8], fill=hexc('#6f86a6'))
    for x in range(0, w * S, 120):
        d.line([(x, 8), (x, h * S)], fill=(0, 0, 0, 70), width=3)
    for y in range(40, h * S, 60):
        d.line([(0, y), (w * S, y)], fill=(0, 0, 0, 50), width=2)
    save(im, 'ground', w, h)


# ------------------------------------------------------------ props
def rounded_pad(name, top, bot, edge):
    w, h = 100, 18
    S = 8
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([0, 0, w * S - 1, h * S - 1], radius=6 * S, fill=edge)
    body = vgrad(w * S, h * S, top, bot)
    mask = Image.new('L', (w * S, h * S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([2 * S, 2 * S, w * S - 2 * S, h * S - 2 * S], radius=5 * S, fill=255)
    im.paste(body, (0, 0), mask)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([5 * S, 3 * S, w * S - 5 * S, 6 * S], radius=2 * S, fill=(255, 255, 255, 110))
    for x in (10, w - 10):
        d.ellipse([x * S - 2 * S, 9 * S, x * S + 2 * S, 13 * S], fill=(0, 0, 0, 90))
    save(im, name, w, h)


def make_log():
    w = h = 120
    S = 8
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    c = w * S / 2
    d.ellipse([0, 0, w * S - 1, h * S - 1], fill=hexc('#3b2410'))
    d.ellipse([3 * S, 3 * S, w * S - 3 * S, h * S - 3 * S], fill=hexc('#9a6a38'))
    for k, col in enumerate(['#8a5a2b', '#a97a47', '#8a5a2b', '#a97a47', '#7a4c20']):
        r = (52 - k * 10) * S
        d.ellipse([c - r, c - r, c + r, c + r], outline=hexc(col), width=int(2.4 * S))
    d.ellipse([c - 6 * S, c - 6 * S, c + 6 * S, c + 6 * S], fill=hexc('#5b3a1a'))
    for a in range(0, 360, 45):  # ひび
        x, y = c + math.cos(math.radians(a)) * 30 * S, c + math.sin(math.radians(a)) * 30 * S
        d.line([(c, c), (x, y)], fill=(60, 35, 12, 90), width=S)
    d.arc([6 * S, 6 * S, w * S - 6 * S, h * S - 6 * S], 200, 260, fill=(255, 235, 200, 140), width=3 * S)
    save(im, 'log', w, h)


def make_wall():
    w, h = 340, 300
    S = 4
    wood = vgrad(w * S, h * S, hexc('#9b6236'), hexc('#4a2a14'))
    d = ImageDraw.Draw(wood)
    for y in range(0, h * S, 44 * S // 4):
        d.line([(0, y), (w * S, y)], fill=(0, 0, 0, 70), width=3)
    for _ in range(300):
        x, y = random.randint(0, w * S), random.randint(0, h * S)
        d.line([(x, y), (x + random.randint(20, 80), y)], fill=(255, 220, 170, 18), width=2)
    # 壁の形 (二次ベジェ) : p0=(0,300) p1=(170,300) p2=(190,0)
    pts = []
    for i in range(61):
        t = i / 60
        u = 1 - t
        x = u * u * 0 + 2 * u * t * 170 + t * t * 190
        y = u * u * 300 + 2 * u * t * 300 + t * t * 0
        pts.append((x * S, y * S))
    poly = pts + [(w * S, 0), (w * S, h * S), (0, h * S)]
    mask = Image.new('L', (w * S, h * S), 0)
    ImageDraw.Draw(mask).polygon(poly, fill=255)
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    im.paste(wood, (0, 0), mask)
    d = ImageDraw.Draw(im)
    d.line(pts, fill=hexc('#d8a56a'), width=5 * S // 2)
    d.rectangle([190 * S, 0, w * S, 7 * S], fill=hexc('#ffd24a'))
    d.rectangle([190 * S, 7 * S, w * S, 9 * S], fill=hexc('#a8841e'))
    save(im, 'wall', w, h)


def make_rope():
    w, h = 6, 420
    S = 6
    im = Image.new('RGBA', (w * S, h * S), hexc('#b8914f'))
    d = ImageDraw.Draw(im)
    for y in range(-w * S, h * S, 5 * S):
        d.line([(0, y + w * S), (w * S, y)], fill=hexc('#7d5f2c'), width=S)
    d.line([(S, 0), (S, h * S)], fill=(255, 255, 255, 40), width=S)
    save(im, 'rope', w, h)


def make_bell():
    w = h = 48
    S = 8
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([w * S / 2 - 3 * S, 0, w * S / 2 + 3 * S, 6 * S], outline=hexc('#7a5a10'), width=S)
    d.pieslice([6 * S, 6 * S, 42 * S, 46 * S], 180, 360, fill=hexc('#ffd24a'), outline=hexc('#7a5a10'), width=S)
    d.rectangle([6 * S, 26 * S, 42 * S, 38 * S], fill=hexc('#ffd24a'))
    d.line([(6 * S, 26 * S), (6 * S, 38 * S)], fill=hexc('#7a5a10'), width=S)
    d.line([(42 * S, 26 * S), (42 * S, 38 * S)], fill=hexc('#7a5a10'), width=S)
    d.rounded_rectangle([3 * S, 37 * S, 45 * S, 42 * S], radius=2 * S, fill=hexc('#e0b030'), outline=hexc('#7a5a10'), width=S)
    d.ellipse([20 * S, 40 * S, 28 * S, 47 * S], fill=hexc('#7a5a10'))
    d.arc([12 * S, 10 * S, 28 * S, 34 * S], 200, 270, fill=(255, 255, 255, 170), width=2 * S)
    save(im, 'bell', w, h)


def steel(name, w, h, vertical):
    S = 6
    im = vgrad(w * S, h * S, hexc('#c8d0de'), hexc('#5a6578')) if not vertical else Image.new('RGBA', (w * S, h * S))
    if vertical:
        d = ImageDraw.Draw(im)
        for x in range(w * S):
            d.line([(x, 0), (x, h * S)], fill=lerp(hexc('#dfe6f2'), hexc('#4a5568'), x / (w * S)))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, w * S - 1, h * S - 1], outline=hexc('#2a3140'), width=S // 2)
    save(im, name, w, h)


def make_handle():
    w, h = 24, 30
    S = 8
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([11 * S, 0, 13 * S, 12 * S], fill=hexc('#8f9bb0'))
    d.ellipse([2 * S, 8 * S, 22 * S, 28 * S], fill=hexc('#2a3140'))
    d.ellipse([4 * S, 10 * S, 20 * S, 26 * S], fill=hexc('#c8d0de'))
    d.ellipse([7 * S, 12 * S, 13 * S, 17 * S], fill=(255, 255, 255, 160))
    save(im, 'handle', w, h)


def make_peg():
    w, h = 22, 6
    S = 8
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([0, 0, w * S - 1, h * S - 1], radius=3 * S, fill=hexc('#2a3140'))
    d.rounded_rectangle([S, S, w * S - S, 4 * S], radius=2 * S, fill=hexc('#b9c4d8'))
    save(im, 'peg', w, h)


# ------------------------------------------------------------ ninja
OUTL = hexc('#17100a')
SKIN = hexc('#ffd7b0')
GI = hexc('#ff7a18')
GI2 = hexc('#ff9a3c')
PANT = hexc('#2b3050')
K = 8   # 描画倍率 (最終は論理の2倍へ縮小)


def draw_figure(w, h, ox, oy, pose, name):
    """pose: dict(hip, sh, head, legs[[p,p,p]..], arms[[p,p,p]..], hang)"""
    im = Image.new('RGBA', (w * K, h * K), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    def P(p):
        return ((ox + p[0]) * K, (oy + p[1]) * K)

    def seg(pts, width, col, out):
        wd = (width + (3.2 if out else 0)) * K
        col = OUTL if out else col
        ps = [P(p) for p in pts]
        d.line(ps, fill=col, width=int(wd), joint='curve')
        for q in ps:
            r = wd / 2
            d.ellipse([q[0] - r, q[1] - r, q[0] + r, q[1] + r], fill=col)

    def disc(c, r, col, out):
        r = (r + (1.6 if out else 0)) * K
        q = P(c)
        d.ellipse([q[0] - r, q[1] - r, q[0] + r, q[1] + r], fill=OUTL if out else col)

    hip, sh, hd = pose['hip'], pose['sh'], pose['head']
    for out in (True, False):
        for lg in pose['legs']:
            seg(lg, 10, PANT, out)
            disc(lg[-1], 5.6, hexc('#12131c'), out)    # 足袋
        seg([hip, sh], 15, GI, out)
        for ar in pose['arms']:
            seg(ar, 8, GI2, out)
            disc(ar[-1], 4.4, SKIN, out)
        disc(hd, 12.5, SKIN, out)
    # details
    seg([(hip[0] - 7, hip[1] - 2), (hip[0] + 7, hip[1] - 2)], 5, hexc('#1c1c2c'), False)  # 帯
    seg([hip, sh], 2, hexc('#ffb060'), False)
    q = P(hd)
    r = 12.5 * K
    d.pieslice([q[0] - r, q[1] - r, q[0] + r, q[1] + r], 180, 360, fill=hexc('#14100c'))  # 髪
    # 額当て + なびく帯
    by = q[1] - 2 * K
    d.rectangle([q[0] - r, by - 2.6 * K, q[0] + r, by + 2.6 * K], fill=(250, 250, 250, 255))
    tail = [(q[0] - r, by), (q[0] - r - 9 * K, by + 3 * K), (q[0] - r - 17 * K, by - 2 * K)]
    d.line(tail, fill=(250, 250, 250, 255), width=int(4 * K), joint='curve')
    d.line([(q[0] - r, by + 1 * K), (q[0] - r - 8 * K, by + 8 * K), (q[0] - r - 15 * K, by + 6 * K)], fill=(235, 235, 235, 255), width=int(3 * K), joint='curve')
    # 目
    ex, ey = q[0] + 5 * K, q[1] + 3.5 * K
    d.ellipse([ex - 1.8 * K, ey - 2.2 * K, ex + 1.8 * K, ey + 2.2 * K], fill=OUTL)
    d.ellipse([ex - 0.2 * K, ey - 1.6 * K, ex + 0.8 * K, ey - 0.6 * K], fill=(255, 255, 255, 255))
    save(im, name, w, h)


def make_ninjas():
    W, H, OX, OY = 110, 150, 55, 142
    legs_stand = [[(-2, -40), (-7, -20), (-9, -3)], [(2, -40), (7, -20), (9, -3)]]
    base = dict(hip=(0, -40), sh=(0, -76), head=(0, -92))
    poses = {
        'ninja_stand': dict(base, legs=legs_stand, arms=[[(-6, -74), (-18, -58), (-16, -42)], [(6, -74), (18, -58), (16, -42)]]),
        'ninja_out': dict(base, legs=legs_stand, arms=[[(-6, -74), (-24, -78), (-44, -86)], [(6, -74), (24, -78), (44, -86)]]),
        'ninja_up': dict(base, legs=legs_stand, arms=[[(-6, -76), (-18, -96), (-16, -120)], [(6, -76), (18, -96), (16, -120)]]),
        'ninja_run1': dict(hip=(0, -40), sh=(9, -74), head=(12, -90),
                           legs=[[(0, -40), (18, -30), (28, -10)], [(0, -40), (-12, -22), (-26, -12)]],
                           arms=[[(9, -72), (22, -62), (32, -74)], [(9, -72), (-8, -60), (-20, -70)]]),
        'ninja_run2': dict(hip=(0, -40), sh=(9, -74), head=(12, -90),
                           legs=[[(0, -40), (-16, -28), (-24, -8)], [(0, -40), (14, -22), (26, -14)]],
                           arms=[[(9, -72), (-8, -60), (-20, -70)], [(9, -72), (22, -62), (32, -74)]]),
        'ninja_crouch': dict(hip=(0, -30), sh=(4, -58), head=(7, -74),
                             legs=[[(0, -30), (14, -18), (9, -3)], [(0, -30), (-12, -16), (-9, -3)]],
                             arms=[[(4, -56), (-8, -44), (-22, -38)], [(4, -56), (-4, -42), (-16, -30)]]),
    }
    for n, p in poses.items():
        draw_figure(W, H, OX, OY, p, n)
    # ぶら下がり (手元が上)
    W2, H2, OX2, OY2 = 60, 130, 30, 6
    hang = dict(hip=(0, 76), sh=(0, 34), head=(0, 22),
                arms=[[(-6, 0), (-9, 16), (-4, 32)], [(6, 0), (9, 16), (4, 32)]])
    draw_figure(W2, H2, OX2, OY2, dict(hang, legs=[[(0, 76), (-4, 94), (-6, 112)], [(0, 76), (4, 94), (6, 112)]]), 'ninja_hang_a')
    draw_figure(W2, H2, OX2, OY2, dict(hang, legs=[[(0, 76), (8, 92), (15, 106)], [(0, 76), (-2, 94), (-4, 112)]]), 'ninja_hang_b')


if __name__ == '__main__':
    make_bg(); make_water(); make_ground()
    rounded_pad('platform', hexc('#e6edf8'), hexc('#8196b4'), hexc('#2b3548'))
    rounded_pad('platform_goal', hexc('#fff0a8'), hexc('#d9a21c'), hexc('#6b4a08'))
    make_log(); make_wall(); make_rope(); make_bell()
    steel('rail', 8, 410, True); steel('bar', 420, 8, False); steel('beam', 880, 8, False)
    make_handle(); make_peg(); make_ninjas()
    print('done ->', os.path.abspath(OUT))
