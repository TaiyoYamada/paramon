"""対戦相手の微細彫刻。1枚の線形RGBAに4種類の高さを畳んで保存する。"""

from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "Assets/Game/Actors/Resources/RivalRelief.png"


def ripple(distance, width):
    return np.exp(-np.square(distance / width))


def relief(size=1024):
    # 端から端へ位相が繋がるよう、模様の周期を整数にする。
    y, x = (
        (np.arange(size, dtype=np.float32) + 0.5)[:, None] / size,
        (np.arange(size, dtype=np.float32) + 0.5)[None, :] / size,
    )
    tau = 2 * np.pi
    # 蒸着金属：面取りした装甲、ねじ頭の溝、二重のケガキ線、切削痕。
    v = y * 4
    u = (x * 3 + 0.5 * np.floor(v)) % 1 - 0.5
    v = v % 1 - 0.5
    a, b = np.abs(u), np.abs(v)
    rim = np.minimum(np.minimum(0.5 - a, 0.5 - b), (0.88 - a - b) * 0.707)
    stud = np.hypot(a - 0.352, b - 0.344)
    slot = np.maximum(abs(a + b - 0.696), stud - 0.033)
    vents = ripple(
        np.maximum(
            abs(np.sin(tau * (u * 6 + v * 1.75))), np.maximum(a - 0.221, b - 0.097) * 17
        ),
        0.30,
    )
    metal = (
        0.54
        - 0.39 * ripple(np.maximum(rim, 0), 0.022)
        + 0.19 * ripple(rim - 0.042, 0.016)
        - 0.14 * ripple(rim - 0.085, 0.008)
        - 0.28 * ripple(stud - 0.044, 0.011)
        - 0.21 * ripple(slot, 0.01)
        - 0.24 * vents
        + 0.019 * np.cos(tau * 146 * x)
    )
    # 鱗：上下に重なる弧、上唇の影と下唇の照り返し、小さな扇状の筋。
    v = y * 9 + 0.05 * np.sin(tau * 4 * x)
    # 横に一周して同じ段差に戻すため、縦方向には偶数段を使う。
    v += y
    scale = np.full((size, size), 0.505, dtype=np.float32)
    for step in (-1, 0, 1):
        row = np.floor(v) + step
        blade = (x * 7 + row * 0.5) % 1 - 0.5
        depth = v - row - 0.35 + 1.88 * blade**2
        scale += (
            -0.38 * ripple(depth, 0.061)
            + 0.235 * ripple(depth - 0.104, 0.074)
            + 0.072 * ripple(depth - 0.263, 0.16) * np.cos(41 * blade)
        )
    # 羽弁と葉脈：中央の太い芯から枝分かれし、筋が交わる点をくぼませる。
    u = (x * 4 + 0.32 * np.sin(tau * y)) % 1 - 0.5
    a = np.abs(u)
    vane = y * 13 + 1.94 * a + 0.24 * np.sin(2 * np.pi * a)
    branch = np.sin(np.pi * vane)
    feather = (
        0.505
        + 0.31 * ripple(a, 0.026)
        - 0.22 * ripple(a - 0.042, 0.014)
        - 0.25 * ripple(branch, 0.22)
        + 0.16 * ripple(np.sin(np.pi * (vane - 0.126)), 0.28)
        + 0.045 * np.sin(tau * (vane * 5 - 3 * a))
        - 0.24 * ripple(0.5 - a, 0.024)
    )
    # 干渉色を拾う水紋。異なる方向の波と点状の泡を組み合わせる。
    s = tau * (4 * x + 2 * y) + 1.4 * np.sin(tau * (3 * y - x))
    t = tau * (5 * y - x) + 0.91 * np.sin(tau * (x + 2 * y))
    foam = np.hypot(np.sin(s), np.sin(t))
    glaze = (
        0.48
        + 0.12 * np.sin(s + 1.7 * np.cos(t))
        + 0.11 * np.cos(t)
        + 0.25 * ripple(foam - 0.32, 0.087)
        - 0.12 * ripple(foam, 0.17)
        + 0.14 * ripple(np.sin(0.5 * s + np.cos(t)), 0.096)
    )
    return np.round(
        255 * np.clip(np.stack((metal, scale, feather, glaze), axis=2), 0, 1)
    ).astype(np.uint8)


if __name__ == "__main__":
    Image.fromarray(relief()).save(OUTPUT)
