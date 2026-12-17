"""Unity が再インポート時に欠落した .meta を作り直す前に実行する。"""

import json
import math
import re
import struct
import wave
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

atlas_sizes = {
    "Abilities.png": (1600, 1920),
    "Adjusters.png": (1472, 928),
    "Companions.png": (2048, 1024),
    "Balloon.png": (1728, 768),
    "Conditions.png": (1024, 512),
    "Cartridges.png": (640, 1200),
    "Records.png": (1228, 1152),
    "Crest.png": (1536, 768),
    "Cup.png": (1792, 1792),
    "Dock.png": (1296, 1296),
    "Elements.png": (1536, 512),
    "Finish.png": (1792, 1344),
    "Fittings.png": (776, 2048),
    "Gauges.png": (1800, 1152),
    "Header.png": (1920, 320),
    "Igniter.png": (3584, 528),
    "Instruments.png": (2048, 1024),
    "Keys.png": (1440, 2016),
    "Lineup.png": (1800, 800),
    "Mark.png": (2016, 672),
    "Moves.png": (1792, 1344),
    "Options.png": (1024, 1024),
    "Navigation.png": (1920, 384),
    "Panel.png": (1024, 1024),
    "Playback.png": (1536, 768),
    "ReplayDesk.png": (3432, 765),
    "Stats.png": (1536, 768),
    "Switches.png": (1200, 960),
    "Tags.png": (1600, 400),
    "Throttle.png": (1836, 324),
    "Timecode.png": (1800, 208),
    "Turn.png": (1280, 512),
    "Venues.png": (972, 1168),
    "Versus.png": (1200, 800),
    "Wardrobe.png": (374, 2048),
    "Workshop.png": (1024, 1024),
}
for relative in (
    "Game/Presentation/Resources/ParamonJapanese.ttf",
    "Game/Presentation/Resources/ParamonHeavy.ttf",
    "Game/Presentation/Resources/DelaGothicOne.ttf",
    "Game/Presentation/Resources/DelaGothicOne-LICENSE.txt",
    "Game/Presentation/Resources/Hangar.png",
    *(f"Game/Presentation/Resources/{name}" for name in atlas_sizes),
    *(f"Game/Presentation/Resources/Portraits/{i}.png" for i in range(1, 31)),
    *(
        f"Game/Presentation/Resources/Portraits/Head{hat}{face}.png"
        for hat in range(3)
        for face in range(3)
    ),
    *(
        f"Game/Presentation/Resources/Portraits/Wear{slot}{piece}.png"
        for slot in range(6)
        for piece in (1, 2)
    ),
    "Game/Presentation/Resources/NotoSansJP-LICENSE.txt",
    *(
        f"Game/Stage/Resources/{base}Sky.png"
        for base in ("Grassland", "Ruins", "Falls")
    ),
    "Game/Stage/Resources/Backdrop.shader",
    "Game/Stage/Resources/LaunchBay.cginc",
    "Game/Stage/Resources/LaunchBay.png",
    "Game/Stage/Resources/Opening.png",
    "Game/Stage/Resources/Shuttle.shader",
    "Game/Stage/Resources/HangarLight.exr",
    "Game/Stage/Resources/RiverFlow.png",
    "Game/Stage/Resources/Enamel.shader",
    "Game/Stage/Resources/Mirror.shader",
    "Game/Stage/Resources/Vista.cginc",
    "Game/Stage/Resources/Pulse.shader",
    "Game/Stage/Resources/Wild.shader",
    "Game/Stage/Resources/Grassland.png",
    "Game/Stage/Resources/Ruins.png",
    "Game/Stage/Resources/Falls.png",
    "Game/Actors/Resources/ActorSurface.shader",
    "Game/Actors/Resources/RivalRelief.cginc",
    "Game/Actors/Resources/RivalRelief.png",
    "Game/Actors/Resources/rock_face_diff_1k.jpg",
    "Artwork/AppIcon.png",
    "Artwork/FirstFrame.png",
    "Plugins/iOS/ParamonLaunch.mm",
):
    resource = assets / relative
    if not resource.is_file() or not resource.stat().st_size:
        errors.append(f"{relative} が空か、見つかりません")
    elif resource.name in ("AppIcon.png", "LaunchBay.png", "Hangar.png"):
        size = {
            "AppIcon.png": (1024, 1024),
            "LaunchBay.png": (4096, 2304),
            "Hangar.png": (2048, 1536),
        }[resource.name]
        with resource.open("rb") as stream:
            header = stream.read(26)
        if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(
            ">IIBB", header[16:26]
        ) != (*size, 8, 2):
            errors.append(
                f"{relative} は{size[0]}×{size[1]}の8bit RGB画像ではありません"
            )
    elif resource.name == "RivalRelief.png":
        with resource.open("rb") as stream:
            header = stream.read(26)
        if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(
            ">IIBB", header[16:26]
        ) != (1024, 1024, 8, 6):
            errors.append(
                f"{relative} は4種の高さを記録した1024×1024のRGBA画像ではありません"
            )
        importer = Path(f"{resource}.meta").read_text()
        for setting in (
            "sRGBTexture: 0",
            "enableMipMap: 1",
            "wrapU: 0",
            "wrapV: 0",
            "alphaIsTransparency: 0",
            "alphaUsage: 1",
        ):
            if setting not in importer:
                errors.append(
                    f"{relative} の高さマップの取込設定が非対応です: {setting}"
                )
    elif resource.name == "Opening.png":
        with resource.open("rb") as stream:
            header = stream.read(26)
        if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(
            ">IIBB", header[16:26]
        ) != (2048, 1152, 8, 0):
            errors.append(
                f"{relative} は空の範囲を記録する2048×1152の8bitグレー画像ではありません"
            )
    elif resource.name == "FirstFrame.png":
        with resource.open("rb") as stream:
            header = stream.read(26)
        if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(
            ">IIBB", header[16:26]
        ) != (1440, 1440, 8, 2):
            errors.append(f"{relative} は起動用の1440×1440 RGB画像ではありません")
    elif resource.name in atlas_sizes:
        width, height = atlas_sizes[resource.name]
        with resource.open("rb") as stream:
            header = stream.read(26)
        if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(
            ">IIBB", header[16:26]
        ) != (width, height, 8, 6):
            errors.append(f"{relative} は{width}×{height}のRGBA画像ではありません")
    elif relative.endswith(("Sky.png", "RiverFlow.png")):
        with resource.open("rb") as stream:
            header = stream.read(26)
        if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(
            ">IIBB", header[16:26]
        ) != (8192, 1024, 8, 2):
            errors.append(f"{relative} は全周用の8192×1024の8bit RGB画像ではありません")
        importer = Path(f"{resource}.meta").read_text()
        if "wrapU: 0" not in importer or "wrapV: 1" not in importer:
            errors.append(f"{relative} は横だけを繰り返す必要があります")
        if resource.name == "RiverFlow.png":
            if "sRGBTexture: 0" not in importer:
                errors.append("水の落下時間は色補正せずに読み込んでください")
    elif resource.name == "HangarLight.exr":
        importer = Path(f"{resource}.meta").read_text()
        if not all(
            entry in importer
            for entry in (
                "textureShape: 2",
                "cubemapConvolution: 1",
                "sRGBTexture: 0",
                "enableMipMap: 1",
            )
        ):
            errors.append("格納庫の反射にはリニアの鏡面反射用キューブマップが必要です")
    elif relative in (
        "Game/Stage/Resources/Grassland.png",
        "Game/Stage/Resources/Ruins.png",
        "Game/Stage/Resources/Falls.png",
    ):
        with resource.open("rb") as stream:
            header = stream.read(26)
        if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(
            ">IIBB", header[16:26]
        ) != (640, 256, 8, 2):
            errors.append(f"{relative} は会場選択用の640×256 RGB画像ではありません")
    elif "/Portraits/" in relative:
        width = 1024 if resource.stem.isdigit() else 512
        with resource.open("rb") as stream:
            header = stream.read(26)
        if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(
            ">IIBB", header[16:26]
        ) != (width, 512, 8, 6):
            errors.append(f"{relative} は透過用の{width}×512 RGBA画像ではありません")

portraits = assets / "Game/Presentation/Resources/Portraits"
if len({(portraits / f"{i}.png").read_bytes() for i in range(1, 31)}) != 30 or list(
    portraits.glob("[0-9]*-*.png")
):
    errors.append("相手の顔は重複と色違いを除いて30種類必要です")
for music in ("BayTheme", "MatchTheme", "OrbitTheme", "FallsTheme"):
    with wave.open(str(portraits.parent / (music + ".wav")), "rb") as clip:
        if (clip.getnchannels(), clip.getframerate(), clip.getsampwidth()) != (
            2,
            32000,
            2,
        ) or clip.getnframes() < 30 * 32000:
            errors.append(f"{music} の長さか形式が不正です")

models = assets / "Game/Actors/Resources/ParamonActors"
shapes = set()
# 主人公、対戦相手30体、動きの例で使う練習用の的。
for number in range(32):
    path = models / f"{number:02}.bytes"
    raw = path.read_bytes()
    positions = bytearray()
    with path.open("rb") as stream:
        if stream.read(4) != b"PM03":
            errors.append(f"{path} のモデル形式が古いか壊れています")
            continue
        joint_count = int.from_bytes(stream.read(2), "little")
        joints = []
        for joint in range(joint_count):
            length = stream.read(1)[0]
            joints.append(stream.read(length).decode("ascii"))
            parent, *pivot = struct.unpack("<hfff", stream.read(14))
            if not all(map(math.isfinite, pivot)):
                errors.append(f"{path} の関節 {joint} の座標が不正です")
            if not -1 <= parent < joint:
                errors.append(f"{path} の関節 {joint} の親が不正です")
        materials = int.from_bytes(stream.read(2), "little")
        palette = stream.read(15 * materials)
        if number == 0:
            hero_palette = palette
        elif number == 31:
            if palette != hero_palette:
                errors.append(
                    f"{path} の色と材質が主人公と同じ基本パレットではありません"
                )
        elif number == 1:
            rival_palette = palette
        elif palette != rival_palette:
            errors.append(f"{path} の色と材質が相手用の共通パレットと異なります")
        parts = int.from_bytes(stream.read(2), "little")
        openness = set()
        pigments = set()
        polish = set()
        worn = set()

        for part in range(parts):
            joint, material, vertices, count = struct.unpack("<HHHI", stream.read(10))
            if joint >= joint_count or material >= materials or count % 3 or not count:
                errors.append(f"{path} の部品 {part} の参照か三角形の数が不正です")
                break
            worn.add(joints[joint][:6])

            data = stream.read(21 * vertices)
            for x, y, z, nx, ny, nz in struct.iter_unpack("<fffhhh3x", data):
                positions.extend(struct.pack("<fff", x, y, z))
                if (
                    not all(map(math.isfinite, (x, y, z)))
                    or not 32765 <= math.hypot(nx, ny, nz) <= 32769
                ):
                    errors.append(f"{path} の部品 {part} に不正な座標か法線があります")
                    break
            pigments.update(data[18::21])
            polish.update(data[19::21])
            openness.update(data[20::21])
            indices = struct.unpack(f"<{count}H", stream.read(2 * count))
            if max(indices) >= vertices:
                errors.append(f"{path} の部品 {part} が存在しない頂点を参照しています")
        # 全方向で最大半径0.18 mの同一関節に0.006 mで当たったときが最も暗い。
        if len(openness) < 2 or min(openness) < 93:
            errors.append(f"{path} の頂点の開放度が一定か、計算範囲外です")
        if number == 0 and (pigments != {128} or polish != {128}):
            errors.append(f"{path} の服や素体に相手用の模様があります")
        if number and (len(pigments) < 2 or len(polish) < 2):
            errors.append(f"{path} の濃淡か光沢が一様です")
        if bytes(positions) in shapes:
            errors.append(f"{path} と同じ形状のキャラクターが既にあります")
        shapes.add(bytes(positions))
        if "Body" not in joints or "Head" not in joints:
            errors.append(f"{path} に胴体か頭がありません")
        if not parts or stream.tell() != len(raw):
            errors.append(f"{path} の部品データの長さが不正です")
        if number == 0:
            expected = {f"Wear{slot}{option}" for slot in range(6) for option in (1, 2)}
            if expected - worn:
                errors.append(f"主人公の衣装が不足しています {sorted(expected - worn)}")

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
