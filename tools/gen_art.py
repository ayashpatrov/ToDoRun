"""
Генератор пиксель-арта ToDoRun. Без внешних зависимостей (PNG пишется через zlib).
Запуск: python tools/gen_art.py
Результат: ToDoRun/Assets/Resources/Art/*.png и ToDoRun/Assets/Art/icon_app.png
"""
import os
import struct
import zlib
import random

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
OUT = os.path.join(ROOT, 'ToDoRun', 'Assets', 'Resources', 'Art')
OUT_ICON = os.path.join(ROOT, 'ToDoRun', 'Assets', 'Art')
OUT_WEB = os.path.join(ROOT, 'ToDoRun', 'Assets', 'WebGLTemplates', 'EverlastingSprint')
T = (0, 0, 0, 0)


def write_png(path, w, h, rows):
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        for x in range(w):
            raw.extend(rows[y][x])

    def chunk(tag, data):
        c = struct.pack('>I', len(data)) + tag + data
        return c + struct.pack('>I', zlib.crc32(tag + data) & 0xffffffff)

    png = b'\x89PNG\r\n\x1a\n'
    png += chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(bytes(raw), 9))
    png += chunk(b'IEND', b'')
    with open(path, 'wb') as f:
        f.write(png)


def C(h, a=255):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


class Img:
    def __init__(self, w, h, fill=T):
        self.w, self.h = w, h
        self.p = [[fill] * w for _ in range(h)]

    def set(self, x, y, c):
        if c is not None and 0 <= x < self.w and 0 <= y < self.h:
            self.p[y][x] = c

    def get(self, x, y):
        return self.p[y][x]

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, c)

    def frame(self, x0, y0, x1, y1, c):
        for x in range(x0, x1 + 1):
            self.set(x, y0, c); self.set(x, y1, c)
        for y in range(y0, y1 + 1):
            self.set(x0, y, c); self.set(x1, y, c)

    def save(self, name, folder=OUT):
        write_png(os.path.join(folder, name + '.png'), self.w, self.h, self.p)

    def scaled(self, k):
        o = Img(self.w * k, self.h * k)
        for y in range(self.h):
            for x in range(self.w):
                o.rect(x * k, y * k, x * k + k - 1, y * k + k - 1, self.p[y][x])
        return o


# ---------------------------------------------------------------- персонаж

HEAD = [
    "......HHHH......",
    ".....HHHHHH.....",
    ".....HSSSSS.....",
    ".....SSSSES.....",
    ".....SSSSSS.....",
    "......SSMM......",
]
TORSO = [
    "......CWTWC.....",
    "......CCTCC.....",
    "......CCTCC.....",
    "......DCCCD.....",
]
LEGS = {
    'A': ["......PPPPP.....",
          "......PP..PP....",
          ".....PP....PP...",
          ".....PP....PP...",
          "....PP......P...",
          "...BBB......BBB."],
    'B': ["......PPPPP.....",
          "......PPPPP.....",
          ".......PPPP.....",
          ".......PP.PP....",
          ".......PP.BB....",
          "......BBB......."],
    'C': ["......PPPPP.....",
          ".......PP.PP....",
          "......PP...PP...",
          ".....PP.....P...",
          ".....P......PP..",
          "....BB.......BB."],
    'D': ["......PPPPP.....",
          "......PPPPP.....",
          "......PPPP......",
          "......PP.PP.....",
          ".....BB..PP.....",
          ".........BBB...."],
    'J': ["......PPPPP.....",
          "......PPPPPP....",
          "......PP..PPP...",
          ".....BB.....BB..",
          "................",
          "................"],
    'F': ["......PPPPP.....",
          "......PP.PP.....",
          "......PP..PP....",
          ".....PP...PP....",
          ".....PP....PP...",
          "....BBB...BBB..."],
}
# руки: (x, y, ключ); hand — точка «передней» руки для аксессуаров
ARMS = {
    'swingF': ([(11, 6, 'C'), (12, 7, 'C'), (13, 7, 'S'), (5, 7, 'D'), (4, 8, 'D'), (4, 9, 'S')], (13, 7)),
    'down':   ([(11, 7, 'C'), (11, 8, 'C'), (11, 9, 'S'), (5, 7, 'D'), (5, 8, 'D'), (5, 9, 'S')], (11, 9)),
    'swingB': ([(5, 7, 'C'), (4, 8, 'C'), (3, 8, 'S'), (11, 7, 'D'), (12, 8, 'D'), (12, 9, 'S')], (12, 9)),
    'up':     ([(11, 5, 'C'), (12, 4, 'C'), (12, 3, 'S'), (5, 6, 'D'), (4, 5, 'D'), (4, 4, 'S')], (12, 3)),
    'flail':  ([(11, 5, 'C'), (12, 4, 'S'), (5, 7, 'D'), (4, 6, 'D'), (3, 5, 'S')], (12, 4)),
}
FRAMES = {
    'run0': ('A', 'swingF', 0, 'normal'),
    'run1': ('B', 'down', 0, 'normal'),
    'run2': ('C', 'swingB', 0, 'normal'),
    'run3': ('D', 'down', 0, 'normal'),
    'jump': ('J', 'up', 0, 'normal'),
    'fall': ('F', 'up', 0, 'normal'),
    'stumble': ('A', 'flail', 1, 'pain'),
    'dead': ('F', 'down', 0, 'dead'),
}

BASE_PAL = {
    'H': '#5A3A22', 'S': '#F1C27D', 'E': '#1B1B1B', 'M': '#B5543C',
    'C': '#EDEDED', 'D': '#BDBDBD', 'W': '#FFFFFF', 'T': '#D7263D',
    'P': '#33333D', 'B': '#1B1B1B', 'K': '#101010', 'A': '#FFFFFF', 'Z': '#7A4A2A',
}
SKINS = {
    'office':     {},
    'intern':     {'C': '#A9D4F5', 'D': '#7FB1DA', 'T': '#A9D4F5', 'W': '#A9D4F5', 'P': '#4A4A5E', 'H': '#C98B3C',
                   'A': '#FFFFFF', 'Z': '#6B3E1F'},
    'courier':    {'C': '#3FBF5A', 'D': '#2E8C42', 'T': '#3FBF5A', 'W': '#3FBF5A', 'P': '#2B2B33', 'H': '#2A1A10',
                   'A': '#E8462B', 'Z': '#B07A3E'},
    'freelancer': {'C': '#9EC8FF', 'D': '#5E8FD6', 'T': '#9EC8FF', 'W': '#9EC8FF', 'P': '#9EC8FF', 'H': '#3B2A1A',
                   'B': '#E0E0E0', 'A': '#8A8A92', 'Z': '#4FD1FF'},
    'manager':    {'C': '#2B3A67', 'D': '#1E2A4D', 'W': '#FFFFFF', 'T': '#4F7BD6', 'P': '#1E2A4D', 'H': '#4A3020',
                   'A': '#111111', 'Z': '#111111'},
    'coach':      {'C': '#34343A', 'D': '#26262B', 'W': '#34343A', 'T': '#34343A', 'P': '#4A4A52', 'H': '#121212',
                   'A': '#9A9AA0', 'Z': '#111111'},
    'director':   {'C': '#5A5F6B', 'D': '#474B55', 'W': '#FFFFFF', 'T': '#7A1020', 'P': '#474B55', 'H': '#A8A8A8',
                   'A': '#FFD23F', 'Z': '#FFD23F'},
    'investor':   {'C': '#2A2A30', 'D': '#1E1E23', 'W': '#FFFFFF', 'T': '#FFD23F', 'P': '#2A2A30', 'H': '#1A1A1A',
                   'A': '#111111', 'Z': '#FFD23F'},
}


def compose(frame, skin):
    legs, arms, shift, face = FRAMES[frame]
    pal = dict(BASE_PAL)
    pal.update(SKINS[skin])
    keys = [['.'] * 16 for _ in range(16)]
    for y, row in enumerate(HEAD + TORSO):
        for x, ch in enumerate(row):
            if ch != '.':
                xx = x + shift
                if 0 <= xx < 16:
                    keys[y][xx] = ch
    for y, row in enumerate(LEGS[legs]):
        for x, ch in enumerate(row):
            if ch != '.':
                keys[10 + y][x] = ch
    pts, hand = ARMS[arms]
    for (x, y, k) in pts:
        keys[y][x + (shift if y < 10 else 0)] = k
    hx, hy = hand
    if hy < 10:
        hx += shift

    # лицо
    if face == 'pain':
        keys[3][9 + shift] = 'E'; keys[3][8 + shift] = 'E'
        keys[5][8 + shift] = 'M'; keys[5][9 + shift] = 'S'
    elif face == 'dead':
        keys[3][9] = 'K'; keys[2][8] = 'K'; keys[4][8] = 'K'
        keys[5][8] = 'K'; keys[5][9] = 'K'

    acc = []  # (x, y, colorkey)
    s = shift
    if skin == 'intern':
        acc += [(7 + s, 8, 'A'), (8 + s, 7, 'Z')]
        acc += [(hx, hy - 1, 'A'), (hx + 1, hy - 1, 'A'), (hx, hy - 2, 'Z'), (hx + 1, hy - 2, 'A')]
    elif skin == 'courier':
        for x in range(5 + s, 11 + s):
            acc.append((x, 0, 'A')); acc.append((x, 1, 'A'))
        acc += [(11 + s, 1, 'A'), (12 + s, 1, 'A')]
        for y in range(5, 10):
            for x in range(2 + s, 5 + s):
                acc.append((x, y, 'Z'))
        acc += [(2 + s, 5, 'K'), (3 + s, 5, 'K'), (4 + s, 5, 'K')]
    elif skin == 'freelancer':
        for y in (7, 9):
            for x in range(16):
                if keys[y][x] == 'C':
                    keys[y][x] = 'D'
        for y in (11, 13):
            for x in range(16):
                if keys[y][x] == 'P':
                    keys[y][x] = 'D'
        acc += [(5 + s, 0, 'H'), (10 + s, 0, 'H'), (11 + s, 1, 'H')]
        acc += [(3, 8, 'A'), (4, 8, 'A'), (5, 8, 'A'), (3, 9, 'A'), (4, 9, 'Z'), (5, 9, 'A')]
    elif skin == 'manager':
        for x in range(6 + s, 10 + s):
            acc.append((x, 0, 'A'))
        acc += [(5 + s, 1, 'A'), (5 + s, 2, 'A'), (5 + s, 3, 'A'), (6 + s, 4, 'A'), (7 + s, 5, 'A')]
    elif skin == 'coach':
        for x in range(6 + s, 10 + s):
            acc.append((x, 5, 'C'))
        acc += [(hx, hy - 1, 'A'), (hx, hy - 2, 'Z'), (hx + 1, hy - 2, 'Z')]
    elif skin == 'director':
        acc += [(hx - 1, hy, 'A')]
    elif skin == 'investor':
        acc += [(7 + s, 3, 'K'), (8 + s, 3, 'K'), (9 + s, 3, 'K'), (10 + s, 3, 'K'), (6 + s, 3, 'K')]
        acc += [(hx - 1, hy, 'Z')]
    for (x, y, k) in acc:
        if 0 <= x < 16 and 0 <= y < 16:
            keys[y][x] = k

    img = Img(16, 16)
    for y in range(16):
        for x in range(16):
            k = keys[y][x]
            if k != '.':
                img.set(x, y, C(pal[k]))
    return img


def gen_characters():
    for skin in SKINS:
        for fr in FRAMES:
            compose(fr, skin).save(f'char_{skin}_{fr}')


# ---------------------------------------------------------------- люди навстречу (спека, 6.6)

NPC_FAT = [
    "......HHHH......",
    ".....HHHHHH.....",
    ".....SSSSSH.....",
    ".....SESSSH.....",
    ".....SSSSSS.....",
    "......MSSS......",
    "....CCWTWCCC....",
    "...CCCWTWCCCD...",
    "..CCCCCTCCCCDD..",
    "..CCCCCTCSCCDD..",
    "..CCCCCTCCCCDD..",
    "...CCCCCCCCDD...",
    "...KKKKYKKKKK...",
]
NPC_FAT_LEGS = [
    ["....PPP..PPP....",
     "....PP....PP....",
     "...BBB...BBB...."],
    [".....PPPPPP.....",
     "......PPPP......",
     ".....BBBBB......"],
]
# дама из Департамента развития персональных компетенций: серый юбочный костюм, блондинка, папка
NPC_DEPT = [
    "......HHHH......",
    ".....HHHHHH.....",
    ".....SSSHHH.....",
    ".....ESSHHHH....",
    ".....SSSSHHH....",
    "......RSSHHH....",
    ".......SHHH.....",
    "......WCCCD.....",
    "....FFFCCCD.....",
    "....FffSCCD.....",
    "....FFFCCD......",
    "......CCCCD.....",
    "......CCCCD.....",
]
NPC_DEPT_LEGS = [
    [".......SSS......",
     "......SS..S.....",
     ".....KK..KK....."],
    [".......SSS......",
     ".......SS.......",
     "......KKK......."],
]
NPC_PAL = {'H': '#4A3020', 'S': '#F1C27D', 'E': '#1B1B1B', 'M': '#B5543C', 'W': '#FFFFFF', 'K': '#1B1B1B',
           'Y': '#FFD23F', 'B': '#1B1B1B', 'R': '#D7263D', 'F': '#C23B4E', 'f': '#FFFFFF', 'A': '#D8D8E0',
           'O': '#FF7A1C', 'Z': '#8A5A34'}
NPCS = {
    # палитра и мелкие детали поверх: (x, y, ключ)
    'manager':  ({'C': '#A9D4F5', 'D': '#7FB1DA', 'T': '#2B3A67', 'P': '#3A3A48'},
                 [(7, 0, 'K'), (8, 0, 'K'), (8, 1, 'K'), (8, 2, 'K'), (8, 3, 'K'), (7, 4, 'K'), (6, 5, 'K')]),   # гарнитура
    'product':  ({'C': '#7A5CC8', 'D': '#5C429C', 'T': '#7A5CC8', 'W': '#7A5CC8', 'P': '#3E5A8C', 'B': '#F0F0F0',
                  'K': '#5C429C', 'Y': '#5C429C', 'H': '#2A1A10'},
                 [(6, 5, 'H'), (7, 5, 'H'), (8, 5, 'H'), (7, 4, 'H'), (8, 4, 'H'), (2, 8, 'A'), (2, 9, 'A'), (3, 9, 'S')]),  # борода, телефон
    'business': ({'C': '#444458', 'D': '#32323F', 'T': '#FFD23F', 'P': '#383848', 'H': '#F1C27D'},
                 [(5, 5, 'Z'), (4, 5, 'Z'), (3, 5, 'O'), (10, 9, 'Y')]),                                      # лысый, сигара
    'director': ({'C': '#6A7080', 'D': '#525766', 'T': '#A01428', 'P': '#525766', 'H': '#C8C8D0'},
                 [(6, 4, 'H'), (5, 4, 'H'), (8, 9, 'Y')]),                                                    # седые усы, часы
}


def gen_people():
    def draw(rows, pal, extra, name):
        im = Img(16, 16)
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch != '.':
                    im.set(x, y, C(pal[ch]))
        for (x, y, k) in extra:
            im.set(x, y, C(pal[k]))
        im.save(name)
    for i in range(2):
        for who, (over, extra) in NPCS.items():
            draw(NPC_FAT + NPC_FAT_LEGS[i], {**NPC_PAL, **over}, extra, f'char_npc_{who}_{i}')
        dept = {**NPC_PAL, 'H': '#F5D76E', 'C': '#9A9AA6', 'D': '#74747E'}
        draw(NPC_DEPT + NPC_DEPT_LEGS[i], dept, [], f'char_npc_dept_{i}')


# ---------------------------------------------------------------- блоки

def block(name, fill, border, light, shade):
    im = Img(16, 16, C(fill))
    im.frame(0, 0, 15, 15, C(border))
    for x in range(1, 15):
        im.set(x, 1, C(light))
        im.set(x, 14, C(shade))
    for y in range(1, 15):
        im.set(1, y, C(light))
        im.set(14, y, C(shade))
    im.set(1, 1, C(light))
    im.save(name)


def gen_blocks():
    block('blk_normal', '#EDE6D6', '#8C8475', '#FFFFFF', '#C9C0AE')
    block('blk_epic', '#CDB0F5', '#6B4A9E', '#EFE2FF', '#A584D6')
    block('blk_hanging', '#F2C6D8', '#9A5D78', '#FFE6F0', '#D79AB5')
    block('blk_retract', '#BDEAF0', '#4E8E99', '#E6FBFF', '#8CC6CF')
    block('blk_growing', '#F7D7A8', '#A8743A', '#FFF0D9', '#D9AE73')
    block('blk_challenge', '#FFD84A', '#A86A10', '#FFF6C0', '#E0A82C')

    def box(name, inner, mark):
        im = Img(8, 8)
        im.frame(0, 0, 7, 7, C('#3A3A44'))
        im.rect(1, 1, 6, 6, C(inner))
        for (x, y, c) in mark:
            im.set(x, y, C(c))
        im.save(name)

    box('chk_empty', '#FFFFFF', [])
    g = '#1FA34A'
    box('chk_ok', '#FFFFFF', [(2, 4, g), (3, 5, g), (4, 4, g), (5, 3, g), (6, 2, g), (3, 4, g), (4, 3, g)])
    r = '#E0283A'
    box('chk_fail', '#FFFFFF', [(2, 2, r), (3, 3, r), (4, 4, r), (5, 5, r), (5, 2, r), (4, 3, r), (3, 4, r), (2, 5, r)])
    box('chk_grey', '#B8B8B8', [(2, 4, '#7A7A7A'), (3, 4, '#7A7A7A'), (4, 4, '#7A7A7A'), (5, 4, '#7A7A7A')])

    ch = Img(4, 8)
    ch.frame(0, 0, 3, 3, C('#8A8A92'))
    ch.set(1, 4, C('#6A6A72')); ch.set(2, 5, C('#8A8A92')); ch.set(1, 6, C('#6A6A72')); ch.set(2, 7, C('#8A8A92'))
    ch.save('tile_chain')

    ar = Img(8, 8)
    o = C('#FF9F1C')
    for (x, y) in [(1, 1), (2, 2), (3, 3), (2, 4), (1, 5), (4, 1), (5, 2), (6, 3), (5, 4), (4, 5)]:
        ar.set(x, y + 1, o)
    ar.save('fx_grow')


# ---------------------------------------------------------------- окружение

def gen_env():
    random.seed(7)
    top = Img(16, 16, C('#1E1830'))
    for x in range(16):
        top.set(x, 0, C('#8E6CFF'))
        top.set(x, 1, C('#4B3A8C'))
    for _ in range(10):
        top.set(random.randrange(16), random.randrange(3, 16), C('#2A2244'))
    top.save('tile_floor_top')

    fill = Img(16, 16, C('#141020'))
    for _ in range(12):
        fill.set(random.randrange(16), random.randrange(16), C('#1D1730'))
    fill.save('tile_floor_fill')

    wall = Img(32, 16, C('#6E6E72'))
    mortar = C('#56565A')
    for x in range(32):
        wall.set(x, 7, mortar); wall.set(x, 15, mortar)
    for y in range(0, 7):
        wall.set(0, y, mortar); wall.set(16, y, mortar)
    for y in range(8, 15):
        wall.set(8, y, mortar); wall.set(24, y, mortar)
    for _ in range(40):
        x, y = random.randrange(32), random.randrange(16)
        if wall.get(x, y) != mortar:
            wall.set(x, y, C(random.choice(['#7A7A7E', '#646468', '#727276'])))
    wall.save('tile_wall')

    edge = Img(16, 4)
    for x in range(16):
        edge.set(x, 0, C('#4A4A4E'))
        edge.set(x, 1, C('#3A3A3E'))
        if random.random() < 0.5:
            edge.set(x, 2, C('#3A3A3E'))
        if random.random() < 0.2:
            edge.set(x, 3, C('#5A5A5E'))
    edge.save('tile_wall_edge')

    bg1 = Img(128, 128)
    for x0 in (10, 47, 90, 115):
        for y in range(128):
            if random.random() < 0.85:
                bg1.set(x0, y, C('#17121F'))
                if random.random() < 0.3:
                    bg1.set(x0 + 1, y, C('#120E18'))
    for _ in range(60):
        bg1.set(random.randrange(128), random.randrange(128), C('#1C1626'))
    bg1.save('tile_bg1')

    bg2 = Img(128, 128)
    for _ in range(14):
        c = random.choice(['#FF4FA3', '#39FF88', '#FF9F1C', '#7A5CFF', '#4FD1FF'])
        x, y = random.randrange(128), random.randrange(128)
        bg2.set(x, y, C(c, 200))
        if random.random() < 0.4:
            bg2.set(x + 1, y, C(c, 90)); bg2.set(x, y + 1, C(c, 90))
    for _ in range(30):
        bg2.set(random.randrange(128), random.randrange(128), C('#2A2238', 160))
    bg2.save('tile_bg2')

    # монетка, 4 кадра вращения
    gold, dark, shine = C('#FFD23F'), C('#C98A00'), C('#FFF6C9')
    widths = [3, 2, 0, 2]
    for i, hw in enumerate(widths):
        im = Img(8, 8)
        for y in range(8):
            for x in range(8):
                dx = (x - 3.5) / max(hw + 0.5, 0.5)
                dy = (y - 3.5) / 3.6
                if dx * dx + dy * dy <= 1.0:
                    im.set(x, y, gold)
        if hw == 0:
            im.rect(3, 0, 4, 7, dark)
        else:
            for y in range(8):
                for x in range(8):
                    if im.get(x, y) == gold:
                        if x > 3.5 + hw * 0.5 or y > 5:
                            im.set(x, y, dark)
            im.set(3, 2, shine)
        im.save(f'coin_{i}')

    Img(1, 1, (255, 255, 255, 255)).save('fx_px')
    bang = Img(4, 8)
    bang.rect(1, 0, 2, 4, C('#FF3030'))
    bang.rect(1, 6, 2, 7, C('#FF3030'))
    bang.save('fx_bang')

    vig = Img(160, 90)
    for y in range(90):
        for x in range(160):
            dx = (x - 79.5) / 80.0
            dy = (y - 44.5) / 45.0
            d = (dx * dx + dy * dy) ** 0.5
            a = max(0.0, min(1.0, (d - 0.55) / 0.6))
            vig.set(x, y, (0, 0, 0, int(255 * a)))
    vig.save('vignette')


# ---------------------------------------------------------------- UI

def gen_ui():
    """Пиксельные плашки интерфейса. Сетка общая с миром: 1 пиксель спрайта = 1 пиксель мира."""

    def button(name, outline, face, light, dark, pressed=False):
        # 12x12, 9-slice по 4 px: светлая обводка со срезанными углами, объём (свет сверху-слева, тень снизу-справа)
        im = Img(12, 12)
        im.rect(1, 0, 10, 11, C(outline))
        im.rect(0, 1, 11, 10, C(outline))
        im.rect(1, 1, 10, 10, C(face))
        if pressed:
            # нажата: тень сверху, кнопка «утоплена»
            im.rect(1, 1, 10, 2, C(dark))
            im.rect(1, 1, 1, 10, C(dark))
        else:
            im.rect(1, 1, 10, 1, C(light))
            im.rect(1, 1, 1, 9, C(light))
            im.rect(1, 9, 10, 10, C(dark))
            im.rect(10, 2, 10, 10, C(dark))
        im.save(name)

    # обычные
    button('ui_button',        '#C9BFAE', '#3A2F4E', '#5E4E7E', '#221A30')
    button('ui_button_hover',  '#F0E8DA', '#463A5E', '#6E5C92', '#271E36')
    button('ui_button_down',   '#C9BFAE', '#2E2540', '#5E4E7E', '#1A1424', pressed=True)
    button('ui_button_off',    '#5C5866', '#2A2630', '#34303C', '#201C26')
    # главные (Новая игра, Да, Купить): «дофаминовый» цвет
    button('ui_button_p',       '#F0D8C8', '#8A3B5C', '#B85C82', '#57213A')
    button('ui_button_p_hover', '#FFF0E4', '#9C466A', '#CC6E96', '#5E2440')
    button('ui_button_p_down',  '#F0D8C8', '#6E2C48', '#B85C82', '#45192E', pressed=True)

    # панель: светлая обводка со срезанными углами, тёмный зазор, внутренняя рамка
    pn = Img(12, 12)
    pn.rect(1, 0, 10, 11, C('#C9BFAE'))
    pn.rect(0, 1, 11, 10, C('#C9BFAE'))
    pn.rect(1, 1, 10, 10, C('#0C0912'))
    pn.rect(3, 2, 8, 9, C('#3A3046'))
    pn.rect(2, 3, 9, 8, C('#3A3046'))
    pn.rect(3, 3, 8, 8, C('#141019'))
    pn.save('ui_panel')

    # надгробие 32x32: полукруглый верх (радиус 12), 9-slice: слева/справа 12, сверху 14, снизу 6
    tb = Img(32, 32)
    R = 12
    def inside(x, y, r):
        # верхние углы скруглены радиусом r
        if y < R and (x < R or x > 31 - R):
            dx = (x + 0.5) - (R if x < R else 32 - R)
            dy = (y + 0.5) - R
            return dx * dx + dy * dy <= r * r
        return 0 <= x < 32 and 0 <= y < 32
    for y in range(32):
        for x in range(32):
            if inside(x, y, R):
                tb.set(x, y, C('#9A9AA6'))
            if 1 <= x <= 30 and y >= 1 and y <= 30 and inside(x, y, R - 1):
                tb.set(x, y, C('#4A4A54'))
            if 2 <= x <= 29 and y >= 2 and y <= 29 and inside(x, y, R - 2):
                tb.set(x, y, C('#3E3E47'))
    # свет слева-сверху, тень снизу
    for y in range(32):
        for x in range(32):
            if tb.get(x, y) == C('#4A4A54') and (x < 16 and y < 20):
                tb.set(x, y, C('#5A5A66'))
    tb.rect(1, 29, 30, 30, C('#2E2E36'))
    tb.save('ui_tomb')

    bar = Img(8, 8, C('#000000'))
    bar.rect(1, 0, 6, 7, C('#C9BFAE'))
    bar.rect(0, 1, 7, 6, C('#C9BFAE'))
    bar.rect(1, 1, 6, 6, C('#000000'))
    bar.save('ui_bar_bg')
    Img(4, 4, (255, 255, 255, 255)).save('ui_white')

    p = Img(10, 10)
    p.rect(2, 1, 3, 8, C('#E8E0D0'))
    p.rect(6, 1, 7, 8, C('#E8E0D0'))
    p.save('ui_pause')


def gen_record_tomb():
    """Маленькое покосившееся надгробие на месте прошлого рекорда (12x14, стоит на полу)."""
    art = [
        '.....oooo...',
        '....olllso..',
        '...ollsssso.',
        '...olsscsso.',
        '..olsscccso.',
        '..olssscsso.',
        '..olssscsdo.',
        '.olssssssdo.',
        '.olsssssddo.',
        '.olssssssdo.',
        'olssssssddo.',
        'olsssssssdo.',
        'oooooooooo..',
        '.gggggggggg.',
    ]
    pal = {'o': C('#2A2A30'), 'l': C('#A4A4B0'), 's': C('#7A7A84'), 'd': C('#5A5A64'),
           'c': C('#45454E'), 'g': C('#3A2E26')}
    im = Img(12, 14)
    for y, row in enumerate(art):
        for x, ch in enumerate(row):
            if ch in pal:
                im.set(x, y, pal[ch])
    im.save('deco_tomb')


# Петля спринта: сетка 64x64, строки 10..53 (выше и ниже пусто). Вектор: logo/logo-pixel.svg
LOOP_TOP = 10
LOOP = """
..........................ttttt..bbbbb..........................
.......................ttttttt..bbbbbbbbb.......................
.....................tttttttt..bbbbbbbbbbbb.....................
....................tttttttt..bbbbbbbbbbbbbb....................
..................ttttttttt..bbbbbbbbbbbbbbbbb..................
.................ttttttttt..bbbbbbbbbbbbbbbbbbb.................
................ttttttttttt..bbbbbbbbbbbbbbbbbbb................
...............ttttttttttttt..bbbbbbbbbbbbbbbbbbb...............
..............ttttttttttttttt..bbbbbbbbbbbbbbbbbbb..............
..............tttttttttttttttt..bbbbbbbbbbbbbbbbbb..............
..............ttttttttttttttttt..bbbbbbbbbbbbb..................
............G..ttttttttttttttt....bbbbbbbbbbbb..................
............GG..ttttttttttt..........bbbbbbbb..yyyyy............
...........GGGG..ttttttttt............bbbbbb..yyyyyyy...........
...........GGGGG..tttttt................bbb..yyyyyyyy...........
...........GGGGGG.......................bb..yyyyyyyyy...........
..........GGGGGGG..........................yyyyyyyyyyy..........
..........GGGGGGGGGGGG....................yyyyyyyyyyyy..........
..........GGGGGGGGGGGG....................yyyyyyyyyyyy..........
..........GGGGGGGGGGGG....................yyyyyyyyyyyy..........
..........GGGGGGGGGGG......................yyyyyyyyyyy..........
..........GGGGGGGGGGG......................yyyyyyyyyyy..........
..........GGGGGGGGGGG......................yyyyyyyyyyy..........
..........GGGGGGGGGGG......................yyyyyyyyyyy..........
..........GGGGGGGGGGGG....................yyyyyyyyyyyy..........
..........GGGGGGGGGGGG....................yyyyyyyyyyyy..........
..........GGGGGGGGGGGG....................yyyyyyyyyyyy..........
..........GGGGGGGGGGGGG........................yyyyyyy..........
...........GGGGGGGGGGGGG.......................yyyyyy...........
...........GGGGGGGGGGGGG................oooooo..yyyyy...........
...........GGGGGGGGGGGGGGG............ooooooooo..yyyy...........
.....................................ooooooooooo..yy............
..................................ooooooooooooooo..y............
...rrrrrrrrrrrrrrrrrrrrrrrrrrrr..ooooooooooooooooo...GGG........
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrr..oooooooooooooooo...GGGG.......
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrrr..ooooooooooooooo..GGGGGG......
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr..ooooooooooooo..GGGGGGGG.....
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr..ooooooooooo...GGGGGGGGG....
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr..ooooooooo...GGGGGGGGGGG...
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr..ooooooooo...GGGGGGGGGGG....
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrrrr..oooooooo....GGGGGGGGGGG.....
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrrr..oooooooo...GGGGGGGGGGGG......
...rrrrrrrrrrrrrrrrrrrrrrrrrrrrr..ooooooo....GGGGGGGGGGGG.......
...rrrrrrrrrrrrrrrrrrrrrrrrrrrr..ooooo.....GGGGGGGGGGGGG........
""".split()
LOOP_PAL = {'r': '#FF5959', 'o': '#FF833B', 'y': '#FFD462', 'b': '#6279FF', 't': '#43CC93', 'G': '#43CC53'}
ICON_BG = '#C4C8CE'


def gen_icon():
    """Иконка: офисный работник бежит по петле спринта.
    icon_app (256) — обычная иконка; icon_bg, icon_fg и icon_mono (512) — слои adaptive-иконки Android.
    Слой Android — 108 dp, видно около 72 dp в центре, поэтому поля там шире."""
    def loop(im, k):
        o = (im.w - 64 * k) // 2
        for y, row in enumerate(LOOP):
            for x, ch in enumerate(row):
                if ch != '.':
                    X, Y = o + x * k, o + (y + LOOP_TOP) * k
                    im.rect(X, Y, X + k - 1, Y + k - 1, C(LOOP_PAL[ch]))

    def runner(im, k):
        o, s = (im.w - 64 * k) // 2, 2 * k
        guy = compose('run0', 'office')
        for y in range(16):
            for x in range(16):
                c = guy.get(x, y)
                if c[3] > 0:
                    X, Y = o + 16 * k + x * s, o + 12 * k + y * s
                    im.rect(X, Y, X + s - 1, Y + s - 1, c)

    app = Img(256, 256, C(ICON_BG))
    loop(app, 3)
    runner(app, 3)
    app.save('icon_app', OUT_ICON)
    # страница WebGL: иконка загрузки, значок вкладки и превью шаблона в Player Settings
    for name, size, k, folder in (('icon', 160, 2, os.path.join(OUT_WEB, 'TemplateData')),
                                  ('favicon', 64, 1, os.path.join(OUT_WEB, 'TemplateData')),
                                  ('thumbnail', 128, 2, OUT_WEB)):
        web = Img(size, size, C(ICON_BG))
        loop(web, k)
        runner(web, k)
        os.makedirs(folder, exist_ok=True)
        web.save(name, folder)
    bg = Img(512, 512, C(ICON_BG))
    loop(bg, 4)
    bg.save('icon_bg', OUT_ICON)
    fg = Img(512, 512)
    runner(fg, 4)
    fg.save('icon_fg', OUT_ICON)
    # одноцветный слой для тематических иконок (Android 13+): система берёт только альфу
    mono = Img(512, 512)
    loop(mono, 4)
    man = [(x, y) for y in range(512) for x in range(512) if fg.get(x, y)[3] > 0]
    for (x, y) in man:
        if x % 4 == 0 and y % 4 == 0:
            mono.rect(x - 4, y - 4, x + 7, y + 7, T)  # просвет вокруг человека
    for (x, y) in man:
        mono.set(x, y, C('#FFFFFF'))
    for row in mono.p:
        row[:] = [C('#FFFFFF') if c[3] else T for c in row]
    mono.save('icon_mono', OUT_ICON)


def gen_daily():
    """Стикер планёрки (16x16): жёлтая записка с загнутым углом; вариант с галочкой.
    И белый силуэт для иконки уведомления Android (24x24, только альфа)."""
    base = [
        'oooooooooooooo..',
        'ohhhhhhhhhhhho..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyyyyo..',
        'oyyyyyyyyyooooo.',
        'oyyyyyyyyyossso.',
        'oyyyyyyyyyosso..',
        'oyyyyyyyyyoso...',
        'ooooooooooooo...',
    ]
    pal = {'o': C('#3A2E1A'), 'y': C('#F2C94C'), 'h': C('#FFE08A'), 's': C('#C99A2E')}

    def note(done):
        im = Img(16, 16)
        for y, row in enumerate(base):
            for x, ch in enumerate(row):
                if ch in pal: im.set(x, y, pal[ch])
        if done:
            g = C('#1FA34A')
            for (x, yy) in [(3, 7), (4, 8), (5, 9), (6, 8), (7, 7), (8, 6), (9, 5), (10, 4),
                            (3, 6), (4, 7), (5, 8), (6, 7), (7, 6), (8, 5), (9, 4), (10, 3)]:
                im.set(x, yy, g)
        else:
            ln = C('#8A6A2A')
            for yy in (4, 7):
                for x in range(3, 11): im.set(x, yy, ln)
            for x in range(3, 8): im.set(x, 10, ln)
        return im
    note(False).save('ui_daily')
    note(True).save('ui_daily_ok')

    w = C('#FFFFFF')
    im = Img(24, 24)
    im.rect(3, 3, 20, 20, w)
    im.rect(5, 5, 18, 18, T)
    for (x, y) in [(7, 12), (8, 13), (9, 14), (10, 15), (11, 14), (12, 13), (13, 12), (14, 11), (15, 10), (16, 9),
                   (7, 11), (8, 12), (9, 13), (10, 14), (11, 13), (12, 12), (13, 11), (14, 10), (15, 9), (16, 8)]:
        im.set(x, y, w)
    im.scaled(4).save('notif_small', OUT_ICON)


def gen_epitaph_tomb(force=False):
    """Надгробие экрана смерти (160x144). Чистый серый камень без надписей: текст кладёт игра.
    Файл можно заменить своим рисунком: если он уже есть, генератор его не трогает (force — перезаписать)."""
    path = os.path.join(OUT, 'epitaph_tomb.png')
    if os.path.exists(path) and not force:
        return
    import random
    rnd = random.Random(7)
    W, H = 160, 144
    im = Img(W, H)
    o, fill, hi, sh, dk = C('#26262C'), C('#8C8C96'), C('#A8A8B2'), C('#6E6E78'), C('#5A5A64')
    bx0, bx1 = 10, W - 11            # плита
    base_y = H - 14                  # постамент
    r = (bx1 - bx0) // 2
    cx = (bx0 + bx1) / 2
    top = 2
    cy = top + r
    def inside(x, y):
        if y >= base_y or x < bx0 or x > bx1 or y < top:
            return False
        if y < cy:
            return (x - cx) ** 2 + (y - cy) ** 2 <= r * r
        return True
    for y in range(H):
        for x in range(W):
            if inside(x, y):
                c = fill
                # свет слева, тень справа
                if not inside(x - 3, y) : c = hi
                elif not inside(x + 4, y): c = sh
                elif rnd.random() < 0.05: c = sh if rnd.random() < 0.6 else hi
                im.set(x, y, c)
    for y in range(H):
        for x in range(W):
            if inside(x, y) and (not inside(x - 1, y) or not inside(x + 1, y) or not inside(x, y - 1)):
                im.set(x, y, o)
    # постамент
    im.rect(2, base_y, W - 3, H - 1, dk)
    im.rect(2, base_y, W - 3, base_y + 1, sh)
    im.frame(2, base_y, W - 3, H - 1, o)
    for _ in range(40):
        im.set(rnd.randint(4, W - 5), rnd.randint(base_y + 3, H - 3), sh)
    # трещина справа сверху
    x, y = bx1 - 22, top + 18
    for _ in range(14):
        im.set(x, y, dk); im.set(x + 1, y, o)
        x += rnd.choice((0, 1, 1)); y += 1
    im.save('epitaph_tomb')


# ---------------------------------------------------------------- пляж на высоком дофамине (спека, 10)

def _mix(a, b, t):
    a, b = C(a), C(b)
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3)) + (255,)


def _palm(im, rnd, bx, by, height, lean, size):
    """Пальма: изогнутый ствол, крона из дуг со свисающими листьями. (bx, by) — низ ствола."""
    bark, bark_l, bark_d = C('#3F3238'), C('#544044'), C('#2F2630')
    x = bx
    for i in range(height + 1):
        t = i / height
        x = int(round(bx + lean * t * t))
        y = by - i
        wd = 4 if t < 0.12 else 3 if t < 0.6 else 2
        for d in range(wd):
            im.set(x + d, y, bark_l if d == 0 else bark)
        if i % 5 == 0:
            for d in range(wd):
                im.set(x + d, y, bark_d)
    cx, cy = x + 1, by - height
    # дальние листья темнее, ближние светлее
    fronds = [(-0.75, 1.0, 0), (0.75, 1.0, 0), (-0.3, 0.8, 0), (0.35, 0.8, 0),
              (-1.0, 0.75, 1), (1.0, 0.75, 1), (-0.6, 0.45, 2), (0.6, 0.45, 2)]
    tones = [('#1B4A42', '#163C38'), ('#23604C', '#1B4A42'), ('#2F7A56', '#23604C')]
    for dx, up, tone in fronds:
        c, c2 = C(tones[tone][0]), C(tones[tone][1])
        n = size
        for i in range(n):
            t = i / (n - 1)
            px = int(round(cx + dx * size * t))
            py = int(round(cy - up * size * 0.62 * t + size * 0.95 * t * t))
            im.set(px, py, c); im.set(px, py + 1, c)
            leaf = int(round((1 - abs(t - 0.45) * 1.5) * size * 0.24))
            for k in range(2, 2 + max(0, leaf)):
                if i % 2 == 0 or k < 3:
                    im.set(px + (1 if dx > 0 else -1) * (k // 3), py + k, c2)
    for ox, oy in ((-2, 1), (1, 2)):
        im.rect(cx + ox, cy + oy, cx + ox + 1, cy + oy + 1, bark_d)


def gen_beach():
    rnd = random.Random(42)     # свой генератор: остальная графика не меняется
    bayer = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

    # небо: сверху тёмное (там HUD), к горизонту светлеет; переходы — шахматкой
    stops = [(0.0, '#1D2358'), (0.18, '#24397A'), (0.42, '#2F62A6'), (0.68, '#4A92C4'), (0.88, '#7CBFD2'), (1.0, '#F0C9A4')]
    ramp = []
    for i in range(20):
        t = i / 19
        for (t0, a), (t1, b) in zip(stops, stops[1:]):
            if t0 <= t <= t1:
                ramp.append(_mix(a, b, (t - t0) / (t1 - t0))); break
    sky = Img(16, 160)
    horizon = 160 - 50
    for y in range(160):
        if y >= horizon:    # под горизонтом сразу цвет воды: пока море проступает, небо сквозь него не просвечивает
            sky.rect(0, y, 15, y, C('#1C3F6E'))
            continue
        f = min(1.0, y / horizon) * (len(ramp) - 1)
        for x in range(16):
            i = int(f) + (1 if (f - int(f)) * 16 > bayer[y % 4][x % 4] + 0.5 else 0)
            sky.set(x, y, ramp[min(i, len(ramp) - 1)])
    sky.save('tile_beach_sky')

    # море: полосы от горизонта к берегу, у каждой свой параллакс (World.Beach)
    # вода тёмная и почти без бликов: на её фоне идёт игра, задачи и персонаж должны быть ярче всего
    bands = [(6, '#1F4778', '#1B3F6D', '#3A6A9C', 7, (2, 4)), (8, '#1A3D6B', '#173661', '#2D5A8A', 6, (3, 6)),
             (10, '#16345E', '#132D54', '#254E7C', 5, (5, 9)), (22, '#132C52', '#102648', '#1F446F', 6, (7, 13))]
    for n, (h, base, dark, light, cnt, ln) in enumerate(bands):
        im = Img(128, h, C(base))
        for c, k in ((dark, cnt * 2), (light, cnt)):
            for _ in range(k):
                x, y, l = rnd.randrange(128), rnd.randrange(h), rnd.randint(*ln)
                for i in range(l):
                    im.set((x + i) % 128, y, C(c))
        im.save(f'tile_beach_sea{n}')

    # дальний берег: узкий и приглушённый, чтобы кромка не совпадала с верхом блоков
    shore = [0, 0, 1, 1, 2, 2, 2, 1, 1, 0, 0, 0, 1, 2, 2, 1]
    sand = Img(128, 8)
    for x in range(128):
        e = shore[(x // 4) % 16]
        for y in range(e, 8):
            sand.set(x, y, C('#4A4048') if y < e + 2 else C('#75593F'))
    for _ in range(46):
        sand.set(rnd.randrange(128), rnd.randrange(5, 8), C(rnd.choice(['#664C36', '#86694B'])))
    sand.save('tile_beach_sand')
    foam = Img(128, 4)
    for x in range(128):
        e = shore[(x // 4) % 16]
        foam.set(x, e, C('#6F93AE'))
        if rnd.random() < 0.6:
            foam.set(x, e + 1, C('#4A6C8C'))
    foam.save('tile_beach_foam')

    palms = Img(384, 104)
    _palm(palms, rnd, 40, 103, 72, 16, 26)
    _palm(palms, rnd, 58, 103, 50, -9, 21)
    _palm(palms, rnd, 236, 103, 62, -18, 24)
    palms.save('tile_beach_palms')

    clouds = Img(256, 30)
    for cx, cy, s in ((40, 18, 1.0), (128, 9, 0.6), (200, 20, 0.85)):
        for ox, oy, r in ((-14, 3, 5), (-6, 0, 7), (4, -2, 8), (13, 2, 6)):
            r = r * s
            for y in range(30):
                for x in range(256):
                    if (x - cx - ox * s) ** 2 + ((y - cy - oy * s) * 1.5) ** 2 <= r * r and y <= cy + 4 * s:
                        clouds.set(x, y, C('#BFD9E8', 150) if y > cy + 1 else C('#E6F2F4', 170))
    clouds.save('tile_beach_clouds')

    sun = Img(26, 26)
    for y in range(26):
        for x in range(26):
            d = ((x - 12.5) ** 2 + (y - 12.5) ** 2) ** 0.5
            if d <= 9.6:
                sun.set(x, y, C('#FFE9A8') if d < 7.5 else C('#FFD27A'))
            elif d <= 12.6 and (x + y) % 2 == 0:
                sun.set(x, y, C('#FFD9A0', 110))
    sun.save('beach_sun')
    for f in range(2):      # солнечная дорожка, два кадра мерцания
        gl = Img(30, 34)
        for y in range(0, 34, 2):
            hw = 3 + y * 0.32
            for _ in range(2):
                l = rnd.randint(2, 5)
                x = int(15 + rnd.uniform(-hw, hw) - l / 2)
                gl.rect(x, y, x + l - 1, y, C('#E8B878', 110))
        gl.save(f'beach_glint{f}')

    for f, rows in enumerate((['XX.....XX', '..XX.XX..', '....X....'], ['....X....', '..XX.XX..', 'XX.....XX'])):
        g = Img(9, 3)
        for y, r in enumerate(rows):
            for x, ch in enumerate(r):
                if ch == 'X':
                    g.set(x, y, C('#EEF4F6'))
        g.save(f'beach_gull{f}')


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(OUT_ICON, exist_ok=True)
    gen_characters()
    gen_people()
    gen_blocks()
    gen_env()
    gen_beach()
    gen_ui()
    gen_record_tomb()
    gen_icon()
    gen_daily()
    gen_epitaph_tomb()
    print('art done:', len([f for f in os.listdir(OUT) if f.endswith('.png')]), 'sprites')
