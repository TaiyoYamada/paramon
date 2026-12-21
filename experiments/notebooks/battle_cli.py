import os
import subprocess
from io import StringIO
from pathlib import Path

import pandas as pd

ROOT = Path(__file__).resolve().parents[2]
RESULTS = ROOT / "experiments/results"
CLI_SOURCE = ROOT / "experiments/BattleCli.cs"
SOURCES = sorted((ROOT / "Assets/Game/Battle").glob("*.cs")) + [CLI_SOURCE]


class BattleCli:
    def __init__(self, sources=SOURCES, name="BattleCli"):
        version_file = ROOT / "ProjectSettings/ProjectVersion.txt"
        version = next(
            line.split()[1]
            for line in version_file.read_text().splitlines()
            if line.startswith("m_EditorVersion:")
        )
        default_mono = (
            f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents"
            "/Resources/Scripting/MonoBleedingEdge"
        )
        mono_dir = Path(os.environ.get("UNITY_MONO", default_mono))
        self.mono = mono_dir / "bin/mono"
        self.executable = ROOT / "experiments/.build" / f"{name}.exe"
        self.executable.parent.mkdir(exist_ok=True)
        subprocess.run(
            [
                self.mono,
                mono_dir / "lib/mono/4.5/csc.exe",
                "-nologo",
                "-optimize+",
                f"-out:{self.executable}",
                *sources,
            ],
            check=True,
        )

    def rules(self):
        output = subprocess.check_output(
            [self.mono, self.executable, "--rules"], text=True
        )
        return tuple(map(int, output.strip().split(",")))

    def play(self, commands):
        process = subprocess.run(
            [self.mono, self.executable],
            input=commands,
            capture_output=True,
            text=True,
            check=True,
        )
        frame = pd.read_csv(StringIO(process.stdout))
        frame["score"] = frame.won + 0.5 * frame.draw
        return frame
