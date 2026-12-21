# 戦闘の数値実験

Unity の対戦と同じ [C# の戦闘ルール](../Assets/Game/Battle/BattleSimulation.cs)をコマンドラインから実行する。[画面と同じ 10 段階](../docs/parameters.md)を入力し、設定、敵、シードをそろえて比較する。

## 戦闘の方式

[対戦ルール](../docs/battle.md)のルール版 3 を使う。選択番号は 0〜29、モデル番号は 1〜30。30 体すべて固有技があり、実験では主な攻撃方法が近い相手を、近接・突進、範囲・連撃、遅延・設置、直線・斉射、曲射・分裂の 5 組にまとめる。型の分類は集計に使い、敵の選択番号と固有技はゲームと共通。

## 再現手順

リポジトリのルートで実行する。実験は `ProjectSettings/ProjectVersion.txt` が指定する Unity に同梱された Mono を使う。Unity Hub の既定の場所と異なる場合は、`UNITY_MONO` で `MonoBleedingEdge` の場所を指定する。

調整前の戦闘ソースは、ルール版 2 のコミット `8bcf2f3` から取得する。

```sh
cd experiments
uv venv
uv pip sync requirements.txt
.venv/bin/python -m ipykernel install --sys-prefix --name paramon --display-name "Paramon (.venv)"
export PARAMON_EXPERIMENT_RUN="$PWD/results/runs/$(date -u +%Y%m%dT%H%M%SZ)"
.venv/bin/jupyter nbconvert --to notebook --execute --ExecutePreprocessor.timeout=180 notebooks/experiment.ipynb --output /tmp/paramon-experiment.ipynb
.venv/bin/jupyter nbconvert --to notebook --execute notebooks/figures.ipynb --output /tmp/paramon-figures.ipynb
```

実行ごとに `results/runs` に戦闘の CSV、エンジンと実験条件の記録、図を保存する。図まで作成すると [最新の実験](results/latest/) が更新される。全 30 体との留保評価、10 項目各 10 段階の感度、4 組のパラメータの相互作用、極値 1,024 設定、対人 128 組の再戦と先後、数値調整の前後を記録する。引き分けは 0.5 勝とする。候補の選定と評価でシードを分ける。設定の探索は計 96 件で行う。

## ルール版 3 の結果（2026-12-13）

最初の攻撃から威力を上げる案と、後半ほど威力を上げる案を比べた。最初の 8 秒の攻撃力を維持し、以降の威力を上げると、序盤の動きを確かめる時間を確保しながら平均が目標の 15 秒に近づいた。18 秒を過ぎると両者の HP が減る。上限は従来どおり 32 秒。検証では初期設定の平均が 14〜16 秒に入るかを 2 組のシードで調べる。時間には登場・決着の演出を含めない。

- 初期設定の 720 戦で平均 20.64 秒から 14.85 秒、中央値は調整後 14.8 秒、95 パーセンタイルは 18.3 秒。平均勝ち点は 0.494 から 0.416 に下がった。[調整前後の図](results/latest/balance.svg)と[敵別の値](results/latest/balance_by_enemy.csv)で比較できる。
- 独立の 96 シード、2,880 戦で平均 20.94 秒から 14.97 秒、調整後の中央値は 14.9 秒、95 パーセンタイルは 18.4 秒。平均勝ち点は 0.511 から 0.463 に下がった。[独立シードでの比較](results/latest/robustness.svg)
- [留保評価](results/latest/validation.csv.gz) 5,040 戦、[極値](results/latest/extremes.csv.gz) 5,600 戦ともに時間切れは 0 戦。[対人戦](results/latest/mirror.csv.gz) 128 組の平均は 12.59 秒で、再戦と先後の入れ替えで戦闘経過が一致した。
- [10 項目の感度](results/latest/sensitivity_ranges.csv)では、平均残り HP 差の最大値と最小値の開きが最も大きかったのはため時間の 80.07 HP。全体向けの候補の留保勝ち点は 0.844。限られた候補とシードでの値で、すべての相手に勝てる設定の有無は断定できない。[設定ごとの成績](results/latest/enemy_scores.csv)

## ルール版 2 の結果（2026-12-13）

- 30 体と留保した 24 シードの初期設定 720 戦で、平均時間は 18.44 秒から 20.64 秒、勝率は 43.1% から 49.4% に変わった。敵ごとの平均が 15〜25 秒に入るのは 19 体から 28 体に増えた。昆虫は 14.07 秒、イカは 13.91 秒。勝ち点が 0 または 1 の敵は 11 体から 4 体になった。キノコの命中率は 0% から 62.4% に上がった。 [調整前後の図](results/runs/20261212T193245Z/balance.svg) [敵ごとの値](results/runs/20261212T193245Z/balance_by_enemy.csv)
- 連番シードは初期位置が似やすいため、広い範囲から抽出した別の 96 シードでも比較した。2,880 戦ずつで平均 18.48 秒から 20.94 秒、勝率 42.3% から 51.1% になった。敵ごとの平均勝ち点は 0〜1 から 0.354〜0.729 に収まった。 [独立シードの図](results/runs/20261212T193245Z/robustness.svg) [敵ごとの値](results/runs/20261212T193245Z/robustness_by_enemy.csv)
- 留保評価 5,040 戦と極値 5,600 戦で時間切れは 0 戦。対人戦 128 組は再戦、先後を入れ替えた経過、終了時の成績がすべて一致した。10 項目とも段階によって平均残り HP 差が変わり、最も差が大きかったのはため時間の 69.05 HP。 [感度の図](results/runs/20261212T193245Z/sensitivity.svg) [対人の記録](results/runs/20261212T193245Z/mirror.csv.gz)
- 全体向け候補の留保勝ち点は 0.804。近接・突進、範囲・連撃、曲射・分裂の 3 組では、その組向けの候補が全体向け候補より平均残り HP 差を改善した。遅延・設置、直線・斉射の 2 組では全体向けと同じ候補が選ばれた。 [組ごとの成績](results/runs/20261212T193245Z/family_scores.csv) [対にした比較](results/runs/20261212T193245Z/paired_tests.csv)

回避成功の数え方を修正し、同じ条件で再実行した。初期設定 720 戦の平均回避率は 4.52% から 4.44% になり、勝率と対戦時間は一致した。 [再実行前のデータ](results/runs/20261212T192551Z/validation.csv.gz) [再実行後のデータ](results/runs/20261212T193245Z/validation.csv.gz)

## ルール版 1 の結果（2026-12-12）

- 全体向けに選んだ同じ候補の留保勝率は調整前の 97.3% から 76.8% に下がり、植物の大技、植物の回復、ドラゴンの回復、昆虫の回復には勝利がなかった。独立の 32 設定にもそれぞれ勝ち点 0 の相手が 1 体以上おり、平均勝ち点の最高は 0.820。調整前は最も苦手な相手にも 0.625 を取る設定があった。 [調整前の敵別成績](results/runs/20261212T020539Z/enemy_scores.csv) [調整後の敵別成績](results/runs/20261212T060325Z/enemy_scores.csv) [独立候補の結果](results/runs/20261212T060325Z/probe_scores.csv)
- 初期設定は留保した 24 シードと 50 体の 1,200 戦で平均 16.79 秒、勝率 42.2%。制限時間に達した試合は 0 戦。極値の 5,920 戦も時間切れは 0 戦。 [留保評価の生データ](results/runs/20261212T060325Z/validation.csv.gz) [極値の生データ](results/runs/20261212T060325Z/extremes.csv.gz)
- 初期設定から 1 項目だけ変えた計 30,000 戦では、10 項目すべてで平均残り HP 差が変わった。最大と最小の差が最も大きいのは連続攻撃回数の 47.18 HP、次はため時間の 24.73 HP。 [感度の図](results/runs/20261212T060325Z/sensitivity.svg) [感度の数値](results/runs/20261212T060325Z/sensitivity_ranges.csv) [4 組の相互作用](results/runs/20261212T060325Z/interactions.svg)
- 守り型に合わせた設定は同型に 99.2% 勝ち、大技型には勝率 37.1%。全体向け候補に比べ、同型での平均残り HP 差が 34.90 増えた。先手型に合わせた設定も同型で 11.32 増えた。いずれもシードごとの平均差に対する Wilcoxon の符号付順位検定で Holm 補正後の p 値は 0.001 未満。 [型別成績](results/runs/20261212T060325Z/type_scores.csv) [対にした比較](results/runs/20261212T060325Z/paired_tests.csv)
- 対人の設定 128 組すべてで、同じ設定とシードでの再戦、先後を入れ替えた場合の経過と成績が一致した。 [再現性の生データ](results/runs/20261212T060325Z/mirror.csv.gz)
