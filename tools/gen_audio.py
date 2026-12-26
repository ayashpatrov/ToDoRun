"""
Генератор 8-битного звука ToDoRun: эффекты и 2 трека по 3 слоя (стема).
Без внешних зависимостей. Запуск: python tools/gen_audio.py
Результат: ToDoRun/Assets/Resources/Audio/*.wav
"""
import os
import math
import random
import wave
from array import array

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
OUT = os.path.join(ROOT, 'ToDoRun', 'Assets', 'Resources', 'Audio')
SR = 22050


def save(name, buf, peak=0.8):
    m = max(1e-6, max(abs(x) for x in buf))
    k = peak / m if m > peak else 1.0
    data = array('h', (int(max(-1.0, min(1.0, x * k)) * 32767) for x in buf))
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def buf(seconds):
    return array('f', [0.0]) * int(seconds * SR)


def note_freq(n):
    """n — MIDI-номер."""
    return 440.0 * 2 ** ((n - 69) / 12.0)


def osc(kind, phase, duty=0.5):
    p = phase % 1.0
    if kind == 'sq':
        return 1.0 if p < duty else -1.0
    if kind == 'tri':
        return 4.0 * abs(p - 0.5) - 1.0
    if kind == 'saw':
        return 2.0 * p - 1.0
    return math.sin(2 * math.pi * p)


def tone(b, start, dur, f0, f1=None, kind='sq', vol=0.3, duty=0.5, attack=0.004, release=0.05, vib=0.0):
    """Нота с линейным свипом частоты f0->f1 и огибающей."""
    if f1 is None:
        f1 = f0
    i0 = int(start * SR)
    n = int(dur * SR)
    ph = 0.0
    for i in range(n):
        j = i0 + i
        if j >= len(b):
            break
        t = i / SR
        k = i / max(1, n - 1)
        f = f0 + (f1 - f0) * k
        if vib:
            f *= 1.0 + vib * math.sin(2 * math.pi * 6 * t)
        ph += f / SR
        env = 1.0
        if t < attack:
            env = t / attack
        rem = dur - t
        if rem < release:
            env *= max(0.0, rem / release)
        b[j] += osc(kind, ph, duty) * vol * env


def noise(b, start, dur, vol=0.3, rate=8000, decay=8.0, rate_end=None):
    i0 = int(start * SR)
    n = int(dur * SR)
    val = 0.0
    acc = 0.0
    for i in range(n):
        j = i0 + i
        if j >= len(b):
            break
        t = i / SR
        r = rate if rate_end is None else rate + (rate_end - rate) * (i / n)
        acc += r / SR
        if acc >= 1.0:
            acc -= 1.0
            val = random.uniform(-1, 1)
        b[j] += val * vol * math.exp(-decay * t)


# ---------------------------------------------------------------- эффекты

def gen_sfx():
    random.seed(1)
    b = buf(0.16); tone(b, 0, 0.15, 300, 760, 'sq', 0.5, 0.5, release=0.06); save('jump', b)

    b = buf(0.32)
    tone(b, 0, 0.07, 988, None, 'sq', 0.4, 0.25)
    tone(b, 0.07, 0.24, 1319, None, 'sq', 0.4, 0.25, release=0.2)
    save('coin', b)

    b = buf(0.07)
    tone(b, 0, 0.03, 1568, None, 'sq', 0.35, 0.25, release=0.01)
    tone(b, 0.03, 0.04, 2093, None, 'sq', 0.35, 0.25, release=0.02)
    save('tick', b)

    b = buf(0.35)
    noise(b, 0, 0.3, 0.6, 6000, 9, rate_end=1500)
    tone(b, 0, 0.25, 160, 50, 'sq', 0.35, 0.5, release=0.1)
    save('fail', b)

    b = buf(0.5)
    for k in range(10):
        noise(b, k * 0.045, 0.06, 0.35 * random.uniform(0.6, 1.0), random.uniform(500, 900), 20)
    tone(b, 0, 0.48, 55, 45, 'sq', 0.18, 0.5, release=0.15)
    save('grind', b)

    b = buf(0.8)
    for k in range(7):
        noise(b, k * 0.04, 0.05, 0.25, 500 + k * 120, 22)
    for i, n in enumerate([60, 64, 67, 72]):
        tone(b, 0.3 + i * 0.07, 0.4 - i * 0.05, note_freq(n), None, 'sq', 0.25, 0.25, release=0.15)
    save('raise', b)

    b = buf(0.7)
    tone(b, 0, 0.6, 110, 28, 'sq', 0.6, 0.5, release=0.3)
    noise(b, 0, 0.3, 0.7, 3000, 10, rate_end=400)
    save('boom', b)

    b = buf(1.5)
    seq = [79, 76, 72, 67, 64, 60]
    for i, n in enumerate(seq):
        tone(b, i * 0.11, 0.1, note_freq(n), None, 'sq', 0.3, 0.25, release=0.03)
    t0 = len(seq) * 0.11 + 0.05
    for n in (60, 64, 67):
        tone(b, t0, 0.6, note_freq(n), None, 'sq', 0.2, 0.25, release=0.4, vib=0.01)
    tone(b, t0 + 0.6, 0.3, note_freq(55), note_freq(53), 'tri', 0.35, release=0.2)
    save('gameover', b)

    b = buf(0.06); tone(b, 0, 0.05, 1760, None, 'sq', 0.3, 0.5, release=0.01); save('beep', b)
    b = buf(0.03); tone(b, 0, 0.025, 880, None, 'sq', 0.3, 0.5, release=0.01); save('click', b)


# ---------------------------------------------------------------- музыка

def chord_notes(root, minor=True):
    return [root, root + (3 if minor else 4), root + 7]


def gen_track(idx, bpm, bars, progA, progB, scale, seed):
    random.seed(seed)
    beat = 60.0 / bpm
    bar = beat * 4
    total = bar * bars
    l1, l2, l3 = buf(total), buf(total), buf(total)

    # гармония по тактам: A A B A
    prog = []
    for sec in range(bars // 4):
        p = progB if (sec % 4) == 2 else progA
        prog.append(p[0]); prog.append(p[1]); prog.append(p[2]); prog.append(p[3])

    # мотивы мелодии: ритмы в долях
    rhythms = [[1, 0.5, 0.5, 1, 1], [0.5] * 8, [1.5, 0.5, 1, 1], [2, 1, 1], [0.5, 0.5, 1, 0.5, 0.5, 1]]

    def melody_bar(root, minor, rng):
        rh = rng.choice(rhythms)
        notes = []
        ch = chord_notes(root + 12, minor)
        cur = rng.choice(ch)
        for i, d in enumerate(rh):
            if i == 0:
                cur = rng.choice(ch)
            else:
                step = rng.choice([-2, -1, 1, 2, 0, 3, -3])
                cand = cur + step
                # к ближайшей ступени лада
                cand = min(scale_notes, key=lambda s: abs(s - cand))
                cur = cand
            notes.append((d, cur))
        return notes

    scale_notes = [n + o for o in (48, 60, 72) for n in scale]
    rng = random.Random(seed + 1)
    motifs = {}

    for b_i in range(bars):
        root, minor = prog[b_i]
        t0 = b_i * bar
        # ---- слой 1: бас + хэт
        pattern = [0, 0, 12, 0, 7, 0, 12, 7]
        for k, off in enumerate(pattern):
            n = root - 12 + off
            tone(l1, t0 + k * beat / 2, beat / 2 * 0.9, note_freq(n), None, 'tri', 0.45, release=0.04)
        for k in range(8):
            if k % 2 == 1:
                noise(l1, t0 + k * beat / 2, 0.04, 0.10, 9000, 60)
        # ---- слой 2: мелодия + малый барабан
        key = (b_i % 8, root)
        if b_i % 16 >= 8 and ((b_i - 8) % 8, root) in motifs:
            mel = motifs[((b_i - 8) % 8, root)]
        else:
            mel = melody_bar(root, minor, rng)
            motifs[key] = mel
        t = t0
        for d, n in mel:
            dur = d * beat
            tone(l2, t, dur * 0.85, note_freq(n), None, 'sq', 0.22, 0.25, release=0.05, vib=0.004)
            t += dur
        for k in (1, 3):
            noise(l2, t0 + k * beat, 0.12, 0.22, 5000, 18)
        # ---- слой 3: тревожное арпеджио 16-ми + бочка + педаль
        ch = chord_notes(root + 24, minor) + [root + 24 + 12]
        for k in range(16):
            n = ch[k % len(ch)] if (k // 4) % 2 == 0 else ch[(len(ch) - 1 - k) % len(ch)]
            tone(l3, t0 + k * beat / 4, beat / 4 * 0.8, note_freq(n), None, 'sq', 0.10, 0.125, release=0.02)
        for k in range(4):
            tone(l3, t0 + k * beat, 0.12, 150, 40, 'sin', 0.55, release=0.06)
        for k in range(16):
            noise(l3, t0 + k * beat / 4, 0.02, 0.05, 11000, 120)
        tone(l3, t0, bar, note_freq(root + 36 + 1), None, 'sq', 0.025, 0.5, attack=0.3, release=0.3, vib=0.02)

    save(f'music{idx}_l1', l1, 0.7)
    save(f'music{idx}_l2', l2, 0.7)
    save(f'music{idx}_l3', l3, 0.7)


def gen_music():
    A, F, E, D, C_, G = 57, 53, 52, 50, 48, 55
    # трек 1 «Квартальный отчёт»: ля минор, гармонический (соль-диез)
    gen_track(1, 112, 32,
              [(A, True), (A, True), (F, False), (E, False)],
              [(D, True), (A, True), (F, False), (E, False)],
              [9, 11, 0, 2, 4, 5, 8], seed=11)
    # трек 2 «Дедлайн»: ре минор, быстрее
    Bb, Gm, A2, C2 = 58, 55, 57, 60
    gen_track(2, 128, 40,
              [(D + 12, True), (Bb - 12, False), (Gm - 12, True), (A2 - 12, False)],
              [(D + 12, True), (C2 - 12, False), (Bb - 12, False), (A2 - 12, False)],
              [2, 4, 5, 7, 9, 10, 1], seed=23)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    gen_sfx()
    gen_music()
    print('audio done:', sorted(f for f in os.listdir(OUT) if f.endswith('.wav')))
