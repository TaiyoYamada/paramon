"""保存した対戦が配布する戦闘ルールと同じであることを調べる。"""

import csv
import gzip
import hashlib
import json
from collections import defaultdict
from pathlib import Path
from statistics import mean

root = Path(__file__).resolve().parents[1]
run = root / "experiments/results/latest"
conditions = json.loads((run / "conditions.json").read_text())
number_of_enemies = 30
if conditions["rules_version"] != 3 or conditions["enemy_count"] != number_of_enemies:
    raise SystemExit("ルール版3の30体の実験が必要です。")
families = conditions["families"]
if len(families) != 5 or sorted(
    model for models in families.values() for model in models
) != list(range(1, number_of_enemies + 1)):
    raise SystemExit("各モデルが集計用の5組のいずれかに1回だけ属する必要があります。")
sources = [
    *sorted((root / "Assets/Game/Battle").glob("*.cs")),
    root / "experiments/BattleCli.cs",
]
for source in sources:
    if (
        hashlib.sha256(source.read_bytes()).hexdigest()
        != conditions["engine_hash"][source.name]
    ):
        raise SystemExit(f"{source.name} が実験時から変わっています。")


def read_rows(name):
    with gzip.open(run / name, "rt") as stream:
        return list(csv.DictReader(stream))


trials = read_rows("validation.csv.gz")
expected = {
    (str(seed), str(enemy))
    for seed in conditions["held_out_seeds"]
    for enemy in range(number_of_enemies)
}
validation = defaultdict(list)
for row in trials:
    validation[row["id"]].append(row)
for design, rows in validation.items():
    actual = {(row["seed"], row["enemy"]) for row in rows}
    if actual != expected or len(rows) != len(expected):
        raise SystemExit(f"{design} の留保評価に欠けた試合か重複があります。")
if set(validation) != {"default", "overall", *(f"specialist_{i}" for i in range(5))}:
    raise SystemExit("留保評価に初期設定、全体向け、5組の専用設定が必要です。")

duration = [float(row["duration"]) for row in validation["default"]]
if not 14 <= mean(duration) <= 16:
    raise SystemExit("初期設定の平均対戦時間が14〜16秒の範囲を外れました。")

for name, seeds in [
    ("balance_comparison.csv.gz", conditions["held_out_seeds"]),
    ("robustness_comparison.csv.gz", conditions["robustness_seeds"]),
]:
    comparison = defaultdict(list)
    for row in read_rows(name):
        comparison[row["period"]].append(row)
    expected_pairs = {
        (str(seed), str(enemy)) for seed in seeds for enemy in range(number_of_enemies)
    }
    if set(comparison) != {"before", "after"} or any(
        len(rows) != len(expected_pairs)
        or {(row["seed"], row["enemy"]) for row in rows} != expected_pairs
        for rows in comparison.values()
    ):
        raise SystemExit(f"{name} の前後比較に欠けた試合か重複があります。")
    if not 14 <= mean(float(row["duration"]) for row in comparison["after"]) <= 16:
        raise SystemExit(f"{name} の調整後の平均対戦時間が14〜16秒の範囲を外れました。")

sensitivity = defaultdict(set)
for row in read_rows("sensitivity.csv.gz"):
    sensitivity[int(row["parameter"])].add(int(row["step"]))
if sensitivity != {index: set(range(10)) for index in range(10)}:
    raise SystemExit("感度実験で10項目の10段階を比較できません。")

mirrors = defaultdict(dict)
for row in read_rows("mirror.csv.gz"):
    mirrors[int(row["seed"])][row["id"]] = row
if mirrors.keys() != set(conditions["mirror_seeds"]):
    raise SystemExit("対人の比較に欠けたシードがあります。")
for seed, rows in mirrors.items():
    original = rows["original"]
    repeated = rows["repeat"]
    swapped = rows["swapped"]
    if any(original[key] != repeated[key] for key in original if key != "id"):
        raise SystemExit(f"シード {seed} の再戦が一致しません。")
    for first, second in [
        ("trace", "reverse_trace"),
        ("reverse_trace", "trace"),
        ("duration", "duration"),
        ("player_hp", "enemy_hp"),
        ("enemy_hp", "player_hp"),
        ("draw", "draw"),
        ("attacks", "enemy_attacks"),
        ("hit_rate", "enemy_hit_rate"),
        ("dodge_rate", "enemy_dodge_rate"),
        ("healing", "enemy_healing"),
        ("energy_depletions", "enemy_energy_depletions"),
    ]:
        if original[first] != swapped[second]:
            raise SystemExit(f"シード {seed} の先後で {first} が一致しません。")

extremes = read_rows("extremes.csv.gz")
if len(extremes) != 1024 * 5 + 2 * 8 * number_of_enemies:
    raise SystemExit("極値の対戦件数が一致しません。")
if any(
    not (
        0 < float(row["duration"]) <= 32
        and 0 <= float(row["player_hp"]) <= 100
        and 0 <= float(row["enemy_hp"]) <= 100
    )
    for row in [*trials, *extremes]
):
    raise SystemExit("対戦時間または残りHPが範囲外です。")

timeouts = sum(int(row["timeout"]) for row in validation["default"])
print(
    f"留保評価 {len(trials)} 戦、初期設定の平均 {mean(duration):.2f} 秒、"
    f"初期設定の時間切れ {timeouts} 戦、対人の再戦・先後一致 {len(mirrors)} 組"
)
