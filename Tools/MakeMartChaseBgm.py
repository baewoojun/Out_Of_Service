"""신나는 마트 BGM 을 음높이를 낮춰 '괴물이 쫓아올 때' 기괴한 BGM 으로 만든다. (마트 추격 BGM 용)

실행:  python -I Tools/MakeMartChaseBgm.py <출력 폴더> [--src 밝은곡.wav --bpm 126] [--semitones -6] [--seed 1206]
       --src 를 안 주면 이 스크립트가 직접 만든 밝은 마트 곡(16마디, 126BPM, 다장조)을 쓴다. 남의 곡을 베낀 것이 아닌 새로 지은 곡.
       --src 를 주면 그 곡을 같은 방식으로 처리한다 (44.1kHz 16bit WAV. mp3 는 먼저 WAV 로 풀 것). --bpm 을 주면 북·심장 소리가 박자에 맞는다.
                   곡은 첫 박에서 시작해 마디 단위로 끝나게 잘라서 넣을 것 (Tools/PrepareMonsterBgm.py cut). 넣은 길이 그대로 반복된다.
                   음 낮추기는 ffmpeg 의 rubberband 필터를 쓰고 (음질이 좋음), ffmpeg 가 없으면 내장 방식(wsola)으로 한다.
       --semitones : 몇 반음 내릴지 (기본 -6). 빠르기는 그대로 두고 음만 내린다. -12 면 한 옥타브 (목소리가 아주 굵어짐).
       --drums 0.7 : 추격 북·드론의 크기 (기본 1.0). 곡과 목소리를 더 앞에 두려면 낮춘다.
       --glitch 1  : 고장 난 방송 효과를 넣는다 (0 = 없음, 1 = 기본, 2 = 더 자주). 박자에 맞춰 들어가고 어디에 들어갔는지 출력한다.
                     · 치지직: 접촉 불량 같은 잡음이 터지며 곡이 순간 끊기거나 묻힘
                     · 역재생: 한두 박이 거꾸로 재생됨
                     · 판 튐: 짧은 조각이 여러 번 되풀이됨
                     · 되감기: 앞의 한 마디가 거꾸로 빠르게 감기는 소리
       --thick 1   : 굵은 목소리를 살린다. 낡은 스피커가 저음을 깎지 않게 하고 목소리의 몸통(120~450Hz)을 키운다.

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
import subprocess
import tempfile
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


def cband(x, lo, hi, order=2):
    """반복되는 소리용 band: 끝부분을 앞에 붙여 걸러서 반복 지점에 필터가 새로 시작하는 턱이 생기지 않게 한다."""
    pad = min(len(x), SR)
    return band(np.concatenate([x[-pad:], x]), lo, hi, order)[pad:]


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
    y = cband(L.buf, 30, None)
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


def rubberband(x, ratio):
    """ffmpeg rubberband 로 빠르기는 그대로 두고 음만 ratio 배. 반복 지점이 이어지도록 세 번 이어 붙여 처리하고 가운데를 쓴다."""
    n = len(x)
    with tempfile.TemporaryDirectory() as d:
        a, b = os.path.join(d, "a.wav"), os.path.join(d, "b.wav")
        with wave.open(a, "wb") as w:
            w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
            w.writeframes((np.clip(np.tile(x, (3, 1)) * 0.9, -1, 1) * 32767.0).astype("<i2").tobytes())
        r = subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", a, "-af", f"rubberband=pitch={ratio:.6f}:pitchq=quality",
                            "-ar", str(SR), "-c:a", "pcm_s16le", b], capture_output=True, text=True)
        if r.returncode != 0:
            raise RuntimeError(r.stderr.strip()[:200])
        y = load(b)
    assert abs(len(y) - 3 * n) < SR // 10, (len(y), 3 * n)
    return y[n:2 * n] / 0.9


def bass_hz(x):
    """곡에서 가장 센 저음(35~110Hz)을 찾아 드론의 바탕음으로 쓴다 (20~40Hz 로 옥타브를 내림)."""
    f, p = signal.welch(x.mean(axis=1), SR, nperseg=32768)
    sel = (f > 35) & (f < 110)
    b = float(f[sel][np.argmax(p[sel])])
    while b > 40.0:
        b /= 2.0
    return b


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


def store_speaker(x, drive=2.2, thick=False):
    """낡은 매장 천장 스피커: 중역만 남기고 찌그러뜨린 것 + 둔한 원음 조금 + 깨끗한 저음."""
    if thick:                                                        # 굵은 목소리: 저음을 깎지 않고 몸통을 더한다
        mid = np.tanh(cband(x, 90, 3000) * drive) / np.tanh(drive)
        return 0.7 * mid + 0.3 * cband(x, None, 4000) + 0.55 * cband(x, None, 130) + 0.6 * cband(x, 120, 450)
    mid = np.tanh(cband(x, 220, 3600) * drive) / np.tanh(drive)
    return 0.75 * mid + 0.3 * cband(x, None, 4500) + 0.55 * cband(x, None, 130)


# ---------------------------------------------------------------- 고장 난 방송 (역재생 · 판 튐 · 되감기 · 치지직)
def _xf(y, a, seg, k=220):
    """seg 를 y[a:] 자리에 넣되 양 끝을 5ms 겹쳐 틱 소리가 안 나게 한다."""
    n = len(seg); k = min(k, n // 4)
    w = np.ones(n); w[:k] = np.linspace(0, 1, k); w[-k:] = np.linspace(1, 0, k)
    y[a:a + n] = y[a:a + n] * (1 - w[:, None]) + seg * w[:, None]


def glitch_song(x, bpm, rng, amount):
    """곡 자체를 망가뜨린다. 돌려주는 events = (시작 표본, 길이 표본, 종류)."""
    n = len(x); beat = 60.0 / bpm * SR; beats = int(round(n / beat))
    y = x.copy(); events = []; used = np.zeros(beats + 8, bool)
    used[:2] = True; used[beats - 1:] = True                         # 반복이 시작되는 자리와 끝은 건드리지 않는다

    total = int(round(3 * amount)) + int(round(2 * amount)) + int(round(1 * amount))
    zones = list(rng.permutation(max(1, total)))                     # 곡 전체에 고르게 퍼지도록 구역을 하나씩 나눠 준다

    def take(length, need_before=0):
        free = [b for b in range(need_before, beats - length) if not used[max(0, b - 1):b + length + 1].any()]
        if not free:
            return None
        z = zones.pop() if zones else 0
        lo, hi = beats * z / max(1, total), beats * (z + 1) / max(1, total)
        cand = [b for b in free if lo <= b < hi] or free
        b = int(rng.choice(cand)); used[b:b + length] = True
        return b

    def at(b):
        return int(round(b * beat))

    for length in [2, 1, 2, 1][:int(round(3 * amount))]:             # 역재생
        b = take(length)
        if b is None:
            continue
        a, m = at(b), at(b + length) - at(b)
        _xf(y, a, x[a:a + m][::-1].copy())
        events.append((a, m, "역재생"))
    for _i in range(int(round(2 * amount))):                         # 판 튐: 1/4박 조각을 6번
        b = take(2)
        if b is None:
            continue
        a = at(b); sl = int(beat / 4); piece = x[a:a + sl].copy()
        piece[:64] *= np.linspace(0, 1, 64)[:, None]; piece[-64:] *= np.linspace(1, 0, 64)[:, None]
        reps = 6
        _xf(y, a, np.tile(piece, (reps, 1)))
        events.append((a, sl * reps, "판 튐"))
    for _i in range(int(round(1 * amount))):                         # 되감기: 앞의 4박이 1박 동안 거꾸로 빠르게
        b = take(1, need_before=6)
        if b is None:
            continue
        a, m = at(b), at(b + 1) - at(b)
        src = x[a - 4 * m:a][::-1]
        idx = np.linspace(0, len(src) - 1, m)
        i0 = np.floor(idx).astype(np.int64); f = (idx - i0)[:, None]
        seg = src[i0] * (1 - f) + src[np.minimum(i0 + 1, len(src) - 1)] * f
        _xf(y, a, seg * 0.8)
        events.append((a, m, "되감기"))
    return y, events


def static_layer(n, bpm, rng, events, amount):
    """치지직: (잡음 층, 곡에 곱할 크기 곡선). 곡이 망가지는 순간 앞과, 혼자 터지는 자리에 들어간다."""
    beat = 60.0 / bpm * SR; beats = int(round(n / beat))
    out = np.zeros((n, 2)); duck = np.ones(n); marks = []

    def burst(a, m, gain, drop):
        a = int(a) % n; m = int(m)
        t = np.arange(m) / SR
        gate = (rng.random(m // 180 + 2) > 0.35).astype(float)       # 불규칙하게 끊기는 문 (지직-지-지직)
        g = np.repeat(gate, 180)[:m]
        g = np.convolve(g, np.ones(40) / 40, "same")
        ns = band(rng.standard_normal((m, 2)), 1400, 9000) * g[:, None]
        buzz = signal.square(2 * np.pi * 60 * t) * 0.18 * g          # 전기 '지잉'
        pops = np.zeros(m); pops[rng.integers(0, m, max(2, m // 2500))] = rng.uniform(-1, 1, max(2, m // 2500))
        seg = (ns * 0.5 + buzz[:, None] + band(pops, 800, None)[:, None] * 1.5) * gain
        k = min(200, m // 4); seg[:k] *= np.linspace(0, 1, k)[:, None]; seg[-k:] *= np.linspace(1, 0, k)[:, None]
        idx = (a + np.arange(m)) % n
        out[idx] += seg
        d = np.ones(m) * drop; d[:k] = np.linspace(1, drop, k); d[-k:] = np.linspace(drop, 1, k)
        duck[idx] = np.minimum(duck[idx], d)

    for a, m, kind in events:                                        # 망가지기 직전의 짧은 '칙'
        burst(a - int(0.07 * SR), int(0.09 * SR), 0.5, 0.6)
    count = int(round(4 * amount))
    busy = [(a - beat, a + m + beat) for a, m, _k in events]
    for i in range(count):                                           # 혼자 터지는 치지직: 구역마다 하나, 8분음 자리
        lo, hi = max(3, int(beats * 2 * i / count)), max(4, int(beats * 2 * (i + 1) / count) - 2)
        b = None
        for _try in range(30):
            c = rng.integers(lo, max(lo + 1, hi)) / 2.0
            if not any(s0 <= c * beat <= s1 for s0, s1 in busy):
                b = c
                break
        if b is None:
            continue
        m = int(rng.uniform(0.18, 0.65) * SR)
        busy.append((b * beat - beat, b * beat + m + beat))
        drop = 0.05 if i % 2 == 0 else 0.45                          # 절반은 곡이 아예 끊긴다
        burst(b * beat, m, 0.6, drop)
        marks.append((int(b * beat), m, "치지직" + (" (곡 끊김)" if drop < 0.1 else "")))
    return out, duck, marks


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
    L.buf += (cband(drone, None, 420) * swell * 0.11)[:, None]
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
    hiss = cband(rng.standard_normal((n, 2)), 2500, 9000) * 0.006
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
    try:
        return rubberband(src, 1.0 / r)
    except Exception as e:                                           # ffmpeg 가 없거나 rubberband 가 빠진 빌드
        print("rubberband 를 못 써서 내장 방식으로 처리:", e)
        return resample_to(wsola(src, r), len(src))


def make_lowpitch(low, rng):
    return warp(low, tape_wobble(len(low), rng, 0.8, sags=2))


def make_chase(low, bpm, rng, semitones, composed=True, thick=False, drums=1.0, glitch=0.0):
    n = len(low)
    x = warp(low, tape_wobble(n, rng, 1.0, sags=3))
    events = []
    if glitch > 0:
        x, events = glitch_song(x, bpm, rng, glitch)
    ghost = 0.36 * shift_cents(x, -45.0) + 0.22 * shift_cents(np.roll(x, int(0.021 * SR), axis=0), 30.0)
    x = store_speaker(x + ghost[:, ::-1], thick=thick)
    x = reverb(x, rng)
    x = x / np.abs(x).max()
    if composed:
        base = hz(24, semitones * 100.0) if semitones > -9 else hz(36, semitones * 100.0)     # 낮춘 곡의 으뜸음 (저음)
    else:
        base = bass_hz(low)
    y = 0.8 * x
    if glitch > 0:
        static, duck, marks = static_layer(n, bpm, rng, events, glitch)
        y = y * duck[:, None] + static * 0.55
        for a, m, kind in sorted(events + marks):
            print(f"  {a / SR:6.2f}s  {m / SR:.2f}s  {kind}")
    y = y + drums * chase_layers(n, bpm, rng, base) + noise_bed(n, rng)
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
    ap.add_argument("--thick", type=int, default=0)
    ap.add_argument("--drums", type=float, default=1.0)
    ap.add_argument("--glitch", type=float, default=0.0)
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
    save(os.path.join(a.out, "mart_bgm_chase.wav"), make_chase(low, a.bpm, rng, a.semitones, composed, bool(a.thick), a.drums, a.glitch))
    save(os.path.join(a.out, "mart_bgm_tapestop.wav"), make_tapestop(happy, a.bpm))


if __name__ == "__main__":
    main()
