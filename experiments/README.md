# 戦闘設定の実験

既定設定は、5 体の敵との 160 戦で平均 17.89 秒、勝ち点は 0.453 だった。1 は勝利、0.5 は引き分け、0 は敗北を表す。平均型はシェルに全敗した。最大最小型は全敵に勝利を挙げ、最も苦手なステップへの勝ち点は 0.344 だった。

## 戦闘の方式

戦闘では 0.1 秒ごとに両者の状態を読み、両者の攻撃を確定してから被害を同時に反映する。Unity の表示と実験は同じ C# を使う。固定刻みは描画の間隔による結果の変化を避けるために採用した。15 秒から疲労が進み、攻撃の威力が上がり、回復量が下がる。40 秒を超えると、疲労で HP も減る。安全上限の 90 秒までに決着がつかなければ、残り HP で勝敗を決める。[Unity の固定更新](https://docs.unity.com/en-us/engine/6000.7/manual/scripting/managing-time-and-frame-rate/fixed-updates)

行動の継続には有限状態機械を使い、行動の選択には閾値と優先順位を使った。たとえば、攻撃のため時間中は、中断閾値を満たす脅威に反応できる。回避の判定を先に行い、回避できなければガードを判定する。回復と補充には開始と終了の閾値があり、一度始めると終了まで繰り返す。回復は 1 戦で 5 回まで使える。攻撃は 1 発でエネルギー 1、回避は 1 回で 2 を消費する。回避には 0.3 秒の硬直があり、連射の後半が当たりうる。長いため時間で 2 発以下の攻撃はガードを貫き、ダメージの 74% が通る。それ以外の攻撃は 14% が通る。

ビヘイビアツリーは行動の階層や分岐が増えた際に整理しやすい。効用ベースの選択は、複数の行動のスコアを比較できる。今回は 5 行動と 10 設定で、設定から判断理由を追えるよう、閾値と状態遷移を直接記述した。[Game AI Pro の効用とビヘイビアツリーの解説](https://www.gameaipro.com/GameAIPro/GameAIPro_Chapter10_Building_Utility_Decisions_into_Your_Existing_Behavior_Tree.pdf)

## 実験の方式

| 実験 | 条件 | 戦闘数 |
| --- | --- | ---: |
| 感度 | 10 設定を 1 つずつ 5 水準で動かす。既定値も測る | 8,160 |
| 相互作用 | 45 組を低・高の 2 水準ずつで比較する | 28,800 |
| 敵の選定 | 264 候補から異なる 2 件を選び、8 シードで対戦する | 277,728 |
| 探索 | 128 候補と既定値を 5 体 × 12 シードで評価する | 7,740 |
| 留保評価 | 既定、5 体への特化、平均型、最大最小型を 5 体 × 32 シードで評価する | 1,280 |
| 独立候補 | 別の Sobol 列で取った 256 件を 5 体 × 32 シードで評価する | 40,960 |

格子探索は 5 水準でも 10 設定で 9,765,625 候補になる。一様乱数探索は実装が単純で、候補数を決めて回せる。今回は 128 点の候補を空間に広く置くために、SciPy のスクランブル付き Sobol 列を選んだ。Optuna の TPE はスコアに基づいて候補分布を更新するため、追加の実験で同じ目的を詰める場合に使える。今回は 5 体への特化、平均、最大最小を同じ候補集合で比較した。[SciPy の Sobol API](https://docs.scipy.org/doc/scipy/reference/generated/scipy.stats.qmc.Sobol.html) [Optuna の TPE API](https://optuna.readthedocs.io/en/stable/reference/samplers/generated/optuna.samplers.TPESampler.html)

勝ち点が同じ候補は HP 差で順位を決めた。相互作用では低・高の組み合わせ 4 通りから HP 差の差の差を求めた。95% 信頼区間には同一シードで組にした 5 体分を再標本化するブートストラップを使った。感度の両端比較 10 本と相互作用 45 本に、系列ごとに Wilcoxon 符号付順位検定と Holm 補正を適用した。

## 結果

- 10 設定の感度を測った。5 水準間の平均 HP 差の幅が大きかった設定は、ため時間 34.03、ガード時間 29.65、補充開始 22.17 だった。
- ガード時間と補充終了の相互作用は HP 差で 25.03 だった。95% 信頼区間は 22.57 から 27.61 だった。
- 敵の選定に用いた 264 候補では、最も苦手な敵への勝ち点を最大化しても 0.375 だった。選定行列の外から取った 256 候補での最大値は 0.500 だった。試した設定と 5 体から得た値である。
- 既定設定の敵別勝ち点はラッシュ 0.016、バスター 0.875、シェル 0.344、ステップ 0.063、リペア 0.969 だった。
- 平均型の勝ち点は 0.763 で、最大最小型は 0.731 だった。平均型が勝てなかったシェルに、最大最小型は 32 戦すべて勝った。
- 5 体への特化は、どの設定も対象との 32 戦にすべて勝った。バスターへの特化は他の 4 体に全敗し、ラッシュへの特化はシェルにも全勝した。
- 既定、感度、相互作用、探索、先後の公平性の確認では 90 秒に達した戦闘はなかった。先後の公平性を調べた試合の最長は 72.9 秒だった。
- 既定の戦闘時間は攻撃 64.2%、ガード 4.0%、回避 0%、回復 22.7%、補充 8.4%、待機 0.8% だった。既定の回避閾値は 0.8 で、回避の条件を満たさなかった。
- 対戦の引数を入れ替えた 256 組で、HP と勝敗が反転し、時間は一致した。同設定同士の 256 戦はすべて引き分けた。別プロセスで再実行した 32 戦は経過ハッシュまで一致した。この確認は同じ Mac と Mono で行った。

[感度と信頼区間](results/latest/sensitivity.pdf) · [相互作用](results/latest/interactions.pdf) · [留保評価](results/latest/validation.pdf) · [敵ごとの成績](results/latest/specialization.pdf) · [行動と戦闘時間](results/latest/action_and_duration.pdf) · [独立候補](results/latest/independent_candidates.pdf)

## 全項目の端と 5 行動の優先

10 項目を同時に最小または最大にした設定と、5 行動を一つずつ優先した設定を、既定設定と同じ敵・留保シードで比べた。8 設定で計 1,280 戦を行い、既定設定の 160 戦は本実験の経過ハッシュと一致した。

- 全最小のバスター戦の勝ち点は 0.188 で、既定設定の 0.875 を下回った。組にした差は −0.688、95% 信頼区間は −0.875 から −0.469 だった。
- 全最大のバスター戦とリペア戦の勝ち点は 0 だった。どちらも既定設定との差は −0.875、95% 信頼区間は −0.969 から −0.750 だった。
- 攻撃優先はバスターに 0.906、ガード優先はラッシュに 0.688、回避優先はラッシュに 0.156 だった。回復優先はステップに 1.000、補充優先はシェルに 0.250 だった。5 設定すべてで、勝ち点が既定設定を下回る敵がいた。
- 攻撃・ガード・回避・補充の優先設定では、それぞれの行動時間の割合が 5 体平均で増えた。回復優先ではステップ戦の回復時間の割合が増えた。1 戦で回復できる回数は 5 回で、5 体平均の回復時間の割合は 22.4% だった。既定設定では 22.7% だった。

[固定した設定](results/latest/extremes_settings.csv) · [生データ](results/latest/extremes_matches.csv.gz) · [敵別の組比較](results/latest/extremes_paired.csv) · [敵別の行動時間](results/latest/extremes_actions.csv)

## 再実行

Unity 6000.3.29f1 の Mac 版に同梱された Mono と C# コンパイラを使った。別の場所に Unity を入れている場合は、`UNITY_MONO` に `MonoBleedingEdge` フォルダを指定する。リポジトリのルートで実行する。

```sh
uv venv --python 3.15.2 experiments/.venv
uv pip sync --python experiments/.venv/bin/python experiments/requirements.txt
experiments/.venv/bin/python -m ipykernel install --prefix experiments/.venv --name paramon --display-name 'Paramon (.venv)'
experiments/.venv/bin/jupyter nbconvert --to notebook --execute experiments/notebooks/experiment.ipynb --output /tmp/paramon_experiment.ipynb
experiments/.venv/bin/jupyter nbconvert --to notebook --execute experiments/notebooks/roster.ipynb --output /tmp/paramon_roster.ipynb
experiments/.venv/bin/jupyter nbconvert --to notebook --execute experiments/notebooks/figures.ipynb --output /tmp/paramon_figures.ipynb
experiments/.venv/bin/jupyter nbconvert --to notebook --execute experiments/notebooks/extremes.ipynb --output /tmp/paramon_extremes.ipynb
```

`results/runs/<日時>/` に生データ、条件、集計、図を保存する。図は 300 dpi の PNG、SVG、PDF の 3 形式で出力する。`results/latest` は直近の実験を指す。過去のフォルダは戦闘方式や敵設定の調整途中の結果を含む。中断時は `PARAMON_RUN=<日時>` を指定すると完了済みバッチを読み直す。同じ条件とソースのハッシュで再開する。
