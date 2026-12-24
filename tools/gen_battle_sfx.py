"""Tạo tiếng tạm (_PH) cho trận cờ: 25 tiếng chiêu và 8 tiếng chung (bước chân, đánh, trúng, chí mạng, ngã, phong cấp, thắng, thua).
Mono, 44,1 kHz, 16 bit, tối đa 1 giây. Số ngẫu nhiên có hạt cố định nên chạy lại ra đúng file cũ.
Thay bằng tiếng thật: thả file cùng tên vào Assets/_Project/Audio/new/Sfx/Battle/ hoặc kéo clip khác vào ô Sound của chiêu.

Chạy:  python tools/gen_battle_sfx.py <thư mục ra>    (cần numpy)
"""
import os
import sys
import wave

import numpy as np

RATE = 44100
RNG = np.random.default_rng(7)


def t_of(seconds): return np.arange(int(RATE * seconds)) / RATE


def env(n, attack=0.01, release=0.2):
    """Bao âm: lên nhanh, xuống theo hàm mũ."""
    x = np.arange(n) / RATE
    up = np.minimum(1.0, x / max(attack, 1e-4))
    down = np.exp(-x / max(release, 1e-3))
    return up * down


def tone(freq, seconds, release=0.2, wave_kind="sine", attack=0.005):
    t = t_of(seconds)
    f = freq if np.isscalar(freq) else freq
    phase = 2 * np.pi * np.cumsum(np.broadcast_to(f, t.shape)) / RATE
    if wave_kind == "square": s = np.sign(np.sin(phase))
    elif wave_kind == "tri": s = 2 / np.pi * np.arcsin(np.sin(phase))
    else: s = np.sin(phase)
    return s * env(len(t), attack, release)


def sweep(f0, f1, seconds, release=0.2, wave_kind="sine"):
    t = t_of(seconds)
    return tone(np.linspace(f0, f1, len(t)), seconds, release, wave_kind)


def noise(seconds, release=0.1, low=0.0):
    n = len(t_of(seconds))
    s = RNG.uniform(-1, 1, n)
    if low > 0:  # lọc thấp đơn giản cho tiếng gió, tiếng bịch
        a = low
        for i in range(1, n): s[i] = s[i - 1] + a * (s[i] - s[i - 1])
        s /= max(np.abs(s).max(), 1e-6)
    return s * env(n, 0.003, release)


def whoosh(seconds=0.35, rising=True):
    n = len(t_of(seconds))
    s = noise(seconds, 10, 0.25)
    shape = np.sin(np.linspace(0, np.pi, n)) ** 2
    return s * shape * (np.linspace(0.6, 1, n) if rising else np.linspace(1, 0.6, n))


def thump(freq=70, seconds=0.3, release=0.09):
    return sweep(freq * 2.2, freq, seconds, release) + 0.3 * noise(seconds, 0.03, 0.2)


def mix(*parts, gain=0.8):
    n = max(len(p[1]) + int(RATE * p[0]) for p in parts)
    out = np.zeros(n)
    for delay, sound in parts:
        start = int(RATE * delay)
        out[start:start + len(sound)] += sound
    peak = np.abs(out).max()
    return out / peak * gain if peak > 0 else out


def chime(notes, step=0.09, seconds=0.35, release=0.18, wave_kind="sine"):
    return mix(*[(i * step, tone(f, seconds, release, wave_kind)) for i, f in enumerate(notes)])


C5, E5, G5, C6, E6, G6 = 523, 659, 784, 1047, 1319, 1568
A3, A4, A5 = 220, 440, 880

SKILLS = {
    "Rally": lambda: chime([C5, E5, G5], 0.08),
    "Fortress": lambda: mix((0, thump(90, 0.35)), (0.05, tone(330, 0.5, 0.25, "tri"))),
    "StepBack": lambda: whoosh(0.3, False),
    "Command": lambda: mix((0, tone(A5, 0.1, 0.05, "square")), (0.14, tone(A5, 0.1, 0.05, "square")), (0.28, tone(E6, 0.2, 0.1, "square")), gain=0.6),
    "Pierce": lambda: mix((0, sweep(1800, 500, 0.18, 0.06, "square")), (0, noise(0.12, 0.04)), gain=0.6),
    "Momentum": lambda: mix((0, sweep(200, 600, 0.4, 0.3, "tri")), (0.1, whoosh(0.3))),
    "DoubleDash": lambda: mix((0, whoosh(0.22)), (0.24, whoosh(0.22))),
    "BladeStorm": lambda: mix((0, whoosh(0.4)), (0.15, whoosh(0.4)), (0.3, whoosh(0.4)), (0, sweep(1500, 700, 0.6, 0.3, "square") * 0.3)),
    "Shelter": lambda: mix((0, tone(262, 0.6, 0.3, "tri")), (0.05, tone(392, 0.6, 0.3, "tri"))),
    "Ram": lambda: mix((0, thump(60, 0.4)), (0.02, noise(0.2, 0.06, 0.3))),
    "DiagonalGlide": lambda: whoosh(0.3, True),
    "Sweep": lambda: mix((0, whoosh(0.6)), (0.1, sweep(300, 120, 0.5, 0.25, "tri") * 0.5)),
    "Mend": lambda: chime([G5, C6, E6], 0.1, 0.5, 0.3),
    "Curse": lambda: mix((0, sweep(500, 150, 0.7, 0.4, "square") * 0.5), (0, tone(110, 0.7, 0.4, "tri"))),
    "StraightGlide": lambda: whoosh(0.28, True),
    "Smite": lambda: mix(*[(i * 0.03, tone(f, 0.8, 0.45)) for i, f in enumerate([C5, E5, G5, C6, E6])]),
    "Stomp": lambda: thump(80, 0.3),
    "Stalk": lambda: mix((0, tone(90, 0.7, 0.4, "tri") * (0.6 + 0.4 * np.sin(2 * np.pi * 12 * t_of(0.7)))), (0, noise(0.6, 0.3, 0.1) * 0.3)),
    "KnightDash": lambda: mix((0, whoosh(0.2)), (0.18, thump(120, 0.15)), (0.2, tone(300, 0.2, 0.1, "tri") * 0.4)),
    "FinalPounce": lambda: mix(*[(i * 0.05, noise(0.12, 0.04) * 0.8) for i in range(3)], (0.17, thump(55, 0.5, 0.15))),
    "Guard": lambda: mix((0, tone(500, 0.4, 0.2, "square") * 0.4), (0, thump(120, 0.2))),
    "Jab": lambda: mix((0, sweep(900, 300, 0.12, 0.05, "square")), (0.04, noise(0.08, 0.03)), gain=0.6),
    "SideStep": lambda: whoosh(0.18, True),
    "NeverGiveUp": lambda: mix((0, chime([A4, C5, E5, A5], 0.1, 0.5, 0.3)), (0, thump(70, 0.3) * 0.7)),
    "CrownedWrath": lambda: mix((0, whoosh(0.7)), (0.1, sweep(180, 60, 0.7, 0.3, "tri")), (0.3, chime([C5, G5, C6, E6, G6], 0.05, 0.5, 0.3))),
}

GENERAL = {
    "ChessStep": lambda: mix((0, thump(150, 0.08, 0.03)), (0.15, thump(130, 0.08, 0.03)), gain=0.5),
    "ChessSwing": lambda: whoosh(0.2, True),
    "ChessHit": lambda: mix((0, thump(110, 0.18, 0.06)), (0, noise(0.1, 0.03))),
    "ChessCrit": lambda: mix((0, thump(70, 0.3, 0.1)), (0, noise(0.2, 0.06)), (0.02, sweep(1400, 400, 0.2, 0.08, "square") * 0.5)),
    "ChessDown": lambda: mix((0, sweep(500, 100, 0.55, 0.3, "tri")), (0.4, thump(60, 0.3))),
    "ChessPromote": lambda: chime([C5, E5, G5, C6, E6, G6], 0.07, 0.4, 0.25),
    "ChessWin": lambda: mix((0, chime([C5, E5, G5, C6], 0.14, 0.5, 0.3)), (0.56, chime([G5, C6, E6, G6], 0.0, 0.4, 0.4))),
    "ChessLose": lambda: chime([G5, E5, C5, A3], 0.18, 0.5, 0.35, "tri"),
}


def save(folder, name, samples):
    samples = np.clip(samples[:RATE], -1, 1)  # tối đa 1 giây
    path = os.path.join(folder, f"Sfx_{name}_PH.wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((samples * 32767).astype("<i2").tobytes())


def main(folder):
    os.makedirs(folder, exist_ok=True)
    for name, make in {**SKILLS, **GENERAL}.items():
        save(folder, name, make())
    print(f"wrote {len(SKILLS) + len(GENERAL)} files to {folder}")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/_Project/Audio/new/Sfx/Battle")
