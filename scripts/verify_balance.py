"""保存した試合と、ビルドする戦闘ルールの対応を調べる。"""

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
sources = [
    *sorted((root / "Assets/Game/Battle").glob("*.cs")),
    root / "experiments/BattleCli.cs",
]
for source in sources:
    if (
        hashlib.sha256(source.read_bytes()).hexdigest()
        != conditions["engine_hash"][source.name]
    ):
        raise SystemExit(
            f"{source.name} が実験時から変わっています。最新のルールで実験してください。"
        )

with gzip.open(run / "validation.csv.gz", "rt") as stream:
    trials = list(csv.DictReader(stream))
duration = [float(row["duration"]) for row in trials if row["design"] == "default"]
if not 15 <= mean(duration) <= 25:
    raise SystemExit("初期設定の平均対戦時間が15〜25秒の範囲を外れました。")
if any(int(row["timeout"]) for row in trials):
    raise SystemExit("留保評価に制限時間で終了した対戦があります。")
scores = defaultdict(list)
for row in trials:
    scores[(row["design"], int(row["enemy"]))].append(float(row["score"]))
for rival in range(5):
    strategy = f"specialist_{rival}"
    if mean(scores[strategy, rival]) <= min(
        mean(scores[strategy, other]) for other in range(5) if other != rival
    ):
        raise SystemExit(f"{strategy} の得意な相手と苦手な相手を確認できません。")
with (run / "probe_scores.csv").open() as stream:
    strongest = max(float(row["maximin"]) for row in csv.DictReader(stream))
if strongest > 0.65:
    raise SystemExit(
        f"独立候補で、最も苦手な敵にも勝ち点 {strongest:.3f} を取れる設定が見つかりました。"
    )
print(
    f"留保評価 {len(trials)} 戦、既定の平均 {mean(duration):.2f} 秒、独立候補の最大最小勝ち点 {strongest:.3f}"
)
