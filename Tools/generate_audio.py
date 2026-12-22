# -*- coding: utf-8 -*-
"""v2.1 程序合成音频：27 个音效 + 8 首季节昼夜 BGM（纯 Python 合成 16-bit 单声道 WAV）。
运行：python Tools/generate_audio.py
输出：Assets/Resources/Audio/*.wav（AudioService 用 Resources.Load<AudioClip>("Audio/" + name) 读取）
"""
import os, math, random, struct, wave

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio")
os.makedirs(OUT, exist_ok=True)

SFX_SR = 22050
BGM_SR = 16000


def save_wav(name, samples, sr):
    peak = max(1e-6, max(abs(x) for x in samples))
    scale = min(1.0, 0.86 / peak)
    data = bytearray()
    for x in samples:
        v = int(max(-1.0, min(1.0, x * scale)) * 32767)
        data += struct.pack('<h', v)
    path = os.path.join(OUT, name + ".wav")
    w = wave.open(path, 'wb')
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(sr)
    w.writeframes(bytes(data))
    w.close()


def buf(dur, sr):
    return [0.0] * int(dur * sr)


def add_tone(out, sr, start, dur, f0, f1=None, amp=0.5, wtype='sine', attack=0.004, decay=None):
    n = int(dur * sr)
    i0 = int(start * sr)
    if n <= 0:
        return
    if f1 is None:
        f1 = f0
    if decay is None:
        decay = dur * 0.6
    ph = 0.0
    for i in range(n):
        t = i / sr
        k = i / n
        f = f0 + (f1 - f0) * k
        ph += 2.0 * math.pi * f / sr
        if wtype == 'sine':
            s = math.sin(ph)
        elif wtype == 'square':
            s = 1.0 if math.sin(ph) >= 0 else -1.0
        elif wtype == 'tri':
            s = (2.0 / math.pi) * math.asin(math.sin(ph))
        else:
            s = 2.0 * ((ph / (2.0 * math.pi)) % 1.0) - 1.0
        env = min(1.0, t / attack) if attack > 0 else 1.0
        env *= math.exp(-t / decay)
        tail = dur - t
        if tail < 0.012:
            env *= max(0.0, tail / 0.012)
        idx = i0 + i
        if 0 <= idx < len(out):
            out[idx] += s * amp * env


def add_noise(out, sr, start, dur, amp=0.4, lp=0.5, decay=None, attack=0.002, seed=1):
    rng = random.Random(seed)
    n = int(dur * sr)
    i0 = int(start * sr)
    if n <= 0:
        return
    if decay is None:
        decay = dur * 0.5
    y = 0.0
    a = max(0.001, min(1.0, lp))
    for i in range(n):
        t = i / sr
        x = rng.uniform(-1.0, 1.0)
        y += a * (x - y)
        env = min(1.0, t / attack) if attack > 0 else 1.0
        env *= math.exp(-t / decay)
        tail = dur - t
        if tail < 0.012:
            env *= max(0.0, tail / 0.012)
        idx = i0 + i
        if 0 <= idx < len(out):
            out[idx] += y * amp * env * 1.6


def add_notes(out, sr, seq, amp=0.35, wtype='tri', decay=0.1, attack=0.004):
    """seq: [(start, dur, freq), ...]"""
    for st, dur, f in seq:
        add_tone(out, sr, st, dur, f, f, amp, wtype, attack=attack, decay=decay)


def edge_fade(o, sr, ms=8.0):
    n = min(len(o) // 4, int(sr * ms / 1000.0))
    for i in range(n):
        k = i / n
        o[i] *= k
        o[len(o) - 1 - i] *= k


# ============================================================ 音效
def sfx_click():
    o = buf(0.08, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.07, 880, 660, 0.5, 'tri', decay=0.022)
    return o


def sfx_swing():
    o = buf(0.24, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.2, 0.5, 0.22, decay=0.06, seed=11)
    add_tone(o, SFX_SR, 0.01, 0.18, 320, 140, 0.14, 'sine', decay=0.07)
    return o


def sfx_chop():
    o = buf(0.2, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.09, 0.7, 0.35, decay=0.03, seed=12)
    add_tone(o, SFX_SR, 0, 0.18, 180, 70, 0.75, 'sine', decay=0.05)
    add_tone(o, SFX_SR, 0, 0.06, 560, 280, 0.2, 'tri', decay=0.02)
    return o


def sfx_pick():
    o = buf(0.16, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.14, 1500, 1420, 0.34, 'sine', decay=0.028)
    add_tone(o, SFX_SR, 0, 0.1, 2300, 2200, 0.2, 'sine', decay=0.018)
    add_noise(o, SFX_SR, 0, 0.04, 0.22, 0.8, decay=0.012, seed=13)
    add_tone(o, SFX_SR, 0, 0.14, 240, 140, 0.35, 'sine', decay=0.04)
    return o


def sfx_hoe():
    o = buf(0.2, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.15, 0.6, 0.18, decay=0.055, seed=14)
    add_tone(o, SFX_SR, 0, 0.16, 150, 80, 0.65, 'sine', decay=0.05)
    return o


def sfx_water():
    o = buf(0.4, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.32, 0.34, 0.55, decay=0.09, seed=15)
    add_tone(o, SFX_SR, 0.02, 0.12, 520, 780, 0.2, 'sine', decay=0.04)
    add_tone(o, SFX_SR, 0.1, 0.12, 700, 940, 0.14, 'sine', decay=0.04)
    add_tone(o, SFX_SR, 0.2, 0.14, 420, 560, 0.1, 'sine', decay=0.05)
    return o


def sfx_plant():
    o = buf(0.15, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.13, 420, 780, 0.45, 'sine', decay=0.04)
    add_noise(o, SFX_SR, 0, 0.05, 0.25, 0.3, decay=0.018, seed=16)
    return o


def sfx_harvest():
    o = buf(0.24, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.12, 520, 560, 0.42, 'tri', decay=0.05)
    add_tone(o, SFX_SR, 0.07, 0.15, 780, 900, 0.4, 'tri', decay=0.07)
    return o


def sfx_pickup():
    o = buf(0.32, SFX_SR)
    add_notes(o, SFX_SR, [(0, 0.1, 660), (0.06, 0.1, 880), (0.12, 0.14, 1320)], 0.38, 'tri', decay=0.055)
    return o


def sfx_coin():
    o = buf(0.32, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.1, 988, 988, 0.42, 'tri', decay=0.045)
    add_tone(o, SFX_SR, 0.07, 0.22, 1319, 1319, 0.45, 'tri', decay=0.1)
    return o


def sfx_buy():
    o = buf(0.28, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.1, 784, 784, 0.4, 'tri', decay=0.045)
    add_tone(o, SFX_SR, 0.07, 0.18, 1046, 1046, 0.42, 'tri', decay=0.09)
    return o


def sfx_eat():
    o = buf(0.26, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.07, 0.5, 0.25, decay=0.025, seed=17)
    add_noise(o, SFX_SR, 0.09, 0.08, 0.45, 0.22, decay=0.028, seed=18)
    add_tone(o, SFX_SR, 0, 0.2, 190, 120, 0.22, 'sine', decay=0.07)
    return o


def sfx_gift():
    o = buf(0.5, SFX_SR)
    add_notes(o, SFX_SR, [(0, 0.14, 523.25), (0.075, 0.14, 659.25), (0.15, 0.14, 783.99), (0.225, 0.22, 1046.5)], 0.34, 'tri', decay=0.12)
    return o


def sfx_talk():
    o = buf(0.11, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.06, 440, 560, 0.4, 'tri', decay=0.03)
    add_tone(o, SFX_SR, 0.035, 0.06, 620, 700, 0.16, 'sine', decay=0.025)
    return o


def sfx_door():
    o = buf(0.36, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.26, 190, 110, 0.22, 'saw', attack=0.03, decay=0.11)
    add_noise(o, SFX_SR, 0, 0.2, 0.32, 0.14, attack=0.02, decay=0.08, seed=19)
    add_tone(o, SFX_SR, 0.24, 0.1, 95, 70, 0.55, 'sine', decay=0.045)
    return o


def sfx_error():
    o = buf(0.26, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.11, 240, 165, 0.28, 'square', decay=0.08)
    add_tone(o, SFX_SR, 0.1, 0.13, 180, 130, 0.24, 'square', decay=0.08)
    return o


def sfx_craft():
    o = buf(0.28, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.05, 0.5, 0.6, decay=0.016, seed=20)
    add_tone(o, SFX_SR, 0, 0.12, 1800, 1600, 0.24, 'sine', decay=0.04)
    add_tone(o, SFX_SR, 0, 0.18, 150, 90, 0.55, 'sine', decay=0.045)
    add_noise(o, SFX_SR, 0.1, 0.05, 0.4, 0.6, decay=0.016, seed=21)
    add_tone(o, SFX_SR, 0.1, 0.12, 1500, 1400, 0.2, 'sine', decay=0.04)
    return o


def sfx_cook():
    o = buf(0.6, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.55, 0.26, 0.75, attack=0.06, decay=0.26, seed=22)
    add_tone(o, SFX_SR, 0.3, 0.25, 1244.5, 1244.5, 0.34, 'sine', decay=0.1)
    add_tone(o, SFX_SR, 0.3, 0.2, 1864.7, 1864.7, 0.14, 'sine', decay=0.08)
    return o


def sfx_splash():
    o = buf(0.45, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.34, 0.5, 0.4, decay=0.085, seed=23)
    add_tone(o, SFX_SR, 0.02, 0.14, 360, 680, 0.22, 'sine', decay=0.05)
    add_tone(o, SFX_SR, 0.14, 0.16, 560, 300, 0.16, 'sine', decay=0.06)
    return o


def sfx_fish_catch():
    o = buf(0.62, SFX_SR)
    add_notes(o, SFX_SR, [(0, 0.14, 659.25), (0.075, 0.14, 880), (0.15, 0.14, 1108.7), (0.225, 0.22, 1318.5)], 0.34, 'tri', decay=0.11)
    add_tone(o, SFX_SR, 0.3, 0.22, 2637, 2637, 0.1, 'sine', decay=0.09)
    return o


def sfx_fish_fail():
    o = buf(0.4, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.16, 440, 370, 0.32, 'tri', decay=0.1)
    add_tone(o, SFX_SR, 0.14, 0.2, 330, 230, 0.28, 'tri', decay=0.1)
    return o


def sfx_hit():
    o = buf(0.18, SFX_SR)
    add_noise(o, SFX_SR, 0, 0.08, 0.7, 0.5, decay=0.03, seed=24)
    add_tone(o, SFX_SR, 0, 0.16, 200, 70, 0.75, 'sine', decay=0.05)
    add_tone(o, SFX_SR, 0, 0.06, 900, 400, 0.15, 'tri', decay=0.02)
    return o


def sfx_win():
    o = buf(0.9, SFX_SR)
    add_notes(o, SFX_SR, [(0, 0.16, 523.25), (0.11, 0.16, 659.25), (0.22, 0.16, 783.99), (0.33, 0.42, 1046.5)], 0.34, 'tri', decay=0.16)
    for f in (523.25, 659.25, 783.99):
        add_tone(o, SFX_SR, 0.33, 0.42, f, f, 0.13, 'sine', decay=0.24)
    return o


def sfx_lose():
    o = buf(0.9, SFX_SR)
    add_notes(o, SFX_SR, [(0, 0.22, 392), (0.2, 0.22, 329.63), (0.4, 0.4, 261.63)], 0.32, 'tri', decay=0.18)
    return o


def sfx_sleep():
    o = buf(1.0, SFX_SR)
    add_tone(o, SFX_SR, 0, 0.7, 392, 294, 0.26, 'sine', attack=0.12, decay=0.5)
    add_tone(o, SFX_SR, 0.15, 0.7, 261.63, 196, 0.2, 'sine', attack=0.15, decay=0.5)
    add_tone(o, SFX_SR, 0.3, 0.6, 523.25, 392, 0.1, 'sine', attack=0.15, decay=0.4)
    return o


def sfx_quest():
    o = buf(0.7, SFX_SR)
    add_notes(o, SFX_SR, [(0, 0.16, 587.33), (0.09, 0.16, 783.99), (0.18, 0.22, 987.77), (0.29, 0.3, 1174.7)], 0.32, 'tri', decay=0.13)
    return o


def sfx_fest():
    o = buf(0.9, SFX_SR)
    add_notes(o, SFX_SR, [(0, 0.14, 523.25), (0.07, 0.14, 659.25), (0.14, 0.14, 783.99), (0.21, 0.14, 1046.5), (0.28, 0.32, 1318.5)], 0.32, 'tri', decay=0.13)
    add_noise(o, SFX_SR, 0.3, 0.4, 0.06, 0.9, decay=0.16, seed=25)
    return o


# ============================================================ BGM
PENTA_MAJOR = [0, 2, 4, 7, 9]
PENTA_MINOR = [0, 3, 5, 7, 10]

SEASONS = {
    'spring': dict(root=261.63, scale=PENTA_MAJOR, day_beat=0.4, night_beat=0.62, seed=101, chords=[0, 3, 1, 4, 0, 3, 1, 0]),
    'summer': dict(root=293.66, scale=PENTA_MAJOR, day_beat=0.375, night_beat=0.6, seed=202, chords=[0, 4, 3, 1, 0, 4, 3, 0]),
    'autumn': dict(root=220.0, scale=PENTA_MINOR, day_beat=0.42, night_beat=0.66, seed=303, chords=[0, 3, 1, 4, 0, 2, 1, 0]),
    'winter': dict(root=196.0, scale=PENTA_MINOR, day_beat=0.46, night_beat=0.72, seed=404, chords=[0, 1, 3, 0, 4, 1, 3, 0]),
}


def penta_freq(root, scale, degree):
    deg = degree % 5
    octv = degree // 5
    return root * (2.0 ** (scale[deg] / 12.0)) * (2.0 ** octv)


def make_bgm(season, night):
    cfg = SEASONS[season]
    rng = random.Random(cfg['seed'] + (500 if night else 0))
    beat = cfg['night_beat'] if night else cfg['day_beat']
    bars = 8
    beats = bars * 4
    total = beats * beat + 0.25
    sr = BGM_SR
    out = buf(total, sr)
    root = cfg['root'] * (0.75 if night else 1.0)
    scale = cfg['scale']

    # 低音：每小节一个根音（低八度）
    for b in range(bars):
        deg = cfg['chords'][b]
        f = penta_freq(root * 0.5, scale, deg)
        st = b * 4 * beat
        add_tone(out, sr, st, beat * 3.4, f, f, 0.2 if not night else 0.17, 'sine', attack=0.03, decay=beat * 3.0)
        add_tone(out, sr, st, beat * 2.2, f * 2.0, f * 2.0, 0.05, 'tri', attack=0.05, decay=beat * 1.6)

    # 和声铺底：每小节主音 + 五度 + 高八度
    for b in range(bars):
        deg = cfg['chords'][b]
        st = b * 4 * beat
        dur = beat * 4.15
        base = penta_freq(root, scale, deg)
        for off, amp in ((0, 0.06), (3, 0.045), (5, 0.035)):
            f = penta_freq(root, scale, deg + off)
            add_tone(out, sr, st, dur, f, f, amp, 'sine', attack=min(0.45, beat * 1.1), decay=dur * 1.4)
            add_tone(out, sr, st, dur, f * 1.004, f * 1.004, amp * 0.5, 'sine', attack=min(0.5, beat * 1.2), decay=dur * 1.4)

    # 旋律
    t_beat = 0.0
    phrase_pos = 0
    while t_beat < beats - 0.5:
        bar = int(t_beat // 4)
        deg_base = cfg['chords'][bar % bars]
        if night:
            play = rng.random() < 0.46
            octave = rng.choice([5, 5, 6])
            amp = 0.19
            wtype = 'sine'
        else:
            play = rng.random() < 0.64
            octave = rng.choice([5, 6, 6])
            amp = 0.2
            wtype = 'tri'
        if play:
            deg = deg_base + octave + rng.choice([0, 0, 1, 2, -1, 2, 3])
            f = penta_freq(root, scale, deg)
            dur_b = rng.choice([0.5, 1.0, 1.0, 1.5, 2.0]) if night else rng.choice([0.5, 0.5, 1.0, 1.0, 1.5])
            dur = dur_b * beat
            st = t_beat * beat
            add_tone(out, sr, st, dur * 1.15, f, f, amp, wtype, attack=0.012 if not night else 0.03, decay=dur * (0.7 if not night else 1.0))
            if night:
                add_tone(out, sr, st, dur * 0.9, f * 2.0, f * 2.0, amp * 0.22, 'sine', decay=dur * 0.5)
            t_beat += dur_b
        else:
            t_beat += rng.choice([0.5, 1.0])

    # 白天的轻拨节奏 + 夜晚的远处风铃
    if not night:
        for b in range(beats):
            if b % 2 == 0:
                add_noise(out, sr, b * beat, 0.05, 0.035, 0.9, decay=0.02, seed=cfg['seed'] + b)
            if b % 4 == 3:
                f = penta_freq(root, scale, 6 + rng.choice([0, 2]))
                add_tone(out, sr, b * beat, beat * 0.8, f, f, 0.09, 'tri', decay=beat * 0.4)
    else:
        for b in range(0, beats, 4):
            f = penta_freq(root, scale, 10 + rng.choice([0, 2, 3]))
            add_tone(out, sr, (b + 2) * beat, beat * 1.6, f, f, 0.08, 'sine', decay=beat * 1.1)
            add_tone(out, sr, (b + 2) * beat, beat * 1.2, f * 2.0, f * 2.0, 0.025, 'sine', decay=beat * 0.7)

    edge_fade(out, sr, 10.0)
    return out


def main():
    sfx = {
        'sfx_click': sfx_click, 'sfx_swing': sfx_swing, 'sfx_chop': sfx_chop, 'sfx_pick': sfx_pick,
        'sfx_hoe': sfx_hoe, 'sfx_water': sfx_water, 'sfx_plant': sfx_plant, 'sfx_harvest': sfx_harvest,
        'sfx_pickup': sfx_pickup, 'sfx_coin': sfx_coin, 'sfx_buy': sfx_buy, 'sfx_eat': sfx_eat,
        'sfx_gift': sfx_gift, 'sfx_talk': sfx_talk, 'sfx_door': sfx_door, 'sfx_error': sfx_error,
        'sfx_craft': sfx_craft, 'sfx_cook': sfx_cook, 'sfx_splash': sfx_splash, 'sfx_fish_catch': sfx_fish_catch,
        'sfx_fish_fail': sfx_fish_fail, 'sfx_hit': sfx_hit, 'sfx_win': sfx_win, 'sfx_lose': sfx_lose,
        'sfx_sleep': sfx_sleep, 'sfx_quest': sfx_quest, 'sfx_fest': sfx_fest,
    }
    for name, fn in sfx.items():
        o = fn()
        edge_fade(o, SFX_SR, 4.0)
        save_wav(name, o, SFX_SR)
    for season in SEASONS:
        for night in (False, True):
            name = 'bgm_%s_%s' % (season, 'night' if night else 'day')
            save_wav(name, make_bgm(season, night), BGM_SR)
    print('audio ok:', len(sfx) + len(SEASONS) * 2, 'files ->', OUT)


if __name__ == '__main__':
    main()
