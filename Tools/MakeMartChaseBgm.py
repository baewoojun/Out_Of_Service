"""신나는 마트 BGM 을 음높이를 낮춰 '괴물이 쫓아올 때' 기괴한 BGM 으로 만든다. (마트 추격 BGM 용)

실행:  python -I Tools/MakeMartChaseBgm.py <출력 폴더> [--src 밝은곡.wav --bpm 126] [--semitones -6] [--seed 1206]
       --src 를 안 주면 이 스크립트가 직접 만든 밝은 마트 곡(16마디, 126BPM, 다장조)을 쓴다. 남의 곡을 베낀 것이 아닌 새로 지은 곡.
       --src 를 주면 그 곡을 같은 방식으로 처리한다 (44.1kHz 16bit WAV. mp3 는 먼저 WAV 로 풀 것). --bpm 을 주면 북·심장 소리가 박자에 맞는다.
       --semitones : 몇 반음 내릴지 (기본 -6). 빠르기는 그대로 두고 음만 내린다.

나오는 파일:
  mart_bgm_happy.wav     밝은 원곡 (끊김 없이 반복)                         ← --src 를 주면 안 나옴
  mart_bgm_lowpitch.wav  음만 낮춘 것 + 테이프 출렁임 (다른 효과 없음, 비교·재료용)
  mart_bgm_chase.wav     추격 BGM: 낮춘 곡 + 어긋난 유령 층 + 낡은 매장 스피커 + 긴 잔향 + 쫓기는 북·심장·불협화음 (끊김 없이 반복)
  mart_bgm_tapestop.wav  밝은 곡이 테이프 멈추듯 늘어지며 꺼지는 2초짜리 (추격이 시작되는 순간에 한 번)

처리 순서 (make_chase):
  1. 테이프 감속: 곡을 r 배 빠르게 만든 뒤 1/r 로 늦춘다 → 빠르기는 그대로, 음과 음색만 테이프처럼 낮고 둔해진다
  2. 출렁임(wow/flutter) + 가끔 테이프가 늘어지듯 음이 확 처졌다가 돌아옴
  3. 유령 층: 같은 곡을 -45센트, +30센트 어긋나게 겹쳐 음정이 계속 울렁거리게
  4. 낡은 매장 스피커: 저역/고역 깎기 + 찌그러짐
  5. 텅 빈 매장: 긴 잔향 (반복 지점에서 꼬리가 이어지도록 원형으로 계산)
  6. 추격 층: 박자에 맞춘 낮은 북 + 심장 박동, 반음 부딪히는 저음 드론, 떨리는 고음 덩어리, 마디 앞에서 빨려 들어오는 소리
  7. 테이프 잡음 · 전원 험
"""
import argparse
import os
import wave

import numpy as np
from scipy import signal

SR = 44100
BARS = 16
BEATS = BARS * 4


# ---------------------------------------------------------------- 입출력
def load(path):
    with wave.open(path, "rb") as w:
        assert w.getframerate() == SR and w.getsampwidth() == 2, "44.1kHz 16bit WAV 만 받음"
        ch = w.getnchannels()
        x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768.0
    x = x.reshape(-1, ch)
    if ch == 1:
        x = np.repeat(x, 2, axis=1)
    return x[:, :2]


def save(path, x, peak=0.89):
    x = x / max(1e-9, np.abs(x).max()) * peak
    with wave.open(path, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767.0).astype("<i2").tobytes())
    print(f"{os.path.basename(path)}: {len(x) / SR:.2f}s")


# ---------------------------------------------------------------- 악기 (밝은 곡)
def hz(m, cents=0.0):
    return 440.0 * 2.0 ** ((m - 69) / 12.0 + cents / 1200.0)


def tt(sec):
    return np.arange(int(sec * SR)) / SR


def fade(x, a=0.002, r=0.01):
    na, nr = max(1, int(a * SR)), max(1, int(r * SR))
    x = x.copy()
    x[:na] *= np.linspace(0, 1, na)
    x[-nr:] *= np.linspace(1, 0, nr)
    return x


def marimba(f):
    t = tt(0.9)
    y = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.26)
    y += 0.34 * np.sin(2 * np.pi * 3.93 * f * t) * np.exp(-t / 0.055)
    y += 0.10 * np.sin(2 * np.pi * 9.2 * f * t) * np.exp(-t / 0.02)
    return fade(y, 0.0015, 0.02)


def glock(f):
    t = tt(1.4)
    y = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.45)
    y += 0.35 * np.sin(2 * np.pi * 2.76 * f * t) * np.exp(-t / 0.22)
    y += 0.15 * np.sin(2 * np.pi * 5.4 * f * t) * np.exp(-t / 0.1)
    return fade(y, 0.001, 0.05)


def organ(f, sec):
    t = tt(sec + 0.06)
    vib = 1.0 + 0.004 * np.sin(2 * np.pi * 5.8 * t)
    ph = 2 * np.pi * f * np.cumsum(vib) / SR
    y = sum(a * np.sin(k * ph) for k, a in ((1, 1.0), (2, 0.6), (3, 0.35), (4, 0.22), (6, 0.1)))
    return fade(y, 0.008, 0.06)


def bass(f, sec):
    t = tt(sec + 0.05)
    y = np.sin(2 * np.pi * f * t) + 0.4 * np.sin(4 * np.pi * f * t) + 0.15 * np.sin(6 * np.pi * f * t)
    env = 0.6 + 0.4 * np.exp(-t / 0.12)
    return fade(y * env, 0.004, 0.05)


def whistle(f, sec):
    t = tt(sec + 0.08)
    vib = 1.0 + 0.006 * np.sin(2 * np.pi * 5.2 * t) * np.clip(t / 0.25, 0, 1)
    ph = 2 * np.pi * f * np.cumsum(vib) / SR
    return fade(np.sin(ph) + 0.12 * np.sin(2 * ph), 0.04, 0.08)


def kick(f0=48.0, sweep=110.0, dec=0.16):
    t = tt(0.4)
    ph = 2 * np.pi * np.cumsum(f0 + sweep * np.exp(-t / 0.03)) / SR
    return fade(np.sin(ph) * np.exp(-t / dec), 0.001, 0.05)


def band(x, lo, hi, order=2):
    if lo and hi:
        sos = signal.butter(order, [lo, hi], "bandpass", fs=SR, output="sos")
    elif lo:
        sos = signal.butter(order, lo, "highpass", fs=SR, output="sos")
    else:
        sos = signal.butter(order, hi, "lowpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x, axis=0)


def snare(rng):
    t = tt(0.25)
    n = band(rng.standard_normal(len(t)), 1500, 7000) * np.exp(-t / 0.085)
    return fade(0.8 * n + 0.5 * np.sin(2 * np.pi * 185 * t) * np.exp(-t / 0.055), 0.001, 0.03)


def hat(rng, dec=0.025):
    t = tt(0.12)
    return fade(band(rng.standard_normal(len(t)), 7000, None) * np.exp(-t / dec), 0.0005, 0.02)


def shaker(rng):
    t = tt(0.09)
    env = np.clip(t / 0.012, 0, 1) * np.exp(-t / 0.03)
    return fade(band(rng.standard_normal(len(t)), 4000, 9000) * env, 0.001, 0.02)


class Loop:
    """끝을 넘는 꼬리가 처음으로 이어지는 스테레오 버퍼 (끊김 없는 반복)."""

    def __init__(self, n):
        self.n = n
        self.buf = np.zeros((n, 2))

    def add(self, start, y, gain=1.0, pan=0.0):
        g = gain * np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)]) * np.sqrt(2)
        idx = (int(start) + np.arange(len(y))) % self.n
        np.add.at(self.buf, idx, y[:, None] * g[None, :])


# ---------------------------------------------------------------- 밝은 마트 곡 (새로 지은 것)
CHORD = {"C": (48, 52, 55), "Am": (48, 52, 57), "F": (48, 53, 57), "G": (47, 50, 55), "Dm": (50, 53, 57), "Em": (47, 52, 55)}
ROOT = {"C": 36, "Am": 33, "F": 41, "G": 43, "Dm": 38, "Em": 40}
PROG = [("C",), ("Am",), ("F",), ("G",), ("C",), ("Am",), ("Dm", "G"), ("C",),
        ("F",), ("G",), ("Em",), ("Am",), ("F",), ("G",), ("C",), ("C", "G")]
_ = None
MELODY = [  # 마디마다 8분음 8칸. 숫자 = MIDI 음, None = 앞 음을 이어서
    [76, 79, 84, 79, 76, 79, 81, 79], [76, 81, 84, 81, 76, 81, 83, 81], [77, 81, 84, 81, 77, 81, 86, 84], [83, 86, 79, 83, 86, _, 83, 79],
    [84, _, 79, 76, 79, _, 84, _], [81, _, 76, 72, 76, _, 81, _], [77, 81, 86, 77, 79, 83, 86, 83], [84, _, _, 79, 84, _, _, _],
    [81, _, 84, 81, 77, _, 81, _], [83, _, 86, 83, 79, _, 83, _], [79, _, 83, 79, 76, _, 79, _], [81, _, 84, 88, 86, 84, 81, _],
    [77, 81, 84, 89, 88, _, 84, _], [86, _, 83, 79, 81, 83, 86, _], [88, _, 86, 84, 79, _, 76, _], [84, _, 76, 79, 83, 86, 79, _],
]
COUNTER = {8: (72, 4), 9: (74, 4), 10: (71, 4), 11: (72, 4), 12: (72, 2), 12.5: (77, 2), 13: (74, 4), 14: (76, 4), 15: (72, 2), 15.5: (74, 2)}


def render_song(bpm, seed=1206):
    """16마디 반복 곡. bpm 만 바꿔 다시 만들 수 있다 (테이프 감속용으로 빠르게 만들 때 씀)."""
    rng = np.random.default_rng(seed)
    beat = 60.0 / bpm * SR
    L = Loop(int(round(BEATS * beat)))
    swing = 0.045

    def at(bar, b):
        frac = b * 2 - np.floor(b * 2 + 1e-9)
        off = swing if (abs(frac) < 1e-6 and int(round(b * 2)) % 2 == 1) else 0.0     # 뒤 8분음을 살짝 늦춰 통통 튀게
        return (bar * 4 + b + off) * beat

    for bar in range(BARS):
        chords = PROG[bar]
        # 멜로디: 마림바 + 한 옥타브 위 글로켄
        row = MELODY[bar]
        for i, m in enumerate(row):
            if m is None:
                continue
            L.add(at(bar, i * 0.5), marimba(hz(m)), 0.5, -0.15)
            if i % 2 == 0 or bar >= 8:
                L.add(at(bar, i * 0.5), glock(hz(m + 12)), 0.13, 0.35)
        for half in range(2):
            ch = chords[half] if len(chords) == 2 else chords[0]
            # 오르간: 엇박에 짧게 찍는 화음
            for b in (0.5, 1.5):
                for k, m in enumerate(CHORD[ch]):
                    L.add(at(bar, half * 2 + b), organ(hz(m + 12), 0.2 * 60.0 / bpm), 0.085, (-0.5, 0.0, 0.5)[k])
            # 베이스: 근음 - 5도
            r = ROOT[ch]
            for b, m, g in ((0.0, r, 0.42), (1.0, r + 7, 0.34), (1.5, r, 0.3)):
                L.add(at(bar, half * 2 + b), bass(hz(m), 0.42 * 60.0 / bpm), g, 0.0)
        # 드럼
        for b in (0, 2):
            L.add(at(bar, b), kick(), 0.6)
        if bar % 2 == 1:
            L.add(at(bar, 2.5), kick(), 0.35)
        for b in (1, 3):
            L.add(at(bar, b), snare(rng), 0.3, 0.05)
        for i in range(8):
            L.add(at(bar, i * 0.5), hat(rng), 0.10 if i % 2 else 0.06, 0.3)
        for i in range(16):
            L.add((bar * 4 + i * 0.25) * beat, shaker(rng), 0.035 if i % 4 else 0.06, -0.35)
        if bar in (7, 15):
            for i in range(4):
                L.add((bar * 4 + 3 + i * 0.25) * beat, snare(rng), 0.16 + 0.05 * i, 0.05)
    # 뒤 8마디: 휘파람 같은 대선율
    for bar, (m, beats) in COUNTER.items():
        whole = int(np.floor(bar))
        L.add(at(whole, (bar - whole) * 4), whistle(hz(m + 12), beats * 60.0 / bpm * 0.92), 0.09, 0.15)
    y = band(L.buf, 30, None)
    y /= np.abs(y).max() * 0.85                                   # 가장 큰 순간만 살짝 눌리게 (곡 전체가 찌그러지지 않도록)
    return np.tanh(y)


# ---------------------------------------------------------------- 음 낮추기 · 늘이기
def resample_to(x, n):
    """원형(반복) 신호로 보고 길이를 n 으로 바꾼다. 길어지면 그만큼 음이 낮아진다."""
    return signal.resample(x, n, axis=0)


def wsola(x, speed, frame=2048, hop=512):
    """음높이는 그대로 두고 speed 배 빠르게 (남의 곡을 넣었을 때 빠르기를 지키려고 씀). 원형 신호로 처리."""
    n = len(x)
    pad = frame * 2
    xp = np.concatenate([x[-pad:], x, x[:pad + frame * 4]])
    mono = xp.mean(axis=1)
    win = np.hanning(frame)
    m = int(round(n / speed))
    out = np.zeros((m + frame * 2, 2)); norm = np.zeros(m + frame * 2)
    search = hop
    pos = float(pad); prev = None
    for k in range(0, m + frame, hop):
        p = int(round(pos))
        if prev is not None:
            want = mono[prev + hop: prev + hop + frame]                 # 앞 조각이 자연스럽게 이어졌을 모양
            lo = max(0, p - search)
            seg = mono[lo: p + search + frame]
            c = signal.correlate(seg, want, mode="valid")
            p = lo + int(np.argmax(c))
        out[k:k + frame] += xp[p:p + frame] * win[:, None]
        norm[k:k + frame] += win
        prev = p
        pos += hop * speed
    y = out[:m + frame] / np.maximum(norm[:m + frame], 1e-3)[:, None]
    # 반복 지점 이어 붙이기
    y[:frame] = y[:frame] * np.linspace(0, 1, frame)[:, None] + y[m:m + frame] * np.linspace(1, 0, frame)[:, None]
    return y[:m]


def shift_cents(x, cents):
    """길이는 그대로 두고 음만 cents 만큼 옮긴다."""
    r = 2.0 ** (cents / 1200.0)
    y = wsola(x, 1.0 / r)                 # 먼저 길이를 r 배로
    return resample_to(y, len(x))         # 다시 원래 길이로 → 음이 r 배


def warp(x, m):
    """out[i] = x[i + m[i]] (원형, 선형 보간). m 은 표본 단위의 시간 어긋남."""
    n = len(x)
    pos = (np.arange(n) + m) % n
    i0 = np.floor(pos).astype(np.int64); f = (pos - i0)[:, None]
    return x[i0 % n] * (1 - f) + x[(i0 + 1) % n] * f


def tape_wobble(n, rng, depth=1.0, sags=3):
    """테이프 속도 흔들림을 시간 어긋남으로. 시작과 끝이 0 이라 반복해도 이어진다."""
    t = np.arange(n) / n
    rate = np.zeros(n)
    dur = n / SR
    for hz_, cents in ((0.43, 13.0), (0.19, 9.0), (6.3, 3.5)):
        cyc = max(1, int(round(hz_ * dur)))                       # 반복 길이에 정수 번 들어가게
        rate += (2.0 ** (cents * depth / 1200.0) - 1.0) * np.sin(2 * np.pi * (cyc * t + rng.random()))
    for _i in range(sags):                                         # 늘어지는 순간: 음이 확 처졌다가 조금 넘치게 돌아온다
        c = rng.uniform(0.12, 0.9); w = rng.uniform(0.25, 0.5) * SR / n
        d = rng.uniform(0.05, 0.085) * depth
        bump = lambda u: np.exp(-0.5 * (u / w) ** 2)
        rate += -d * bump(t - c) + d * bump(t - c - 2.2 * w)
    rate -= rate.mean()
    return np.cumsum(rate)


def reverb(x, rng, seconds=3.2, wet=0.35, dark=2400.0, predelay=0.045):
    n = len(x)
    t = np.arange(int(seconds * SR)) / SR
    ir = rng.standard_normal((len(t), 2)) * np.exp(-t / (seconds / 6.9))[:, None]
    ir = band(ir, 180, dark)
    ir = np.concatenate([np.zeros((int(predelay * SR), 2)), ir])
    ir /= np.sqrt((ir ** 2).sum(axis=0))[None, :]
    reps = int(np.ceil(len(ir) / n))                               # 원형 합성곱: 꼬리가 반복 지점을 넘어 처음으로 이어진다
    folded = np.zeros((n, 2))
    irp = np.concatenate([ir, np.zeros((reps * n - len(ir), 2))])
    for k in range(reps):
        folded += irp[k * n:(k + 1) * n]
    y = np.fft.irfft(np.fft.rfft(x, axis=0) * np.fft.rfft(folded, axis=0), n, axis=0)
    return x * (1 - wet * 0.4) + y * wet * 0.5


def store_speaker(x, drive=2.2):
    """낡은 매장 천장 스피커: 중역만 남기고 찌그러뜨린 것 + 둔한 원음 조금 + 깨끗한 저음."""
    mid = np.tanh(band(x, 220, 3600) * drive) / np.tanh(drive)
    return 0.75 * mid + 0.3 * band(x, None, 4500) + 0.55 * band(x, None, 130)


# ---------------------------------------------------------------- 추격 층 (새로 만드는 소리)
def chase_layers(n, bpm, rng, base_hz):
    L = Loop(n)
    beat = 60.0 / bpm * SR
    beats = int(round(n / beat))
    t = np.arange(n) / SR
    # 낮은 북: 쿵 . 쿵 . 쿵 . 쿵쿵  +  심장 박동(두 번 뛰기)이 그 사이에
    for b in range(beats):
        L.add(b * beat, kick(42.0, 70.0, 0.22), 0.75 if b % 2 == 0 else 0.5)
        if b % 4 == 3:
            L.add((b + 0.5) * beat, kick(42.0, 70.0, 0.18), 0.45)
        if b % 2 == 1:
            L.add((b + 0.5) * beat, kick(60.0, 30.0, 0.09), 0.3)
            L.add((b + 0.72) * beat, kick(55.0, 30.0, 0.11), 0.36)
    # 반음 부딪히는 저음 드론 (곡의 으뜸음과 그 반음 위)
    drone = np.zeros(n)
    for f, a in ((base_hz, 1.0), (base_hz * 2 ** (1 / 12), 0.7), (base_hz * 2, 0.35), (base_hz * 2 * 2 ** (6 / 12), 0.25)):
        cyc = round(f * n / SR)                                    # 반복 길이에 정수 주기
        ph = 2 * np.pi * cyc * np.arange(n) / n
        drone += a * (np.sin(ph) + 0.3 * np.sin(2 * ph) + 0.2 * np.sin(3 * ph))
    bars = max(1, beats // 4)
    swell = 0.55 + 0.45 * np.sin(2 * np.pi * (bars // 4 or 1) * np.arange(n) / n - np.pi / 2)
    L.buf += (band(drone, None, 420) * swell * 0.11)[:, None]
    # 떨리는 고음 덩어리: 반음 세 개가 붙은 현 트레몰로
    hi = np.zeros(n)
    for k, f in enumerate((base_hz * 8 * 2 ** (11 / 12), base_hz * 16, base_hz * 16 * 2 ** (1 / 12))):
        cyc = round(f * n / SR)
        ph = 2 * np.pi * cyc * np.arange(n) / n
        hi += np.sin(ph) + 0.5 * np.sin(2 * ph + k)
    trem = 0.6 + 0.4 * signal.sawtooth(2 * np.pi * round(11.0 * n / SR) * np.arange(n) / n, 0.5)
    rise = np.clip((np.arange(n) % (n / max(1, bars // 4))) / (n / max(1, bars // 4)), 0, 1) ** 2      # 4마디마다 차오름
    L.buf[:, 0] += hi * trem * rise * 0.022
    L.buf[:, 1] += np.roll(hi * trem * rise, int(0.011 * SR)) * 0.022
    # 4마디 앞에서 빨려 들어오는 소리 (거꾸로 된 잡음)
    for bar in range(0, bars, 4):
        length = int(2 * beat)
        env = (np.arange(length) / length) ** 3
        sw = band(rng.standard_normal(length), 900, 6000) * env
        L.add(bar * 4 * beat - length, fade(sw, 0.01, 0.004), 0.16, 0.0)
        # 그리고 그 자리에서 쇠 긁히는 한 방
        tm = tt(1.6)
        clang = sum(np.sin(2 * np.pi * f * tm + rng.random() * 6) * np.exp(-tm / d) for f, d in ((311, 0.5), (447, 0.4), (733, 0.3), (1181, 0.22), (1777, 0.15)))
        L.add(bar * 4 * beat, fade(clang, 0.001, 0.2), 0.05, rng.uniform(-0.6, 0.6))
    _ = t
    return L.buf


def noise_bed(n, rng):
    hiss = band(rng.standard_normal((n, 2)), 2500, 9000) * 0.006
    hum = (np.sin(2 * np.pi * round(60 * n / SR) * np.arange(n) / n) + 0.4 * np.sin(2 * np.pi * round(180 * n / SR) * np.arange(n) / n)) * 0.006
    crack = np.zeros((n, 2))
    for i in rng.integers(0, n, n // 9000):
        crack[i] = rng.uniform(-0.25, 0.25)
    return hiss + hum[:, None] + band(crack, 1200, None)


# ---------------------------------------------------------------- 조립
def lower(src, bpm, semitones, seed, composed):
    """빠르기는 그대로, 음만 semitones 만큼 낮춘 곡."""
    r = 2.0 ** (-semitones / 12.0)                                   # > 1
    if composed:
        fast = render_song(bpm * r, seed)                            # 빠르게 만들어서
        return resample_to(fast, int(round(BEATS * 60.0 / bpm * SR)))  # 테이프처럼 늦춘다
    return resample_to(wsola(src, r), len(src))


def make_lowpitch(low, rng):
    return warp(low, tape_wobble(len(low), rng, 0.8, sags=2))


def make_chase(low, bpm, rng, semitones):
    n = len(low)
    x = warp(low, tape_wobble(n, rng, 1.0, sags=3))
    ghost = 0.36 * shift_cents(x, -45.0) + 0.22 * shift_cents(np.roll(x, int(0.021 * SR), axis=0), 30.0)
    x = store_speaker(x + ghost[:, ::-1])
    x = reverb(x, rng)
    x = x / np.abs(x).max()
    base = hz(24, semitones * 100.0) if semitones > -9 else hz(36, semitones * 100.0)     # 낮춘 곡의 으뜸음 (저음)
    y = 0.8 * x + chase_layers(n, bpm, rng, base) + noise_bed(n, rng)
    y /= np.abs(y).max() * 0.7                                    # 북이 칠 때만 테이프처럼 눌린다
    return np.tanh(y)


def make_tapestop(happy, bpm, seconds=1.9):
    """밝은 곡 첫 부분이 테이프 멈추듯 늘어지며 꺼진다."""
    n = int(seconds * SR)
    t = np.arange(n) / n
    rate = (1.0 - t) ** 1.6
    pos = np.cumsum(rate)
    i0 = np.floor(pos).astype(np.int64); f = (pos - i0)[:, None]
    y = happy[i0 % len(happy)] * (1 - f) + happy[(i0 + 1) % len(happy)] * f
    # 느려질수록 둔해지게: 구간마다 저역통과를 낮춘다
    out = np.zeros_like(y); seg = n // 12
    for k in range(12):
        cut = 9000.0 * (1 - k / 12.0) ** 2 + 300.0
        w = np.zeros(n); a, b = k * seg, n if k == 11 else (k + 1) * seg
        w[a:b] = 1.0
        w = np.convolve(w, np.hanning(1024) / np.hanning(1024).sum(), "same")
        out += band(y, None, cut) * w[:, None]
    out *= ((1.0 - t) ** 0.5)[:, None]
    return np.concatenate([out, np.zeros((int(0.15 * SR), 2))])


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("out")
    ap.add_argument("--src", default=None)
    ap.add_argument("--bpm", type=float, default=126.0)
    ap.add_argument("--semitones", type=float, default=-6.0)
    ap.add_argument("--seed", type=int, default=1206)
    a = ap.parse_args()
    assert a.semitones < 0, "--semitones 는 음수 (내리는 반음 수)"
    os.makedirs(a.out, exist_ok=True)
    rng = np.random.default_rng(a.seed)
    composed = a.src is None
    happy = render_song(a.bpm, a.seed) if composed else load(a.src)
    if composed:
        save(os.path.join(a.out, "mart_bgm_happy.wav"), happy)
    low = lower(happy, a.bpm, a.semitones, a.seed, composed)
    save(os.path.join(a.out, "mart_bgm_lowpitch.wav"), make_lowpitch(low, rng))
    save(os.path.join(a.out, "mart_bgm_chase.wav"), make_chase(low, a.bpm, rng, a.semitones))
    save(os.path.join(a.out, "mart_bgm_tapestop.wav"), make_tapestop(happy, a.bpm))


if __name__ == "__main__":
    main()
