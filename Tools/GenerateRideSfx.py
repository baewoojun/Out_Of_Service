"""매직아일랜드 놀이기구·혜성특급 탑승 효과음을 코드로 합성해 WAV 로 저장한다. (외부 음원 없음)

실행:  python -I Tools/GenerateRideSfx.py
출력:  Assets/Maps/LotteWorld/Sound/Resources/LotteWorldSfx/ride_*.wav
       MagicIslandRides.cs / CometExpressRide.cs 가 LotteWorldSfx.Clip("이름") 으로 불러 씀.

도구 함수(필터·저장 등)는 GenerateLotteWorldSfx.py 것을 그대로 씀.
_loop 파일은 이음매 없이 반복된다. 속도에 따른 음 높이·크기는 런타임(AudioSource.pitch/volume)에서 바꾼다.
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from GenerateLotteWorldSfx import (SR, t_axis, noise, onepole_lp, onepole_hp, resonator, env_exp, place,  # noqa: E402
                                   normalize, fade, save, loop_crossfade, creak)

rng = np.random.default_rng(1210)


def metal_hit(freq, decay=0.02, sec=0.25, q=30, amp=1.0):
    n = int(SR * sec)
    x = resonator(rng.standard_normal(n) * env_exp(n, 0.004, 0.0003), freq, q) * 4
    x += resonator(rng.standard_normal(n) * env_exp(n, 0.004, 0.0003), freq * 2.76, q * 1.3) * 2
    return x * np.exp(-np.arange(n) / SR / decay) * amp


# ---------------------------------------------------------------- 롤러코스터
def ride_chain_loop():
    """체인 리프트 '딸깍 딸깍' (안티롤백 걸쇠) + 체인 굴러가는 소리 + 모터. 2초, 초당 4번."""
    sec = 2.0
    n = int(SR * sec)
    t = t_axis(sec)
    x = np.zeros(n)
    for k in range(8):
        at = int(SR * (k / 4 + rng.uniform(-0.005, 0.005)))
        place(x, metal_hit(rng.uniform(1700, 2100), 0.03, 0.2, 25, 0.9), at, wrap=True)
        place(x, metal_hit(rng.uniform(420, 520), 0.05, 0.25, 10, 0.5), at, wrap=True)
    chain = onepole_lp(onepole_hp(noise(n), 300), 2500) * 0.25 * (0.7 + 0.3 * np.sin(2 * np.pi * 16 * t))
    motor = sum(a * np.sin(2 * np.pi * 50 * h * t + h) for h, a in [(1, 1.0), (2, 0.5), (3, 0.25)]) * 0.15
    return normalize(x + chain + motor, 0.75)


def ride_roll_loop():
    """쇠바퀴가 레일 위를 '우르르르' + 레일 이음매 '덜컹-덜컹'. 3초. 빠르면 pitch 를 올려 씀."""
    sec = 3.0
    n = int(SR * sec)
    t = t_axis(sec)
    roar = onepole_lp(noise(n), 260) * 4 + onepole_lp(onepole_hp(noise(n), 600), 1800) * 0.5
    roar *= 0.75 + 0.25 * np.sin(2 * np.pi * (1 / sec) * 2 * t)
    tone = 0.25 * np.sin(2 * np.pi * 90 * t) + 0.12 * np.sin(2 * np.pi * 180 * t + 1)
    x = roar + tone
    # 이음매: 두 바퀴축이 차례로 지나감 (덜-컹)
    for k in range(6):
        base = int(SR * k * 0.5)
        for off in (0, int(SR * 0.09)):
            kn = int(SR * 0.15)
            kt = np.arange(kn) / SR
            thump = np.sin(2 * np.pi * 70 * kt) * np.exp(-kt / 0.03) + onepole_lp(noise(kn), 900) * np.exp(-kt / 0.015) * 0.6
            place(x, thump * 1.2, base + off, wrap=True)
    return normalize(x, 0.8)


def ride_wind_loop():
    """귀를 스치는 바람 '쉬이이익'. 4초 반복. 속도에 맞춰 크기를 키워 씀."""
    sec = 4.25
    n = int(SR * sec)
    t = np.arange(n) / SR
    swell = onepole_lp(noise(n), 0.8) * 25
    cut = 700 + 500 * np.tanh(swell)
    x = onepole_lp(onepole_hp(noise(n), 150), cut) * 2
    x += resonator(noise(n), 900 + 200 * np.sin(2 * np.pi * 0.47 * t), 4) * 0.25   # 휘파람 같은 울림
    x *= 0.8 + 0.2 * np.tanh(swell)
    return normalize(loop_crossfade(x, 0.25), 0.7)


def ride_brake_hiss():
    """공기 브레이크 '치익-' + 브레이크 패드 '끼익' + 덜컥."""
    sec = 1.6
    n = int(SR * sec)
    t = np.arange(n) / SR
    hiss = onepole_hp(noise(n), 2500) * np.clip(t / 0.02, 0, 1) * np.exp(-t / 0.45) * 0.8
    squeal = creak(77, 0.9, 2.2)
    x = hiss
    place(x, squeal * 0.5, int(SR * 0.05))
    place(x, metal_hit(600, 0.06, 0.3, 12, 0.8), 0)
    return fade(normalize(x, 0.85), 0.001, 0.15)


def ride_lapbar_lock():
    """안전바가 내려와 '철컥, 철컥' 잠김."""
    sec = 0.7
    n = int(SR * sec)
    x = np.zeros(n)
    for at, f in [(0.0, 1400), (0.13, 1900), (0.2, 1100)]:
        place(x, metal_hit(f, 0.03, 0.25, 20), int(SR * at))
    kn = int(SR * 0.3)
    kt = np.arange(kn) / SR
    place(x, np.sin(2 * np.pi * 120 * kt) * np.exp(-kt / 0.05) * 0.6, int(SR * 0.13))
    return fade(normalize(x, 0.8), 0.001, 0.05)


def ride_bell():
    """출발 신호: 낡은 전기 벨 '따르르르릉' (조금 음이 틀어짐)."""
    sec = 1.8
    n = int(SR * sec)
    t = np.arange(n) / SR
    strikes = (np.sin(2 * np.pi * 22 * t) > 0.6).astype(float) * (t < 1.3)
    strikes = np.diff(strikes, prepend=0).clip(0)
    x = resonator(strikes, 1320, 140) * 1.0 + resonator(strikes, 1320 * 2.41, 200) * 0.4 + resonator(strikes, 1290, 150) * 0.8
    x = x / np.abs(x).max()                                 # 벨을 먼저 맞추고 나서 험을 섞음 (안 그러면 험에 묻혀 안 들림)
    x += 0.04 * np.sin(2 * np.pi * 60 * t) * (t < 1.3)   # 전기 험
    return fade(normalize(x, 0.7), 0.002, 0.4)


# ---------------------------------------------------------------- 작은 전동차·탑
def ride_cart_loop():
    """작은 전동차 '위이잉' + 고무 바퀴가 바닥을 굴러가는 소리 + 가끔 덜그럭. 2초."""
    sec = 2.0
    n = int(SR * sec)
    t = t_axis(sec)
    whine = 0.3 * np.sin(2 * np.pi * 420 * t) + 0.12 * np.sin(2 * np.pi * 840 * t + 0.5) + 0.06 * np.sin(2 * np.pi * 1260 * t)
    whine *= 0.85 + 0.15 * np.sin(2 * np.pi * 3 * t)
    tyre = onepole_lp(noise(n), 350) * 2.2
    x = whine + tyre
    for at in (0.37, 1.21, 1.66):
        place(x, metal_hit(rng.uniform(700, 1000), 0.02, 0.15, 6, 0.25), int(SR * at), wrap=True)
    return normalize(x, 0.6)


def ride_winch_loop():
    """탑을 끌어 올리는 윈치·케이블 '웅- 지이이잉'. 2초. 올라갈 때 pitch 를 조금씩 올려 씀."""
    sec = 2.0
    n = int(SR * sec)
    t = t_axis(sec)
    motor = sum(a * np.sin(2 * np.pi * 60 * h * t + h) for h, a in [(1, 1.0), (2, 0.7), (3, 0.35), (5, 0.15)]) * 0.35
    cable = resonator(noise(n), 1600, 30) * 0.4 + resonator(noise(n), 2450, 40) * 0.2
    cable *= 0.7 + 0.3 * np.sin(2 * np.pi * 5 * t)
    rumble = onepole_lp(noise(n), 90) * 4
    return normalize(motor + cable + rumble * 0.5, 0.65)


def ride_drop_release():
    """자이로드롭: 꼭대기에서 걸쇠가 풀리는 '철컹!' + 순간 정적 뒤 바람."""
    sec = 1.4
    n = int(SR * sec)
    t = np.arange(n) / SR
    x = np.zeros(n)
    place(x, metal_hit(520, 0.12, 0.6, 18, 1.2), 0)
    place(x, metal_hit(1350, 0.06, 0.4, 30, 0.6), int(SR * 0.02))
    kn = int(SR * 0.5)
    kt = np.arange(kn) / SR
    place(x, np.sin(2 * np.pi * (60 + 50 * np.exp(-kt / 0.03)) * kt) * np.exp(-kt / 0.15), 0)
    whoosh = onepole_lp(onepole_hp(noise(n), 200), 1400) * np.clip((t - 0.35) / 0.8, 0, 1) * 0.9
    return fade(normalize(x + whoosh, 0.9), 0.001, 0.2)


def ride_swing_creak_loop():
    """큰 진자 놀이기구 축이 '끄으응… 끼익' — 바이킹 삐걱보다 낮고 무거움. 7.5초 (자이로스윙 왕복과 같음)."""
    sec = 7.5
    n = int(SR * sec)
    x = np.zeros(n)
    for i, (at, ln, p) in enumerate([(0.2, 1.4, 0.6), (1.9, 0.8, 0.85), (3.95, 1.5, 0.55), (5.7, 0.9, 0.8)]):
        place(x, creak(200 + i, ln, p), int(SR * at), wrap=True)
    t = np.arange(n) / SR
    x += 0.05 * np.sin(2 * np.pi * 42 * t) * (0.5 + 0.5 * np.sin(2 * np.pi * 2 * t / sec))
    x += onepole_lp(noise(n), 150) * 0.03
    return normalize(x, 0.7)


if __name__ == "__main__":
    save("ride_chain_loop", loop_crossfade(ride_chain_loop(), 0.25))   # 겹치는 길이 = 딸깍 간격 → 박자 유지
    save("ride_roll_loop", loop_crossfade(ride_roll_loop(), 0.5))
    save("ride_wind_loop", ride_wind_loop())
    save("ride_brake_hiss", ride_brake_hiss())
    save("ride_lapbar_lock", ride_lapbar_lock())
    save("ride_bell", ride_bell())
    save("ride_cart_loop", loop_crossfade(ride_cart_loop(), 0.2))
    save("ride_winch_loop", loop_crossfade(ride_winch_loop(), 0.2))
    save("ride_drop_release", ride_drop_release())
    save("ride_swing_creak_loop", ride_swing_creak_loop())
