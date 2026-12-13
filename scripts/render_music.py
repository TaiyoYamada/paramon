"""Blender -b --python scripts/render_music.py で格納庫と各会場の音楽を書き出す。"""

import wave
from pathlib import Path

import numpy as np

RATE = 32_000
OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Game/Presentation/Resources"
PITCHES = ("C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B")

# 4小節目を開いたままにし、後半で主題を高い位置から受け直す。
HARMONY = (
    ("D2", ("A3", "D4", "E4", "F#4")),
    ("A2", ("A3", "C#4", "E4", "B4")),
    ("B2", ("A3", "D4", "F#4", "C#5")),
    ("G2", ("B3", "D4", "F#4", "A4")),
    ("F#2", ("A3", "D4", "E4", "A4")),
    ("G2", ("B3", "D4", "E4", "A4")),
    ("E2", ("G3", "B3", "D4", "F#4")),
    ("A2", ("A3", "B3", "D4", "E4")),
    ("B2", ("A3", "D4", "F#4", "C#5")),
    ("G2", ("B3", "D4", "F#4", "A4")),
    ("D2", ("A3", "D4", "E4", "F#4")),
    ("A2", ("A3", "C#4", "E4", "B4")),
    ("E2", ("G3", "B3", "D4", "F#4")),
    ("G2", ("B3", "D4", "F#4", "A4")),
    ("A2", ("A3", "B3", "D4", "E4")),
    ("A2", ("A3", "C#4", "E4", "G4")),
)
THEME = (
    ((0.5, "D5", 0.65), (1.5, "A5", 0.46), (2.25, "B5", 0.85), (3.5, "F#5", 0.45)),
    ((0.5, "E5", 1.25), (2.5, "C#5", 0.65)),
    ((0.75, "D5", 0.6), (1.75, "F#5", 0.45), (2.5, "A5", 0.95)),
    ((0.5, "G5", 1.35), (2.5, "D5", 0.7)),
    ((1.5, "A4", 0.7), (2.75, "D5", 0.8)),
    (),
    ((0.75, "F#5", 0.7), (2.0, "E5", 0.45), (3.0, "D5", 0.6)),
    ((0.75, "E5", 1.65),),
    ((0.5, "D5", 0.65), (1.5, "A5", 0.46), (2.25, "B5", 0.85), (3.5, "F#5", 0.45)),
    ((0.5, "G5", 1.15), (2.5, "D5", 0.65)),
    ((0.5, "E5", 0.5), (1.5, "F#5", 0.5), (2.5, "A5", 1.0)),
    ((0.5, "B5", 0.55), (1.5, "A5", 1.35)),
    ((0.75, "F#5", 0.7), (2.0, "E5", 0.45), (3.0, "D5", 0.6)),
    ((0.5, "B4", 0.65), (1.75, "D5", 0.5), (2.75, "G5", 0.95)),
    ((0.5, "E5", 0.65), (1.5, "F#5", 0.5), (2.25, "E5", 0.9)),
    ((0.75, "C#5", 0.7), (2.75, "A4", 0.55)),
)


def frequency(note, octave_shift):
    pitch = PITCHES.index(note[:-1])
    midi = (int(note[-1]) + 1 + octave_shift) * 12 + pitch
    return 440 * 2 ** ((midi - 69) / 12)


def envelope(time, hold, attack, release):
    rise = np.sin(np.clip(time / attack, 0, 1) * np.pi / 2) ** 2
    fall = np.cos(np.clip((time - hold) / release, 0, 1) * np.pi / 2) ** 2
    return rise * fall


class Score:
    def __init__(self, bpm):
        self.beat = 60 / bpm
        self.mix = np.zeros((round(4 * len(HARMONY) * self.beat * RATE), 2))
        self.room = np.zeros_like(self.mix)
        self.rng = np.random.default_rng(613)

    def place(self, beat, signal, level, pan, send):
        angle = (pan + 1) * np.pi / 4
        stereo = signal[:, None] * (level * np.array((np.cos(angle), np.sin(angle))))
        start = round(beat * self.beat * RATE) % len(self.mix)
        end = min(len(signal), len(self.mix) - start)
        self.mix[start : start + end] += stereo[:end]
        self.mix[: len(signal) - end] += stereo[end:]
        self.room[start : start + end] += stereo[:end] * send
        self.room[: len(signal) - end] += stereo[end:] * send

    def note(self, beat, hold, note, voice, level, pan=0, octave=0):
        hold *= self.beat
        attack, release, send = {
            "pad": (0.44, 0.86, 0.48),
            "pluck": (0.008, 0.46, 0.52),
            "lead": (0.042, 0.26, 0.38),
            "bass": (0.015, 0.16, 0.05),
            "glass": (0.021, 0.63, 0.61),
            "wood": (0.006, 0.32, 0.34),
        }[voice]
        t = np.arange(round((hold + release) * RATE)) / RATE
        phase = 2 * np.pi * frequency(note, octave) * t
        if voice == "pad":
            drift = 0.14 * np.sin(2 * np.pi * 0.63 * t)
            tone = 0.52 * np.sin(phase + drift)
            tone += 0.33 * np.sin(phase * 1.0027 - drift)
            tone += 0.20 * np.sin(2.001 * phase) + 0.12 * np.sin(3.006 * phase)
            tone *= 0.87 + 0.13 * np.sin(2 * np.pi * 0.38 * t)
        elif voice == "pluck":
            tone = np.sin(phase + 1.1 * np.sin(2.001 * phase) * np.exp(-8 * t))
            tone *= 0.3 + 0.7 * np.exp(-4.8 * t)
            tone += 0.24 * np.sin(3.009 * phase) * np.exp(-11 * t)
            tone += 0.14 * np.sin(5.83 * phase) * np.exp(-17 * t)
        elif voice == "lead":
            breath = 0.16 * np.sin(2 * np.pi * 4.6 * t) * (1 - np.exp(-5 * t))
            tone = 0.76 * np.sin(phase + breath)
            tone += 0.29 * np.sin(2 * phase + 0.44) * (0.45 + 0.55 * np.exp(-7 * t))
            tone += 0.13 * np.sin(3.002 * phase) * np.exp(-4 * t)
            tone += 0.16 * np.sin(phase * 0.997 - breath)
        elif voice == "glass":
            tone = 0.73 * np.sin(phase) * np.exp(-2.6 * t)
            tone += 0.20 * np.sin(phase * 2.21) * np.exp(-6.2 * t)
            tone += 0.09 * np.sin(phase * 3.91) * np.exp(-12 * t)
            tone *= 0.9 + 0.1 * np.cos(2 * np.pi * 3.2 * t)
        elif voice == "wood":
            tone = 0.85 * np.sin(phase) * np.exp(-5.8 * t)
            tone += 0.16 * np.sin(phase * 2) * np.exp(-11 * t)
            tone += 0.24 * np.sin(phase * 3.98) * np.exp(-28 * t)
            tone += 0.045 * np.sin(phase * 8.8) * np.exp(-58 * t)
        else:
            tone = 0.78 * np.sin(phase)
            tone += 0.35 * np.sin(2 * phase + 0.4)
            tone += 0.25 * np.sin(3 * phase) * np.exp(-7 * t)
            tone += 0.15 * np.sin(4 * phase) * np.exp(-13 * t)
        self.place(beat, tone * envelope(t, hold, attack, release), level, pan, send)

    def percussion(self, beat, voice, level, pan=0):
        t = np.arange(round(0.39 * RATE)) / RATE
        noise = self.rng.standard_normal(len(t))
        brush = np.convolve(noise, np.ones(8) / 8, mode="same")
        if voice == "kick":
            phase = 2 * np.pi * (49 * t + 2.8 * (1 - np.exp(-29 * t)))
            tone = np.sin(phase) * np.exp(-13 * t)
            tone += 0.11 * np.sin(2 * phase) * np.exp(-29 * t)
            tone += 0.14 * brush * np.exp(-120 * t)
        elif voice == "rim":
            tone = 0.65 * brush * np.exp(-25 * t)
            tone += 0.32 * np.sin(2 * np.pi * 174 * t) * np.exp(-32 * t)
            tone += 0.14 * np.sin(2 * np.pi * 421 * t) * np.exp(-77 * t)
        else:
            tone = (brush - np.roll(brush, 4)) * np.exp(-43 * t)
        self.place(beat, tone * envelope(t, 0.3, 0.004, 0.09), level, pan, 0.14)

    def write(self, name, rms=0.126):
        # 反射音は曲頭に折り返す。元の音と左右を入れ替え、後ろの反射ほど帯域を狭める。
        room = self.room
        for index, delay in enumerate(
            (0.023, 0.037, 0.061, 0.089, 0.127, 0.174, 0.233, 0.316, 0.423, 0.571)
        ):
            room = 0.55 * room + 0.45 * np.roll(room, 3 + index, axis=0)
            self.mix += (
                0.23 * 0.81**index * np.roll(room[:, ::-1], round(delay * RATE), axis=0)
            )
        self.mix -= self.mix.mean(axis=0)
        self.mix *= rms / np.sqrt(np.mean(self.mix**2))
        # まれに音が重なる箇所だけを丸め、アタックは残す。
        magnitude = np.abs(self.mix)
        excess = np.maximum(0, magnitude - 0.54)
        limited = magnitude - excess + 0.17 * np.tanh(excess / 0.17)
        pcm = np.rint(np.copysign(limited, self.mix) * 32767).astype("<i2")
        with wave.open(str(OUTPUT / name), "wb") as output:
            output.setparams((2, 2, RATE, 0, "NONE", "not compressed"))
            output.writeframes(pcm.tobytes())


def bay_theme():
    score = Score(116)
    for bar, (root, chord) in enumerate(HARMONY):
        beat = 4 * bar
        score.note(beat - 0.16, 3.72, root, "pad", 0.062, octave=1)
        for index, note in enumerate(chord):
            pan = (-0.68, 0.5, -0.33, 0.73)[index]
            score.note(beat - 0.22 + 0.13 * index, 3.6, note, "pad", 0.045, pan)
        pattern = ((0.24, 0), (1.24, 2), (2.74, 1), (3.52, 3))
        if bar % 4 == 3:
            pattern = ((0.24, 0), (1.75, 3), (3.22, 1))
        for index, (offset, chord_index) in enumerate(pattern):
            pan = (-0.55, 0.48, -0.37, 0.58)[index]
            level = (0.048, 0.041, 0.045, 0.036)[index]
            score.note(beat + offset, 0.27, chord[chord_index], "pluck", level, pan)
        for offset, note, length in THEME[bar]:
            score.note(beat + offset, length, note, "lead", 0.071, 0.08)
            score.note(beat + offset + 0.014, 0.15, note, "pluck", 0.033, -0.21)
        if 4 <= bar < 15:
            score.percussion(beat + 1.76, "brush", 0.028, -0.36)
            score.percussion(beat + 3.27, "brush", 0.035, 0.37)
        if bar in (0, 4, 8, 12):
            score.note(beat, 0.85, root, "bass", 0.035)
    score.write("BayTheme.wav")


def match_theme():
    score = Score(124)
    for bar, (root, chord) in enumerate(HARMONY):
        beat = 4 * bar
        for index, note in enumerate(chord):
            pan = (-0.66, 0.53, -0.42, 0.67)[index]
            score.note(beat + 0.04 * index, 3.3, note, "pad", 0.034, pan)
        pattern = (
            (0.0, 0.57, 0),
            (0.76, 0.27, 1),
            (1.5, 0.37, 0),
            (2.47, 0.58, 0),
            (3.48, 0.24, 1),
        )
        if bar % 4 == 3:
            pattern = ((0.0, 0.58, 0), (1.5, 0.24, 1), (2.0, 0.82, 0), (3.25, 0.37, 1))
        for index, (offset, length, octave) in enumerate(pattern):
            score.note(
                beat + offset, length, root, "bass", 0.12 - 0.011 * index, octave=octave
            )
        for offset, level in ((0, 0.17), (0.76, 0.076), (2.26, 0.145)):
            score.percussion(beat + offset, "kick", level)
        if bar % 4 == 3:
            score.percussion(beat + 3.45, "kick", 0.087)
        score.percussion(beat + 1.0, "rim", 0.075, -0.16)
        score.percussion(beat + 3.0, "rim", 0.091, 0.12)
        for index, offset in enumerate((0.5, 1.53, 2.75, 3.54)):
            pan = (-0.46, 0.36, -0.31, 0.48)[index]
            score.percussion(beat + offset, "brush", 0.043 + 0.005 * index, pan)
        for index, offset in enumerate((0.5, 1.25, 2.0, 3.25)):
            note = chord[(index + bar) % len(chord)]
            pan = (-0.42, 0.37, -0.32, 0.52)[index]
            score.note(beat + offset, 0.15, note, "pluck", 0.068, pan)
        for offset, note, length in THEME[bar]:
            # 小節の頭へ少し寄せ、バトルでは発音間の間を広げる。
            onset = beat + offset - 0.25
            score.note(onset, length * 0.71, note, "lead", 0.105, -0.09)
            if bar >= 8:
                score.note(
                    onset + 0.012, length * 0.55, note, "lead", 0.034, 0.28, octave=-1
                )
        if bar in (4, 5, 6, 7, 15):
            note = chord[1]
            score.note(beat + 2.25, 0.49, note, "pluck", 0.082, 0.34, octave=1)
    score.write("MatchTheme.wav")


def orbit_theme():
    score = Score(110)
    for bar, (root, chord) in enumerate(HARMONY):
        beat = 4 * bar
        phrase = bar % 4
        score.note(beat, 0.69, root, "bass", 0.125)
        if phrase == 3:
            score.note(beat + 2.5, 0.81, root, "bass", 0.083)
        else:
            score.note(beat + 1.75, 0.48, root, "bass", 0.102)
            score.note(beat + 3.25, 0.23, chord[0], "bass", 0.056, octave=-1)
        score.note(beat - 0.18, 3.42, chord[0], "pad", 0.041, -0.36)
        score.note(beat + 0.31, 2.84, chord[2], "pad", 0.034, 0.39)
        score.percussion(beat + 0.04, "kick", 0.075)
        score.percussion(beat + 2.77, "brush", 0.035, -0.18)
        if phrase == 0:
            # 主題を先に聴かせ、応答する小節には低音の余韻を残す。
            for index, (offset, note, length) in enumerate(THEME[bar]):
                pan = (-0.34, 0.07, 0.41, 0.02)[index]
                score.note(beat + offset, length * 0.68, note, "glass", 0.106, pan)
        elif phrase == 1:
            for offset, note, length in THEME[bar][:1]:
                score.note(beat + offset, length * 0.6, note, "glass", 0.087, 0.32)
            score.note(beat + 2.88, 0.28, chord[1], "glass", 0.064, -0.24, octave=1)
        elif phrase == 2:
            for index, (offset, note, length) in enumerate(THEME[bar]):
                pan = (0.31, 0.02, -0.32)[index]
                score.note(
                    beat + offset + 0.125, length * 0.53, note, "glass", 0.087, pan
                )
        else:
            score.note(beat + 1.18, 0.64, chord[3], "glass", 0.076, -0.15)
            score.note(beat + 2.47, 0.47, chord[0], "glass", 0.057, 0.23, octave=1)
    score.write("OrbitTheme.wav", rms=0.107)


def falls_theme():
    score = Score(126)
    for bar, (root, chord) in enumerate(HARMONY):
        beat = 4 * bar
        phrase = bar % 4
        score.note(beat, 1.12, root, "bass", 0.093)
        score.note(beat + 2, 0.75, chord[0], "wood", 0.078, octave=-1)
        score.note(beat - 0.12, 3.37, chord[1], "pad", 0.032, -0.31)
        score.note(beat + 0.41, 2.92, chord[3], "pad", 0.029, 0.29)
        # 三連の合間に主題が聞こえるよう、流れを二拍ずつ受け渡す。
        drops = ((1 / 3, 0), (2 / 3, 1), (1.0, 2), (7 / 3, 3), (8 / 3, 2), (3.0, 1))
        if phrase == 3:
            drops = ((2 / 3, 2), (1.0, 1), (4 / 3, 0), (8 / 3, 1))
        for index, (offset, chord_index) in enumerate(drops):
            pan = (-0.36, -0.18, 0.1, 0.36, 0.18, -0.1)[index]
            level = 0.063 if index % 3 == 0 else 0.047
            score.note(beat + offset, 0.21, chord[chord_index], "wood", level, pan)
        for index, (offset, note, length) in enumerate(THEME[bar]):
            onset = round(offset * 3) / 3
            score.note(beat + onset, length * 0.73, note, "wood", 0.121, 0.04)
            if phrase == 0 and index == 0:
                score.note(
                    beat + onset + 1 / 3, 0.25, note, "wood", 0.058, -0.24, octave=-1
                )
        for offset, pan in ((1.0, -0.24), (7 / 3, 0.28), (10 / 3, -0.15)):
            score.percussion(beat + offset, "brush", 0.065, pan)
        if phrase in (1, 3):
            score.percussion(beat + 3, "rim", 0.043, 0.17)
    score.write("FallsTheme.wav", rms=0.109)


if __name__ == "__main__":
    bay_theme()
    match_theme()
    orbit_theme()
    falls_theme()
