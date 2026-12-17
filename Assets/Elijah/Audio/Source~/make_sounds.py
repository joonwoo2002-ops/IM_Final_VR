"""Synthesizes original sound effects and a workshop music loop for the printing stations.
Everything is generated from oscillators and noise; nothing is sampled or downloaded.
Usage: python make_sounds.py OUT_DIR
"""
import sys, os, wave
import numpy as np

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
SR = 44100
rng = np.random.default_rng(1377)  # the year Jikji was printed


def t_axis(sec, sr=SR):
    return np.arange(int(sec * sr)) / sr


def save(name, x, sr=SR, peak=0.85):
    x = np.asarray(x, dtype=np.float64)
    m = np.max(np.abs(x)) or 1.0
    x = x / m * peak
    # 3 ms fade in/out so no clicks
    f = max(1, int(0.003 * sr))
    x[:f] *= np.linspace(0, 1, f)
    x[-f:] *= np.linspace(1, 0, f)
    data = (x * 32767).astype("<i2").tobytes()
    with wave.open(os.path.join(OUT, name), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes(data)
    print(f"{name}: {len(x)/sr:.2f}s")


def save_loop(name, x, sr=SR, peak=0.85):
    """Saves without edge fades, for seamless loops."""
    x = np.asarray(x, dtype=np.float64)
    x = x / (np.max(np.abs(x)) or 1.0) * peak
    with wave.open(os.path.join(OUT, name), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    print(f"{name}: {len(x)/sr:.2f}s (loop)")


def onepole_lp(x, cutoff, sr=SR):
    a = np.exp(-2 * np.pi * cutoff / sr)
    y = np.empty_like(x); s = 0.0
    for i, v in enumerate(x):
        s = (1 - a) * v + a * s; y[i] = s
    return y


def bandpass(x, lo, hi, sr=SR):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / sr)
    w = np.clip((f - lo * 0.7) / (lo * 0.3 + 1e-9), 0, 1) * np.clip((hi * 1.3 - f) / (hi * 0.3 + 1e-9), 0, 1)
    return np.fft.irfft(X * w, len(x))


def env_ad(n, attack, decay_tau, sr=SR):
    t = np.arange(n) / sr
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-np.maximum(t - attack, 0) / decay_tau)


def pluck(freq, sec, sr=SR, bright=0.5, decay=0.996):
    """Karplus-Strong string, a little like a gayageum when bright is low."""
    n = int(sec * sr)
    period = max(2, int(round(sr / freq)))
    buf = rng.uniform(-1, 1, period)
    buf = onepole_lp(buf, 800 + 4000 * bright, sr)
    out = np.empty(n)
    idx = 0
    for i in range(n):
        v = buf[idx]
        out[i] = v
        nxt = buf[(idx + 1) % period]
        buf[idx] = decay * 0.5 * (v + nxt)
        idx = (idx + 1) % period
    # gentle pitch "nonghyeon" bend is too costly in pure python; a soft attack instead
    out *= np.clip(np.arange(n) / (0.004 * sr), 0, 1)
    return out


def bell(freq, sec, sr=SR, partials=((1, 1.0, 1.0), (2.0, 0.5, 0.6), (2.76, 0.35, 0.45), (5.40, 0.2, 0.25), (8.93, 0.1, 0.15)), beat=0.7):
    t = t_axis(sec, sr)
    x = np.zeros_like(t)
    for ratio, amp, life in partials:
        f = freq * ratio
        x += amp * np.sin(2 * np.pi * f * t) * (1 + 0.25 * np.sin(2 * np.pi * beat * ratio * t)) * np.exp(-t / (sec * 0.35 * life))
    x *= np.clip(t / 0.003, 0, 1)
    return x


def wood(freq=820, sec=0.25, sr=SR):
    """A moktak-like hollow wooden knock."""
    t = t_axis(sec, sr)
    x = (np.sin(2 * np.pi * freq * t) * np.exp(-t / 0.045)
         + 0.45 * np.sin(2 * np.pi * freq * 2.3 * t) * np.exp(-t / 0.02)
         + 0.25 * np.sin(2 * np.pi * freq * 0.5 * t) * np.exp(-t / 0.07))
    click = rng.uniform(-1, 1, len(t)) * np.exp(-t / 0.002) * 0.4
    return x + click


def place(dst, src, at_sec, gain=1.0, sr=SR):
    i = int(at_sec * sr)
    j = min(len(dst), i + len(src))
    dst[i:j] += src[: j - i] * gain


def reverb(x, sr=SR, mix=0.25, room=0.82):
    """Small Schroeder reverb: four combs and two all-passes."""
    out = np.zeros(len(x) + int(sr * 1.5))
    xin = np.concatenate([x, np.zeros(len(out) - len(x))])
    for d_ms, g in ((29.7, room), (37.1, room - 0.02), (41.1, room - 0.04), (43.7, room - 0.05)):
        d = int(d_ms * sr / 1000)
        y = np.zeros_like(xin)
        for i in range(d, len(xin)):
            y[i] = xin[i - d] + g * y[i - d]
        out += y * 0.25
    for d_ms, g in ((5.0, 0.7), (1.7, 0.7)):
        d = int(d_ms * sr / 1000)
        y = np.zeros_like(out)
        for i in range(len(out)):
            xd = out[i - d] if i >= d else 0.0
            yd = y[i - d] if i >= d else 0.0
            y[i] = -g * out[i] + xd + g * yd
        out = y
    return xin * (1 - mix) + out * mix


# ---------- printing sounds ----------

# Dipping the brush in ink: a soft liquid "plop" with a little drip after
t = t_axis(0.45)
f = 180 + 520 * np.exp(-t / 0.035)
plop = np.sin(2 * np.pi * np.cumsum(f) / SR) * env_ad(len(t), 0.004, 0.06)
drip_t = t_axis(0.12); drip_f = 900 + 900 * np.exp(-drip_t / 0.02)
drip = np.sin(2 * np.pi * np.cumsum(drip_f) / SR) * env_ad(len(drip_t), 0.002, 0.025) * 0.35
x = plop + bandpass(rng.uniform(-1, 1, len(t)), 300, 2500) * env_ad(len(t), 0.002, 0.03) * 0.3
place(x, drip, 0.22)
save("ink_dip.wav", reverb(x, mix=0.12)[: int(0.6 * SR)])

# Dabbing ink on type with the brush: a soft bristle press
t = t_axis(0.22)
x = bandpass(rng.uniform(-1, 1, len(t)), 700, 4500) * env_ad(len(t), 0.006, 0.035)
x += np.sin(2 * np.pi * 140 * t) * env_ad(len(t), 0.003, 0.03) * 0.6
save("brush_dab.wav", x)

# Laying the paper on the frame: a rustle and a soft settle
t = t_axis(0.55)
n = rng.uniform(-1, 1, len(t))
crackle = (rng.uniform(0, 1, len(t)) > 0.985) * rng.uniform(-1, 1, len(t))
rustle = bandpass(n * 0.6 + crackle * 2.0, 1500, 7000) * env_ad(len(t), 0.05, 0.12)
thud = np.sin(2 * np.pi * 95 * t) * env_ad(len(t), 0.004, 0.05)
x = rustle
place(x, thud * 0.7, 0.18)
save("paper_place.wav", x)

# Rubbing the pad over paper: a seamless 1.2 s loop
L = 1.2
n = int(L * SR)
raw = rng.uniform(-1, 1, n + SR // 2)
bp = bandpass(raw, 500, 3200)
tt = np.arange(len(bp)) / SR
bp *= 0.7 + 0.3 * np.sin(2 * np.pi * 3.3 * tt) ** 2  # back-and-forth strokes
# crossfade the tail into the head so it loops without a seam
fade = SR // 2
loop = bp[:n].copy()
w = np.linspace(0, 1, fade)
loop[:fade] = bp[:fade] * w + bp[n:n + fade] * (1 - w)
save_loop("rub_loop.wav", loop, peak=0.6)

# Pressing done: two wooden knocks and a small bright bell
x = np.zeros(int(1.6 * SR))
place(x, wood(780), 0.0)
place(x, wood(780), 0.16, 0.8)
place(x, bell(1568, 1.3) * 0.35, 0.34)
save("press_done.wav", reverb(x, mix=0.18)[: int(1.9 * SR)])

# Lifting the paper: a swish and two rising notes
t = t_axis(1.6)
swish = bandpass(rng.uniform(-1, 1, len(t)), 1200, 8000) * env_ad(len(t), 0.12, 0.12) * 0.6
x = swish.copy()
place(x, pluck(587.3, 1.2, bright=0.35) * 0.8, 0.12)   # D5
place(x, pluck(784.0, 1.2, bright=0.35) * 0.8, 0.30)   # G5
save("reveal.wav", reverb(x, mix=0.22)[: int(1.9 * SR)])

# Step finished: one soft bell tone
save("step.wav", reverb(bell(1174.7, 1.2) * 0.8 + pluck(587.3, 1.2, bright=0.3) * 0.4, mix=0.2)[: int(1.4 * SR)])

# Result panel: a rising three-note phrase on a plucked string (G pentatonic: G A B D E)
x = np.zeros(int(2.4 * SR))
for i, f in enumerate((392.0, 493.9, 587.3)):
    place(x, pluck(f, 1.8, bright=0.3), i * 0.18)
save("result.wav", reverb(x, mix=0.25)[: int(2.6 * SR)])

# Perfect result: five notes up, then a bell
x = np.zeros(int(3.2 * SR))
for i, f in enumerate((392.0, 440.0, 493.9, 587.3, 659.3)):
    place(x, pluck(f, 2.0, bright=0.35), i * 0.13)
place(x, bell(1318.5, 2.2) * 0.45, 0.68)
save("perfect.wav", reverb(x, mix=0.25)[: int(3.4 * SR)])

# Button: a short wooden tick
save("button.wav", wood(1250, 0.12) * 0.8)

# Print hung on the drying line: a paper flap and a clip
t = t_axis(0.6)
flap = bandpass(rng.uniform(-1, 1, len(t)), 800, 5000) * (env_ad(len(t), 0.02, 0.05) + 0.6 * np.roll(env_ad(len(t), 0.02, 0.05), int(0.12 * SR)))
x = flap * 0.7
place(x, wood(1600, 0.08) * 0.5, 0.33)
save("hang.wav", x)

# All three stations printed: a temple bell (long, low, with slow beating)
x = bell(196.0, 6.0, partials=((0.5, 0.6, 1.4), (1, 1.0, 1.0), (1.19, 0.4, 0.7), (2.0, 0.45, 0.5), (2.76, 0.3, 0.35), (5.4, 0.12, 0.2)), beat=0.35)
place(x, wood(300, 0.3) * 0.25, 0.0)
save("all_done.wav", reverb(x, mix=0.3)[: int(6.5 * SR)])

# ---------- workshop music loop ----------
# Slow and sparse: a soft drone on G and D, with plucked phrases in G pentatonic (G A B D E).
BSR = 32000
LOOP = 48.0
total = int((LOOP + 6.0) * BSR)
music = np.zeros(total)
tt = np.arange(total) / BSR

drone = (0.5 * np.sin(2 * np.pi * 98.0 * tt) + 0.35 * np.sin(2 * np.pi * 146.8 * tt) + 0.15 * np.sin(2 * np.pi * 196.0 * tt))
drone *= 0.55 + 0.45 * np.sin(2 * np.pi * tt / 12.0) ** 2   # slow breathing
music += drone * 0.18

scale = [196.0, 220.0, 246.9, 293.7, 329.6, 392.0, 440.0, 493.9, 587.3]
phrases = [[5, 4, 3, 2], [3, 4, 5, 7, 5], [7, 6, 5, 3], [2, 3, 5, 4, 3, 2], [5, 7, 8, 7, 5], [4, 3, 2, 0]]
beat = 0.75
pos = 1.0
pi = 0
while pos < LOOP - 3:
    ph = phrases[pi % len(phrases)]
    for k, note in enumerate(ph):
        length = beat * (2 if k == len(ph) - 1 else 1)
        p = pluck(scale[note], 2.6, sr=BSR, bright=0.25, decay=0.997)
        place(music, p * (0.55 if k else 0.7), pos, sr=BSR)
        if k == len(ph) - 1 and rng.uniform() < 0.5:  # an octave-low answer on the last note
            place(music, pluck(scale[note] / 2, 3.0, sr=BSR, bright=0.2, decay=0.998) * 0.35, pos + beat, sr=BSR)
        pos += length
    pos += beat * rng.choice([2, 3, 4])
    pi += 1

music = reverb(music, sr=BSR, mix=0.35, room=0.85)
# fold everything past the loop point back onto the start, so the loop is seamless
n = int(LOOP * BSR)
looped = music[:n].copy()
tail = music[n:]
looped[: len(tail)] += tail[: n]
save_loop("bgm_workshop.wav", looped, sr=BSR, peak=0.5)
