"""뒤틀린 놀이공원 음악: 폐장한 롯데월드 맵에 내내 깔리는 배경 BGM. 새로 지은 회전목마풍 왈츠를 느리고 어긋나게 만든다.

실행:  python -I Tools/MakeParkWaltzBgm.py <출력.wav> [--seed 1206] [--bpm 66] [--semitones -3] [--glitch 0.7] [--clean 밝은판.wav]
       --bpm       : 최종 빠르기 (4분음 기준, 기본 66 = 한 마디 2.7초). 느릴수록 더 늘어진다.
       --semitones : 테이프를 늦춘 것처럼 전체를 몇 반음 내릴지 (기본 -3)
       --glitch    : 역재생·판 튐·되감기·치지직의 양 (0 = 없음, 기본 0.7). 배경음이라 추격 BGM 보다 드물게 넣는다.
       --parade    : 퍼레이드 악대의 양 (0 = 없음, 기본 1). 작은북과 굴림, 큰북, 심벌, 금관, 피콜로, 호루라기가 A·B 구간에 들어가고
                     오르골만 남는 A' 에서는 작은북이 멀어지듯 사라진다.
       --clean     : 망가뜨리기 전의 왈츠(같은 빠르기)도 따로 저장 (비교용)
       남의 곡을 쓰지 않는다. 멜로디·화음 모두 이 스크립트 안에 있다 (가단조 3/4박, 40마디).

곡 구성 (40마디, 끊김 없이 반복):
   1~ 4  오르골 혼자. 태엽을 감은 것처럼 느리게 시작해 제 빠르기로 올라온다
   5~20  A: 증기 오르간(칼리오페) 멜로디 + 쿵-짝-짝 반주. 단조 왈츠. 호루라기와 팡파르로 시작해 악대(북·금관)가 붙는다
  21~28  B: 잠깐 밝아지는 장조 (억지로 웃는 느낌) + 글로켄 아르페지오. 악대가 다 같이 연주
  29~36  A': 오르골 혼자. 음이 가끔 빠지고 박자가 흔들린다. 작은북이 멀어지며 사라진다
  37~40  태엽이 풀리듯 느려지며 음이 처지다가 멈춘다 → 1마디로 이어짐

망가뜨리는 순서:
  1. 테이프 감속 (빠르게 연주한 것을 늦춰서 음과 음색이 낮고 둔해짐) + 악기마다 음정이 조금씩 틀림
  2. 고장: 가운데 구간에 역재생·판 튐·되감기
  3. 태엽: 처음과 끝에서 빠르기와 음높이가 같이 변함
  4. 출렁임(wow/flutter) + 음이 확 처지는 순간들
  5. 멀리 있는 공원 스피커 (중역만) + 건물에 맞고 돌아오는 메아리 + 긴 잔향
  6. 텅 빈 공원: 바람, 낮은 드론, 멀리서 쇠가 우는 소리, 종, 테이프 잡음, 치지직
"""
import argparse
import os
import sys

import numpy as np
from scipy import signal

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import MakeMartChaseBgm as M  # noqa: E402  (Loop/band/cband/warp/tape_wobble/reverb/glitch_song/static_layer/noise_bed/save)

SR = M.SR
_ = None
BARS = 40

AM, E7, DM, C, G7, F = "Am", "E7", "Dm", "C", "G7", "F"
CHORD = {AM: (57, 60, 64), E7: (56, 59, 62, 64), DM: (57, 62, 65), C: (55, 60, 64), G7: (55, 59, 62, 65), F: (57, 60, 65)}
BASS = {AM: (45, 40), E7: (40, 47), DM: (38, 45), C: (48, 43), G7: (43, 50), F: (41, 48)}     # (1박 근음, 다음 마디 5도)

A_CH = [AM, AM, E7, E7, E7, E7, AM, AM, DM, DM, AM, AM, E7, E7, AM, AM]
A_MEL = [[76, _, 81], [84, 83, 81], [80, _, 76], [74, 76, 80], [83, _, 80], [77, 76, 74], [76, _, 72], [69, _, _],
         [77, _, 81], [86, 84, 81], [84, _, 81], [76, 72, 76], [80, 83, 86], [88, _, 86], [84, 83, 81], [81, _, 76]]
B_CH = [C, C, G7, G7, F, DM, E7, E7]
B_MEL = [[79, _, 84], [88, 86, 84], [86, _, 83], [79, 81, 83], [84, _, 81], [77, 81, 86], [88, _, 80], [83, 80, 76]]
A2_CH = [AM, AM, DM, DM, AM, E7, AM, AM]
A2_MEL = [[76, _, 81], [84, 83, 81], [77, _, 81], [86, 84, 81], [84, _, 81], [80, 76, 74], [72, _, 71], [69, _, _]]
OUT_CH = [AM, AM, AM, AM]
OUT_MEL = [[81, _, _], [76, _, _], [72, _, _], [69, _, _]]
INTRO, SEC_A, SEC_B, SEC_A2, OUTRO = 0, 4, 20, 28, 36            # 각 구간이 시작하는 마디


# ---------------------------------------------------------------- 악기
def calliope(f, sec, rng):
    """증기 오르간: 숨소리 섞인 피리. 음이 아래에서 미끄러져 올라오고 음정이 조금씩 틀린다."""
    t = M.tt(sec + 0.1)
    off = rng.uniform(-14, 10)
    cents = off - 45.0 * np.exp(-t / 0.05)
    ph = 2 * np.pi * np.cumsum(f * 2.0 ** (cents / 1200.0)) / SR
    y = np.sin(ph) + 0.28 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph) + 0.05 * np.sin(5 * ph)
    y *= 1.0 + 0.08 * np.sin(2 * np.pi * 4.6 * t + rng.random() * 6)
    breath = M.band(rng.standard_normal(len(t)), max(300.0, f * 1.5), min(9000.0, f * 5)) * 0.10
    return M.fade(y + breath, 0.035, 0.09)


def musicbox(f, rng):
    """오르골 빗살: 금속성 배음, 긴 울림. 가끔 한 음이 심하게 틀려 있다."""
    t = M.tt(2.6)
    f = f * 2.0 ** ((rng.uniform(-18, 18) + (-55.0 if rng.random() < 0.08 else 0.0)) / 1200.0)
    y = np.sin(2 * np.pi * f * t) * np.exp(-t / 0.9)
    y += 0.42 * np.sin(2 * np.pi * 3.01 * f * t) * np.exp(-t / 0.35)
    y += 0.16 * np.sin(2 * np.pi * 5.43 * f * t) * np.exp(-t / 0.12)
    y += 0.3 * M.band(rng.standard_normal(len(t)), 2500, None) * np.exp(-t / 0.004)      # 빗살이 튕기는 '틱'
    return M.fade(y, 0.001, 0.2)


def reed(f, sec):
    """낡은 리드 오르간(아코디언) 화음: 두 리드가 어긋나 떨린다."""
    t = M.tt(sec + 0.1)
    y = np.zeros(len(t))
    for det in (-9.0, 7.0):
        ph = 2 * np.pi * f * 2.0 ** (det / 1200.0) * t
        y += sum(np.sin(k * ph) / k for k in range(1, 9))
    return M.fade(M.band(y, None, 1900), 0.02, 0.1)


def tuba(f, sec):
    t = M.tt(sec + 0.1)
    y = np.sin(2 * np.pi * f * t) + 0.5 * np.sin(4 * np.pi * f * t) + 0.22 * np.sin(6 * np.pi * f * t)
    return M.fade(y * (0.7 + 0.3 * np.exp(-t / 0.2)), 0.03, 0.1)


def bell(f):
    """멀리서 울리는 낮은 종."""
    t = M.tt(6.0)
    y = sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t / d)
            for r, a, d in ((0.5, 0.5, 3.2), (1.0, 1.0, 2.6), (1.19, 0.6, 2.0), (1.5, 0.4, 1.6), (2.0, 0.45, 1.2), (2.74, 0.25, 0.8), (4.07, 0.12, 0.5)))
    return M.fade(y, 0.002, 0.5)


def groan(rng):
    """멀리서 쇠가 우는 소리: 낮은 음이 천천히 처진다."""
    t = M.tt(3.2)
    f0 = rng.uniform(95, 140)
    ph = 2 * np.pi * np.cumsum(f0 * (1.0 - 0.22 * (t / t[-1]) ** 1.5) * (1 + 0.01 * np.sin(2 * np.pi * 7 * t))) / SR
    y = sum(np.sin(k * ph + rng.random() * 6) / k ** 0.8 for k in (1, 2.02, 2.97, 4.1, 5.3))
    env = np.clip(t / 0.5, 0, 1) * np.clip((t[-1] - t) / 1.2, 0, 1)
    return M.band(y * env, 80, 1400)


def brass(f, sec, rng):
    """트럼펫·트롬본: 밝은 배음, 또렷한 시작, 조금 뒤에 붙는 떨림."""
    t = M.tt(sec + 0.1)
    vib = 1.0 + 0.004 * np.sin(2 * np.pi * 5.5 * t) * np.clip((t - 0.18) / 0.2, 0, 1)
    ph = 2 * np.pi * np.cumsum(f * 2.0 ** (rng.uniform(-10, 8) / 1200.0) * vib) / SR
    y = sum(np.sin(k * ph) / k ** 0.85 for k in range(1, 11))
    y *= 0.75 + 0.25 * np.exp(-t / 0.08)
    return M.fade(M.band(y, None, 3600), 0.022, 0.08)


def piccolo(f, sec, rng, trill=False):
    t = M.tt(sec + 0.08)
    ff = np.full(len(t), f)
    if trill:                                                      # 한 음 위와 빠르게 오가는 꾸밈
        ff = np.where(signal.square(2 * np.pi * 11 * t) > 0, f, f * 2 ** (2 / 12.0))
    ph = 2 * np.pi * np.cumsum(ff * (1.0 + 0.005 * np.sin(2 * np.pi * 6 * t))) / SR
    y = np.sin(ph) + 0.2 * np.sin(2 * ph) + 0.05 * M.band(rng.standard_normal(len(t)), 3000, 9000)
    return M.fade(y, 0.02, 0.06)


def roll(rng, sec):
    """작은북 굴림: 잘게 이어 치며 점점 커진다."""
    n = int(sec * SR); y = np.zeros(n + int(0.3 * SR))
    hits = int(sec * 26)
    for i in range(hits):
        h = M.snare(rng)
        a = int(i * n / hits)
        y[a:a + len(h)] += h * (0.25 + 0.75 * (i / max(1, hits - 1)) ** 1.5)
    return y


def cymbal(rng):
    t = M.tt(1.8)
    y = M.band(rng.standard_normal(len(t)), 3000, 12000) * np.exp(-t / 0.5)
    y += 0.3 * sum(np.sin(2 * np.pi * f * t + rng.random() * 6) for f in (3170, 4230, 5410, 6890)) * np.exp(-t / 0.35)
    return M.fade(y, 0.001, 0.3)


def whistle_blast(sec, rng):
    """악대장의 호루라기: 떨리는 높은 음."""
    t = M.tt(sec)
    ph = 2 * np.pi * np.cumsum(2850.0 * (1 + 0.035 * signal.square(2 * np.pi * 38 * t))) / SR
    return M.fade(np.sin(ph) + 0.25 * M.band(rng.standard_normal(len(t)), 2000, 8000), 0.006, 0.03)


# ---------------------------------------------------------------- 왈츠 연주
def render_waltz(bpm, rng, parade=1.0):
    beat = 60.0 / bpm * SR
    L = M.Loop(int(round(BARS * 3 * beat)))

    def at(bar, b, jitter=0.0):
        return (bar * 3 + b) * beat + rng.normal(0, jitter) * SR

    def melody(rows, start):
        """[(마디, 박, 음, 길이(박))] : None 은 앞 음을 잇는다."""
        notes = []
        for i, row in enumerate(rows):
            for b, m in enumerate(row):
                if m is None:
                    if notes:
                        notes[-1][3] += 1
                else:
                    notes.append([start + i, b, m, 1])
        return notes

    def oompah(chords, start, gain=1.0):
        for i, ch in enumerate(chords):
            bar = start + i
            L.add(at(bar, 0), tuba(M.hz(BASS[ch][i % 2]), 0.9 * 60.0 / bpm), 0.34 * gain, 0.0)
            for b in (1, 2):
                for k, m in enumerate(CHORD[ch]):
                    L.add(at(bar, b, 0.006), reed(M.hz(m), 0.5 * 60.0 / bpm), 0.035 * gain, (-0.45, -0.15, 0.2, 0.45)[k])

    # 1~4: 오르골 혼자
    for bar, b, m, d in melody(A_MEL[:4], INTRO):
        L.add(at(bar, b, 0.012), musicbox(M.hz(m + 12), rng), 0.30, rng.uniform(-0.3, 0.3))
    # 5~20: A
    oompah(A_CH, SEC_A)
    for bar, b, m, d in melody(A_MEL, SEC_A):
        L.add(at(bar, b), calliope(M.hz(m), d * 0.93 * 60.0 / bpm, rng), 0.20, -0.1)
        if b == 0:
            L.add(at(bar, b, 0.01), musicbox(M.hz(m + 12), rng), 0.14, 0.4)
    # 21~28: B (잠깐 밝게)
    oompah(B_CH, SEC_B, 1.1)
    for bar, b, m, d in melody(B_MEL, SEC_B):
        L.add(at(bar, b), calliope(M.hz(m), d * 0.93 * 60.0 / bpm, rng), 0.20, -0.1)
        L.add(at(bar, b), calliope(M.hz(m - (3 if m % 12 in (0, 7, 2, 5) else 4)), d * 0.9 * 60.0 / bpm, rng), 0.09, 0.25)   # 3도 아래 화음
    for i, ch in enumerate(B_CH):
        tones = [m + 24 for m in CHORD[ch][:3]]
        for k in range(6):
            L.add(at(SEC_B + i, k * 0.5, 0.008), M.glock(M.hz((tones + tones[::-1])[k])), 0.045, 0.5)
    # 29~36: A' 오르골 혼자, 음이 가끔 빠진다
    for i, ch in enumerate(A2_CH):
        L.add(at(SEC_A2 + i, 0), tuba(M.hz(BASS[ch][0] - 12), 2.6 * 60.0 / bpm), 0.16, 0.0)
    for bar, b, m, d in melody(A2_MEL, SEC_A2):
        if rng.random() < 0.15 and b != 0:
            continue
        L.add(at(bar, b, 0.02), musicbox(M.hz(m + 12), rng), 0.30, rng.uniform(-0.3, 0.3))
        if rng.random() < 0.3:
            L.add(at(bar, b, 0.02) + 0.5 * beat, musicbox(M.hz(m), rng), 0.10, rng.uniform(-0.5, 0.5))      # 헛도는 낮은 음
    # 퍼레이드 악대
    if parade > 0:
        g = parade
        beat_s = 60.0 / bpm

        def drums(start, bars, level, rolls):
            for i in range(bars):
                bar = start + i
                L.add(at(bar, 0), M.kick(52.0, 55.0, 0.3), 0.5 * g * level, 0.0)                 # 큰북
                for b in (1, 2):
                    L.add(at(bar, b, 0.004), M.snare(rng), 0.13 * g * level, 0.2)                 # 작은북 짝-짝
                if i % 2 == 1:
                    L.add(at(bar, 2.5, 0.004), M.snare(rng), 0.08 * g * level, 0.2)
                if i in rolls:
                    L.add(at(bar, 1.5), roll(rng, 1.45 * beat_s), 0.12 * g * level, 0.2)          # 다음 소절로 넘어가는 굴림

        drums(SEC_A, 16, 1.0, (3, 7, 11, 15))
        drums(SEC_B, 8, 1.15, (3, 7))
        for bar in (SEC_A, SEC_A + 8, SEC_B, SEC_B + 2, SEC_B + 4, SEC_B + 6):
            L.add(at(bar, 0), cymbal(rng), 0.10 * g, -0.3)
        # A' 로 넘어가면 악대가 멀어진다: 작은북만 남아 점점 작아짐
        for i in range(6):
            fade_out = (1.0 - i / 6.0) ** 2
            for b in (1, 2):
                L.add(at(SEC_A2 + i, b, 0.006), M.snare(rng), 0.07 * g * fade_out, 0.5)
        # 금관: A 뒤 절반은 멜로디를 한 옥타브 아래로 겹치고, B 는 3도 화음까지 다 같이
        for bar, b, m, d in melody(A_MEL, SEC_A):
            if bar >= SEC_A + 8:
                L.add(at(bar, b), brass(M.hz(m - 12), d * 0.9 * beat_s, rng), 0.085 * g, 0.3)
        for bar, b, m, d in melody(B_MEL, SEC_B):
            L.add(at(bar, b), brass(M.hz(m - 12), d * 0.9 * beat_s, rng), 0.10 * g, 0.3)
            L.add(at(bar, b), brass(M.hz(m - 12 - (3 if m % 12 in (0, 7, 2, 5) else 4)), d * 0.88 * beat_s, rng), 0.06 * g, -0.3)
        for i, ch in enumerate(A_CH + B_CH):                                                      # 트롬본: 마디마다 길게 받치는 음
            L.add(at(SEC_A + i, 0), brass(M.hz(BASS[ch][0] + 12), 2.6 * beat_s, rng), 0.05 * g, -0.45)
        # 팡파르: A 와 B 로 들어가기 직전의 올라가는 세 음
        for bar, tones in ((SEC_A - 1, (64, 69, 72)), (SEC_B - 1, (67, 72, 76))):
            for k, m in enumerate(tones):
                L.add(at(bar, 1.5 + 0.5 * k), brass(M.hz(m), 0.42 * beat_s, rng), 0.12 * g, 0.1)
                L.add(at(bar, 1.5 + 0.5 * k), M.snare(rng), 0.10 * g, 0.2)
        # 호루라기: 삑- 삑!
        for bar, b, sec in ((SEC_A - 2, 2.0, 0.5), (SEC_A - 1, 0.0, 0.22), (SEC_A - 1, 0.5, 0.22), (SEC_B - 1, 0.0, 0.3)):
            L.add(at(bar, b), whistle_blast(sec * beat_s * 1.4, rng), 0.05 * g, 0.5)
        # 피콜로: B 에서 화음 꼭대기 음을 떨며 장식
        for i, ch in enumerate(B_CH):
            top = CHORD[ch][-1] + 24
            L.add(at(SEC_B + i, 0), piccolo(M.hz(top), 1.8 * beat_s, rng, trill=(i % 2 == 0)), 0.035 * g, -0.5)
            L.add(at(SEC_B + i, 2), piccolo(M.hz(top + (3 if i % 2 else -2)), 0.8 * beat_s, rng), 0.03 * g, -0.5)

    # 37~40: 풀리는 태엽
    for bar, b, m, d in melody(OUT_MEL, OUTRO):
        L.add(at(bar, b, 0.02), musicbox(M.hz(m + 12), rng), 0.30, 0.0)
        L.add(at(bar, 1.5, 0.03), musicbox(M.hz(m), rng), 0.13, 0.3)
    y = M.cband(L.buf, 35, None)
    y /= np.abs(y).max() * 0.9
    return np.tanh(y)


# ---------------------------------------------------------------- 태엽: 처음과 끝의 빠르기 변화
def clockwork(x, bpm, slow=0.42, wind_down_bars=3.6, wind_up_bars=1.4):
    """끝에서 slow 배까지 느려지고(음도 같이 처짐) 처음에 다시 올라온다. 길이가 조금 늘어난다."""
    n = len(x); bar = 3 * 60.0 / bpm * SR
    p = np.arange(n, dtype=np.float64)
    down = np.clip((p - (n - wind_down_bars * bar)) / (wind_down_bars * bar), 0, 1)
    up = np.clip(1.0 - p / (wind_up_bars * bar), 0, 1)
    ease = lambda u: u * u * (3 - 2 * u)
    rate = 1.0 - (1.0 - slow) * np.maximum(ease(down), ease(up))
    tau = np.concatenate([[0.0], np.cumsum(1.0 / rate)])          # 원래 위치 p 가 나오는 출력 시각
    m = int(tau[-1])
    pos = np.interp(np.arange(m), tau, np.arange(n + 1))
    i0 = np.floor(pos).astype(np.int64); f = (pos - i0)[:, None]
    y = x[i0 % n] * (1 - f) + x[(i0 + 1) % n] * f
    # 멈추기 직전에는 소리도 잦아든다
    k = int(0.9 * bar)
    y[-k:] *= np.linspace(1, 0.25, k)[:, None]
    y[:k // 2] *= np.linspace(0.25, 1, k // 2)[:, None]
    return y


# ---------------------------------------------------------------- 텅 빈 공원
def periodic(n, rng, lo_hz, hi_hz, count):
    """반복 길이에 정수 번 들어가는 느린 사인 여러 개의 합 (0~1). 반복해도 이어진다."""
    t = np.arange(n) / n; dur = n / SR
    y = np.zeros(n)
    for _i in range(count):
        cyc = max(1, int(round(rng.uniform(lo_hz, hi_hz) * dur)))
        y += np.sin(2 * np.pi * (cyc * t + rng.random()))
    y = (y - y.min()) / (y.max() - y.min())
    return y


def wind(n, rng):
    gust = periodic(n, rng, 0.02, 0.12, 5) ** 2
    low = M.cband(rng.standard_normal((n, 2)), 120, 700) * (0.35 + 0.65 * gust)[:, None]
    howl = M.cband(rng.standard_normal((n, 2)), 700, 1500) * (periodic(n, rng, 0.03, 0.2, 4) ** 4)[:, None]
    return low * 0.04 + howl * 0.016


def drone(n, rng, base):
    y = np.zeros(n)
    for f, a in ((base, 1.0), (base * 2 ** (1 / 12), 0.6), (base * 1.5, 0.3), (base * 2, 0.25)):
        cyc = round(f * n / SR)
        ph = 2 * np.pi * cyc * np.arange(n) / n
        y += a * (np.sin(ph) + 0.25 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph))
    return M.cband(y, None, 260) * (0.5 + 0.5 * periodic(n, rng, 0.01, 0.05, 3)) * 0.03


def park_beds(n, bpm, rng, base):
    L = M.Loop(n)
    bar = 3 * 60.0 / bpm * SR
    L.buf += wind(n, rng)
    L.buf += drone(n, rng, base)[:, None]
    for b in (SEC_A, SEC_A2):                                      # 구간이 바뀔 때 멀리서 종
        L.add(b * bar + 2 * bar, bell(M.hz(45)), 0.055, rng.uniform(-0.4, 0.4))
    for b in (11.3, 24.6, 33.2):                                   # 쇠가 우는 소리
        L.add(b * bar + 2 * bar, groan(rng), 0.035, rng.uniform(-0.7, 0.7))
    return L.buf


def echo(x, seconds, gain):
    return x + gain * M.cband(np.roll(x, int(seconds * SR), axis=0), 300, 2200)[:, ::-1]


# ---------------------------------------------------------------- 조립
def make(bpm, semitones, glitch, seed, parade=1.0):
    rng = np.random.default_rng(seed)
    r = 2.0 ** (-semitones / 12.0)
    fast = render_waltz(bpm * r, np.random.default_rng(seed), parade)
    n0 = int(round(BARS * 3 * 60.0 / bpm * SR))
    clean = M.resample_to(fast, n0)                                # 테이프 감속: 음과 음색이 같이 낮아진다
    x = clean.copy()
    bar = 3 * 60.0 / bpm * SR
    events = []
    if glitch > 0:                                                 # 고장은 가운데 구간(5~36마디)에만. 태엽 구간은 그대로 둔다
        a, b = int(SEC_A * bar), int(OUTRO * bar)
        mid, ev = M.glitch_song(x[a:b], bpm, rng, glitch)
        x[a:b] = mid
        events = [(a + s, m, k) for s, m, k in ev]
    x = clockwork(x, bpm)
    n = len(x)
    shift = n - n0                                                 # 태엽으로 늘어난 만큼 뒤 사건의 시각이 밀린다 (앞 1.4마디에서 대부분)
    x = M.warp(x, M.tape_wobble(n, rng, 1.3, sags=5))
    x = echo(echo(M.store_speaker(x, drive=1.6), 0.41, 0.26), 0.83, 0.13)
    x = M.reverb(x, rng, seconds=4.6, wet=0.5, dark=2200.0)
    x /= np.abs(x).max()
    y = 0.75 * x
    if glitch > 0:
        static, duck, marks = M.static_layer(n, bpm, rng, [], glitch * 0.9)
        y = y * np.maximum(duck, 0.25)[:, None] + static * 0.28
        up = int(round(1.4 * bar * (1 / 0.42 - 1) * 0.5))
        print("고장 효과 (대략의 시각):")
        for s, m, k in sorted([(s + up, m, k) for s, m, k in events] + marks):
            print(f"  {s / SR:6.1f}s  {m / SR:.2f}s  {k}")
    base = M.hz(33, semitones * 100.0)                             # 낮춘 곡의 으뜸음 (라 → 내려간 음)
    y = y + park_beds(n, bpm, rng, base) + M.noise_bed(n, rng) * 0.8
    y /= np.abs(y).max() * 0.8
    return np.tanh(y), clean, shift


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("out")
    ap.add_argument("--seed", type=int, default=1206)
    ap.add_argument("--bpm", type=float, default=66.0)
    ap.add_argument("--semitones", type=float, default=-3.0)
    ap.add_argument("--glitch", type=float, default=0.7)
    ap.add_argument("--parade", type=float, default=1.0)
    ap.add_argument("--clean", default=None)
    a = ap.parse_args()
    y, clean, _shift = make(a.bpm, a.semitones, a.glitch, a.seed, a.parade)
    M.save(a.out, y)
    if a.clean:
        M.save(a.clean, clean)


if __name__ == "__main__":
    main()
