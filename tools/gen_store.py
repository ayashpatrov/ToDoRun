"""Графика для страницы Google Play: store/icon_512.png и баннеры store/feature_{ru,en}.png (1024x500).
Берёт спрайты из gen_art.py, внешних библиотек не нужно."""
import os
import struct
import zlib
from gen_art import Img, C, compose, ROOT, OUT_ICON

STORE = os.path.join(ROOT, 'store')

FONT = {
    'E': '11111 10000 10000 11110 10000 10000 11111', 'V': '10001 10001 10001 10001 10001 01010 00100',
    'R': '11110 10001 10001 11110 10100 10010 10001', 'L': '10000 10000 10000 10000 10000 10000 11111',
    'A': '01110 10001 10001 11111 10001 10001 10001', 'S': '01111 10000 10000 01110 00001 00001 11110',
    'T': '11111 00100 00100 00100 00100 00100 00100', 'I': '11111 00100 00100 00100 00100 00100 11111',
    'N': '10001 11001 10101 10101 10011 10001 10001', 'G': '01111 10000 10000 10011 10001 10001 01111',
    'P': '11110 10001 10001 11110 10000 10000 10000',
    'Б': '11111 10000 10000 11110 10001 10001 11110', 'Е': '11111 10000 10000 11110 10000 10000 11111',
    'С': '01111 10000 10000 10000 10000 10000 01111', 'К': '10001 10010 10100 11000 10100 10010 10001',
    'О': '01110 10001 10001 10001 10001 10001 01110', 'Н': '10001 10001 10001 11111 10001 10001 10001',
    'Ч': '10001 10001 10001 01111 00001 00001 00001', 'Ы': '10001 10001 10001 11101 10011 10011 11101',
    'Й': '01010 00100 10001 10011 10101 11001 10001', 'П': '11111 10001 10001 10001 10001 10001 10001',
    'Р': '11110 10001 10001 11110 10000 10000 10000', 'И': '10001 10001 10011 10101 11001 10001 10001',
    'Т': '11111 00100 00100 00100 00100 00100 00100',
}


def text(im, x, y, s, k, c):
    for ch in s:
        for j, row in enumerate(FONT[ch].split()):
            for i, b in enumerate(row):
                if b == '1':
                    im.rect(x + i * k, y + j * k, x + i * k + k - 1, y + j * k + k - 1, c)
        x += 6 * k


def save_rgb(im, name):
    """PNG без альфа-канала: Google Play требует такой для баннера."""
    raw = b''.join(b'\0' + bytes(v for px in row for v in px[:3]) for row in im.p)

    def chunk(t, d):
        return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d) & 0xffffffff)
    with open(os.path.join(STORE, name), 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', im.w, im.h, 8, 2, 0, 0, 0))
                + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


def feature(name, l1, l2):
    W, H, FLOOR = 256, 125, 111
    im = Img(W, H, C('#000000'))
    # стена-потолок
    im.rect(0, 0, W - 1, 21, C('#6E6E72'))
    for row in range(4):
        y = row * 6
        for x in range(W):
            im.set(x, y + 3, C('#56565A'))
        for x in range((row % 2) * 10 + 4, W, 20):
            for yy in range(max(0, y - 2), y + 3):
                im.set(x, yy, C('#56565A'))
    im.rect(0, 21, W - 1, 22, C('#3A3A3E'))
    # пол
    im.rect(0, FLOOR, W - 1, H - 1, C('#1E1830'))
    im.rect(0, FLOOR, W - 1, FLOOR, C('#8E6CFF'))
    for i, l in enumerate((l1, l2)):
        x = (W - (len(l) * 6 - 1) * 3) // 2
        text(im, x + 1, 31 + i * 26, l, 3, C('#8A3A5C'))
        text(im, x, 30 + i * 26, l, 3, C('#EDE6D6'))

    def task(x, w, done):
        y0, y1 = FLOOR - 16, FLOOR - 1
        im.rect(x, y0, x + w - 1, y1, C('#EDE6D6'))
        im.frame(x, y0, x + w - 1, y1, C('#8C8475'))
        cx = x + w // 2 - 4
        im.rect(cx, y0 + 4, cx + 7, y0 + 11, C('#FFFFFF'))
        im.frame(cx, y0 + 4, cx + 7, y0 + 11, C('#3A3A44'))
        if done:
            for a, b in [(2, 4), (3, 5), (4, 4), (5, 3), (6, 2), (3, 4), (4, 3)]:
                im.set(cx + a, y0 + 4 + b, C('#1FA34A'))
    task(14, 16, True)
    task(74, 32, False)
    task(150, 48, False)
    task(222, 64, False)
    guy = compose('jump', 'office')
    for y in range(16):
        for x in range(16):
            c = guy.get(x, y)
            if c[3]:
                im.set(48 + x, 80 + y, c)
    save_rgb(im.scaled(4), name)


if __name__ == '__main__':
    os.makedirs(STORE, exist_ok=True)
    feature('feature_ru.png', 'БЕСКОНЕЧНЫЙ', 'СПРИНТ')
    feature('feature_en.png', 'EVERLASTING', 'SPRINT')
    # иконка: увеличиваем игровую 256x256 вдвое
    import gen_art
    small = {}
    orig = Img.save
    Img.save = lambda self, name, folder=None: small.setdefault(name, self)
    gen_art.gen_icon()
    Img.save = orig
    small['icon_app'].scaled(2).save('icon_512', STORE)
    print('store art done')
