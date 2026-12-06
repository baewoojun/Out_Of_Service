"""괴물 BGM · 조우 효과음을 게임용으로 다듬는다. (Assets/OutOfService/Audio/Resources/MonsterBgm 에 넣을 파일)

실행:  python -I Tools/PrepareMonsterBgm.py loop  <입력.wav> <출력.wav> [--bars 4] [--lufs -18]
           짧은 추격 곡을 끊김 없이 반복되게 자른다: 박자를 찾아 마디 단위로 자르고, 잘려 나간 꼬리(잔향)는 처음에 겹쳐 넣는다.
       python -I Tools/PrepareMonsterBgm.py shot  <입력.wav> <출력.wav> [--lufs -13]
           조우 효과음: 앞의 무음을 잘라 누르는 즉시 소리가 나게 하고 크기를 맞춘다.
       python -I Tools/PrepareMonsterBgm.py level <입력.wav> <출력.wav> [--lufs -18]
           크기만 맞춘다 (이미 반복되는 곡).
       python -I Tools/PrepareMonsterBgm.py cut   <입력.wav> <출력.wav> --start 0.785 --seconds 19.2 [--xfade 0.14]
           곡의 한 구간을 반복용으로 잘라 낸다 (첫 박에서 시작, 마디 단위 길이). 구간 바로 뒤의 소리를 처음에 겹쳐 반복 지점을 잇는다.
       입력은 44.1kHz 16bit WAV (mp3 는 먼저 ffmpeg 로 풀 것). 크기 측정에 ffmpeg 를 쓴다.
"""
import argparse
import re
import subprocess
import sys
import wave

import numpy as np
from scipy import signal

SR = 44100


def load(path):
    with wave.open(path, "rb") as w:
        assert w.getframerate() == SR and w.getsampwidth() == 2, "44.1kHz 16bit WAV 만 받음"
        ch = w.getnchannels()
        x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768.0
    x = x.reshape(-1, ch)
    return np.repeat(x, 2, axis=1) if ch == 1 else x[:, :2]


def save(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767.0).astype("<i2").tobytes())


def lufs(path):
    out = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", path, "-af", "ebur128=framelog=quiet", "-f", "null", "-"],
                         capture_output=True, text=True).stderr
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", out)[-1])


def level(path, x, target):
    """크기를 target LUFS 로. 꼭대기가 -1dBFS 를 넘으면 거기까지만."""
    save(path, x)
    gain = 10.0 ** ((target - lufs(path)) / 20.0)
    gain = min(gain, 0.89 / max(1e-9, np.abs(x).max()))
    save(path, x * gain)
    print(f"{path}: {len(x) / SR:.2f}s, {lufs(path):.1f} LUFS, peak {20 * np.log10(np.abs(x * gain).max()):.1f} dBFS")


def make_loop(x, bars):
    mono = x.mean(axis=1)
    env = signal.sosfiltfilt(signal.butter(2, 30, fs=SR, output="sos"), np.abs(signal.hilbert(mono)))
    hop = 44                                                         # 1ms
    e = env[::hop]
    d = np.maximum(np.diff(e), 0.0); d -= d.mean()
    ac = np.correlate(d, d, "full")[len(d) - 1:]
    lag = np.arange(len(ac)) * hop / SR
    sel = (lag > 1.0) & (lag < 3.0)                                  # 한 마디(반복되는 패턴) 길이
    bar = lag[sel][np.argmax(ac[sel])]
    start = max(0, int(np.argmax(np.abs(mono) > 0.01)) - int(0.008 * SR))
    n = int(round(bar * bars * SR))
    assert start + n <= len(x), f"곡이 {bars}마디보다 짧음 (마디 {bar:.3f}s)"
    y = x[start:start + n].copy()
    tail = x[start + n:]
    tail = tail[:n]
    y[:len(tail)] += tail                                            # 잘린 꼬리를 처음에 겹친다 → 반복 지점이 이어진다
    k = int(0.004 * SR)
    if len(tail) < k:                                                # 꼬리가 없으면 반복 지점을 짧게 다듬는다
        y[:k] *= np.linspace(0, 1, k)[:, None]; y[-k:] *= np.linspace(1, 0, k)[:, None]
    print(f"마디 {bar:.3f}s ({240.0 / bar:.1f} BPM), 반복 길이 {n / SR:.2f}s, 겹친 꼬리 {len(tail) / SR:.2f}s")
    return y


def make_cut(x, start, seconds, xfade):
    a = int(round(start * SR)); n = int(round(seconds * SR)); k = int(round(xfade * SR))
    assert a + n + k <= len(x), "구간 뒤에 겹칠 만큼의 소리가 남아 있어야 함"
    y = x[a:a + n].copy()
    ramp = np.linspace(0, 1, k)[:, None]
    y[:k] = y[:k] * ramp + x[a + n:a + n + k] * (1 - ramp)           # 끝난 뒤 이어지던 소리가 처음으로 스며든다
    return y


def make_shot(x):
    mono = np.abs(x).max(axis=1)
    start = max(0, int(np.argmax(mono > 0.01)) - int(0.005 * SR))
    end = len(x) - int(np.argmax(mono[::-1] > 0.001))
    y = x[start:end].copy()
    k = min(len(y), int(0.03 * SR))
    y[-k:] *= np.linspace(1, 0, k)[:, None]
    y[:64] *= np.linspace(0, 1, 64)[:, None]
    return y


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("mode", choices=("loop", "shot", "level", "cut"))
    ap.add_argument("src"); ap.add_argument("dst")
    ap.add_argument("--bars", type=int, default=4)
    ap.add_argument("--lufs", type=float, default=None)
    ap.add_argument("--start", type=float, default=0.0)
    ap.add_argument("--seconds", type=float, default=None)
    ap.add_argument("--xfade", type=float, default=0.14)
    a = ap.parse_args()
    x = load(a.src)
    if a.mode == "loop":
        level(a.dst, make_loop(x, a.bars), a.lufs if a.lufs is not None else -18.0)
    elif a.mode == "cut":
        level(a.dst, make_cut(x, a.start, a.seconds, a.xfade), a.lufs if a.lufs is not None else -14.0)
    elif a.mode == "shot":
        level(a.dst, make_shot(x), a.lufs if a.lufs is not None else -13.0)
    else:
        level(a.dst, x, a.lufs if a.lufs is not None else -18.0)


if __name__ == "__main__":
    sys.exit(main())
