"""勝利舞的配樂：120 BPM、5 小節＝10 秒，C 大調 I–V–vi–IV–I。全部用程式合成（沒有版權問題）。
用法：python3 dance_music.py out.wav
"""
import sys, wave
import numpy as np

SR = 44100
BPM = 120
BEAT = 60 / BPM
DUR = 10.0
N = int(SR * DUR)
rng = np.random.default_rng(3)
L = np.zeros(N, np.float32)
R = np.zeros(N, np.float32)


def note_hz(name):
    names = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'F': 5, 'F#': 6, 'G': 7, 'G#': 8, 'A': 9, 'A#': 10, 'B': 11}
    n, octave = name[:-1], int(name[-1])
    return 440.0 * 2 ** ((names[n] + 12 * (octave + 1) - 69) / 12)


def add(sig, t, gain=1.0, pan=0.0):
    i = int(t * SR)
    if i >= N:
        return
    sig = sig[:N - i] * gain
    L[i:i + len(sig)] += sig * (1 - max(0, pan))
    R[i:i + len(sig)] += sig * (1 + min(0, pan))


def env(n, attack=0.004, decay=0.2):
    t = np.arange(n) / SR
    a = np.clip(t / attack, 0, 1)
    return a * np.exp(-t / decay)


def kick():
    n = int(0.35 * SR)
    t = np.arange(n) / SR
    f = 45 + 110 * np.exp(-t / 0.035)
    ph = 2 * np.pi * np.cumsum(f) / SR
    click = np.exp(-t / 0.002) * 0.3
    return (np.sin(ph) * np.exp(-t / 0.16) + click).astype(np.float32)


def noise(n):
    return rng.uniform(-1, 1, n).astype(np.float32)


def highpass(x, k=0.85):
    y = np.empty_like(x)
    prev_x = prev_y = 0.0
    for i, v in enumerate(x):
        prev_y = k * (prev_y + v - prev_x)
        prev_x = v
        y[i] = prev_y
    return y


def lowpass(x, k=0.25):
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += k * (v - acc)
        y[i] = acc
    return y


def clap():
    n = int(0.22 * SR)
    t = np.arange(n) / SR
    nz = highpass(noise(n), 0.7)
    e = np.exp(-t / 0.06)
    # 拍手的「啪啪啪」三連
    for d in (0.0, 0.011, 0.022):
        e += 0.6 * np.exp(-np.clip(t - d, 0, None) / 0.008) * (t >= d)
    return (nz * e * 0.7).astype(np.float32)


HAT_CLOSED = highpass(noise(int(0.05 * SR)), 0.95) * env(int(0.05 * SR), 0.001, 0.012)
HAT_OPEN = highpass(noise(int(0.25 * SR)), 0.95) * env(int(0.25 * SR), 0.001, 0.08)
CRASH = highpass(noise(int(2.0 * SR)), 0.9) * env(int(2.0 * SR), 0.002, 0.7)
KICK = kick()
CLAP = clap()


def saw(freq, dur, decay, detune=0.006):
    n = int(dur * SR)
    t = np.arange(n) / SR
    s = np.zeros(n, np.float32)
    for d in (-detune, 0, detune):
        s += 2 * ((t * freq * (1 + d)) % 1) - 1
    return s / 3 * env(n, 0.003, decay)


def square(freq, dur, decay, duty=0.5):
    n = int(dur * SR)
    t = np.arange(n) / SR
    s = np.where((t * freq) % 1 < duty, 1.0, -1.0).astype(np.float32)
    # 一點點顫音，聽起來比較活
    return lowpass(s * env(n, 0.004, decay), 0.35)


def bass(freq, dur):
    n = int(dur * SR)
    t = np.arange(n) / SR
    s = np.where((t * freq) % 1 < 0.5, 1.0, -1.0) * 0.6 + np.sin(2 * np.pi * freq * t) * 0.8
    return lowpass((s * env(n, 0.003, 0.12)).astype(np.float32), 0.18)


CHORDS = [('C', ['C4', 'E4', 'G4']), ('G', ['B3', 'D4', 'G4']), ('A', ['C4', 'E4', 'A4']),
          ('F', ['C4', 'F4', 'A4']), ('C', ['C4', 'E4', 'G4'])]
ROOTS = ['C2', 'G2', 'A2', 'F2', 'C2']
MELODY = [
    [],
    ['G4', None, 'B4', 'D5', None, 'B4', 'D5', None],
    ['E5', None, 'C5', 'A4', None, 'C5', 'E5', None],
    ['F5', 'E5', 'C5', 'A4', 'C5', None, 'G4', 'B4'],
    ['C5', 'E5', 'G5', None],          # 最後一小節前兩拍往上衝，第 3 拍收在 C6
]

for bar in range(5):
    t0 = bar * 4 * BEAT
    last = bar == 4
    for beat in range(4):
        tb = t0 + beat * BEAT
        if last and beat > 2:
            break
        add(KICK, tb, 0.95)
        if beat in (1, 3) and not (last and beat == 3):
            add(CLAP, tb, 0.55)
        if not last or beat < 2:
            add(HAT_CLOSED, tb + BEAT * 0.25, 0.10, 0.3)
            add(HAT_OPEN if beat % 2 else HAT_CLOSED, tb + BEAT * 0.5, 0.16, -0.3)
            add(HAT_CLOSED, tb + BEAT * 0.75, 0.08, 0.3)
        # 迪斯可八度貝斯
        if not (last and beat >= 2):
            rf = note_hz(ROOTS[bar])
            add(bass(rf, BEAT * 0.45), tb, 0.42)
            add(bass(rf * 2, BEAT * 0.45), tb + BEAT * 0.5, 0.36)
        # 反拍和弦
        if bar >= 1 and not (last and beat >= 2):
            chord = sum(saw(note_hz(n), BEAT * 0.4, 0.09) for n in CHORDS[bar][1])
            add(chord, tb + BEAT * 0.5, 0.075, 0.2)
    # 旋律（8 分音符）
    for i, n in enumerate(MELODY[bar]):
        if n:
            add(square(note_hz(n), BEAT * 0.48, 0.18, 0.25), t0 + i * BEAT * 0.5, 0.17, -0.15)

# 結尾：第 19 拍（9 秒）大和弦＋鈸，延音到結束
tf = 18 * BEAT
add(CRASH, tf, 0.35)
add(KICK, tf, 1.0)
for n in ['C3', 'C4', 'E4', 'G4', 'C5']:
    add(saw(note_hz(n), 1.2, 0.5), tf, 0.07)
add(square(note_hz('C6'), 1.0, 0.45, 0.25), tf, 0.17)
add(bass(note_hz('C2'), 0.9), tf, 0.5)
# 迴音（旋律、和弦聽起來比較寬）
d = int(BEAT * 0.75 * SR)
L2, R2 = L.copy(), R.copy()
L2[d:] += R[:-d] * 0.18
R2[d:] += L[:-d] * 0.18
mix = np.stack([L2, R2], 1)
fade = np.ones(N, np.float32)
fade[-int(0.6 * SR):] = np.linspace(1, 0, int(0.6 * SR)) ** 1.5
mix *= fade[:, None]
mix = np.tanh(mix * 1.1) / np.tanh(1.1)
mix /= max(1e-6, np.abs(mix).max()) / 0.89

with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(2)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes((mix * 32767).astype('<i2').tobytes())
print('wrote', sys.argv[1])
