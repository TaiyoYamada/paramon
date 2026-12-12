"""Unity のビルドログから画面素材の出力サイズを集計する。"""

import argparse
import re
from pathlib import Path

HEADER = "Used Assets and files from the Resources folder,"
END = "-" * 79
ROW = re.compile(
    r"\s*(\d+(?:\.\d+)?)\s+(mb|kb|bytes)\s+\d+(?:\.\d+)?%\s+(.+)", re.IGNORECASE
)
FOLDERS = ("Assets/Game/Presentation/Resources", "Assets/Game/Stage/Resources")
UNIT_KIB = {"mb": 1024, "kb": 1, "bytes": 1 / 1024}


def read_sizes(log):
    content = log.read_text(encoding="utf-8", errors="replace")
    prefix, header, section = content.rpartition(HEADER)
    if not header:
        raise ValueError(
            f"{log} に Used Assets がありません。ビルド時のログを指定してください。"
        )

    sizes = {}
    first_row = prefix.count("\n") + 2
    for number, line in enumerate(section.splitlines()[1:], start=first_row):
        if line == END:
            return sizes
        row = ROW.fullmatch(line)
        if row is None:
            raise ValueError(f"{log}:{number} の Used Assets 行の書式が不正です。")
        value, unit, path = row.groups()
        folder, _, name = path.rpartition("/")
        if folder in FOLDERS and name.lower().endswith(".png"):
            sizes[path] = float(value) * UNIT_KIB[unit.lower()]
    raise ValueError(
        f"{log} の Used Assets が途中で終わっています。終端の破線がありません。"
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "log", type=Path, help="Unity のビルドログ。比較時は古い方を指定"
    )
    parser.add_argument(
        "new_log", type=Path, nargs="?", help="比較する新しいビルドログ"
    )
    args = parser.parse_args()
    try:
        old = read_sizes(args.log)
        new = read_sizes(args.new_log) if args.new_log is not None else None
    except (OSError, ValueError) as error:
        parser.exit(1, f"{error}\n")

    print("ビルド時の出力サイズ（Unity の非圧縮サイズ表示から換算した概算、KiB）")
    print(f"{'サイズ' if new is None else '旧'}  {args.log}")
    if new is not None:
        print(f"新  {args.new_log}")
        print(f"{'旧':>12} {'新':>12} {'差（新−旧）':>12}  素材")

    sizes = old if new is None else new
    paths = old.keys() | sizes.keys()
    for path in sorted(paths, key=lambda path: (-sizes.get(path, -1), path)):
        if new is None:
            print(f"{old[path]:12,.3f}  {path}")
        else:
            before = f"{old[path]:,.3f}" if path in old else "—"
            after = f"{new[path]:,.3f}" if path in new else "—"
            change = new.get(path, 0) - old.get(path, 0)
            print(f"{before:>12} {after:>12} {change:+12,.3f}  {path}")

    print("\nフォルダ別の合計（直下のPNG）")
    for folder in FOLDERS:
        before = sum(
            size for path, size in old.items() if path.startswith(folder + "/")
        )
        if new is None:
            print(f"{before:12,.3f}  {folder}")
        else:
            after = sum(
                size for path, size in new.items() if path.startswith(folder + "/")
            )
            print(f"{before:12,.3f} {after:12,.3f} {after - before:+12,.3f}  {folder}")


if __name__ == "__main__":
    main()
