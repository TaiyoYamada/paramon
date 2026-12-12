"""選択キー4種の透過アトラスを焼き込む。"""

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

from render_adjusters import save_atlas, selector
from render_keys import OUTPUT

WIDTH = 300
HEIGHT = 60


def switch(selected, pressed):
    scene, _, _ = selector(WIDTH, HEIGHT, selected, pressed)
    return scene


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--production", action="store_true")
    parser.add_argument("--samples", type=int)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args(
        sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    )

    root = Path(__file__).resolve().parents[1]
    default_output = (
        root / "Assets/Game/Presentation/Resources/Switches.png"
        if args.production
        else OUTPUT.parent / "Switches/Switches.png"
    )
    scale = 4 if args.production else 1
    samples = args.samples or (384 if args.production else 48)
    save_atlas(
        args.output or default_output, switch, WIDTH * scale, HEIGHT * scale, samples
    )


if __name__ == "__main__":
    main()
