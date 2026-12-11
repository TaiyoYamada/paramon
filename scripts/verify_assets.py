"""Unity が再インポート時に欠落した .meta を作り直す前に実行する。"""

import json
import re
from pathlib import Path

root = Path(__file__).resolve().parents[1]
assets = root / "Assets"
errors = []
guids = {}
paths = sorted(
    path
    for path in assets.rglob("*")
    if not any(part.startswith(".") for part in path.relative_to(assets).parts)
)
for path in paths:
    if path.suffix != ".meta":
        if not Path(f"{path}.meta").is_file():
            errors.append(f"{path} に .meta がありません")
        continue

    source = path.with_suffix("")
    if not source.exists():
        errors.append(f"{path} の元ファイルがありません")
    metadata = path.read_text()
    matches = re.findall(r"^guid: ([0-9a-f]{32})$", metadata, re.MULTILINE)
    if len(matches) != 1 or matches[0] == "0" * 32:
        errors.append(f"{path} の GUID が不正です")
        continue
    guid = matches[0]
    if guid in guids:
        errors.append(f"{guid} が {guids[guid]} と {source} で重複しています")
    guids[guid] = source

builtins = {"0000000000000000e000000000000000", "0000000000000000f000000000000000"}
for path in paths:
    if path.suffix in {".unity", ".prefab", ".mat", ".asset", ".meta"}:
        for guid in re.findall(r"\bguid: ([a-f0-9]{32})", path.read_text()):
            if guid not in guids and guid not in builtins:
                errors.append(f"{path} の参照先 {guid} がありません")

build = (root / "ProjectSettings/EditorBuildSettings.asset").read_text()
scene = assets / "Scenes/Dock.unity"
if not any(
    root / path == scene and guids.get(guid) == scene
    for path, guid in re.findall(
        r"- enabled: 1\s+path: (.+)\s+guid: ([a-f0-9]{32})", build
    )
):
    errors.append("Dock.unity が有効なシーンとして登録されていません")

for relative in (
    "Game/Presentation/Resources/ParamonJapanese.ttf",
    "Game/Presentation/Resources/NotoSansJP-LICENSE.txt",
    "Game/Stage/Resources/Backdrop.shader",
    "Game/Stage/Resources/Enamel.shader",
):
    resource = assets / relative
    if not resource.is_file() or not resource.stat().st_size:
        errors.append(f"{relative} が空か、見つかりません")

packages = root / "Packages"
manifest = json.loads((packages / "manifest.json").read_text())["dependencies"]
locked = json.loads((packages / "packages-lock.json").read_text())["dependencies"]
for name, version in manifest.items():
    if name not in locked or locked[name]["version"] != version:
        errors.append(f"{name} のバージョンがロックファイルと一致しません")
for name, package in locked.items():
    for dependency in package["dependencies"]:
        if dependency not in locked:
            errors.append(f"{name} が依存する {dependency} が見つかりません")

if errors:
    raise SystemExit("\n".join(errors))
print(f"アセット {len(guids)} 件とパッケージ {len(locked)} 件を確認しました。")
