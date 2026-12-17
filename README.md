# PARAMON

iPadで報酬を設計し、対戦を通してキャラクターに作戦を学ばせる3Dオートバトル。「攻撃を当てる」「よける」「ガードする」「勝つ」「HPを50以上残して勝つ」「12秒以内に勝つ」の6項目に点数をつける。学習前後の結果を比べ、ねらいと違ったら配点を変えて学習し直す。学習と対戦は端末内で処理し、近くの人とはBonjourを使って同じWi-Fiで対戦する。

## 起動する

1. Unity Hubで **6000.3.29f1** と **iOS Build Support** をインストールする。Macの検証ではXcode 27.2を使った。
2. このフォルダをUnity Hubに追加し、`Assets/Scenes/Dock.unity` を開いて再生する。ホームで「AIをそだてる」を選ぶ。
3. iPad用に書き出すには、リポジトリ直下で `scripts/editor IOS` を実行する。`Builds/iOS/Unity-iPhone.xcodeproj` をXcodeで開き、署名チームを選んでiPadに転送する。会場機には同じバージョンを入れる。
4. 「ふたりでバトル」で一方がルームを作り、もう一方がルームを探して参加する。初回はローカルネットワークの利用を許可する。

ホーム右上の「設定」で日本語と英語を切り替えられる。設定から利用規約案とプライバシーポリシー案も読める。

2027年2月20日のCSEd’27 AIコースで使う時間配分と実演の手順は[講師用の進行案](docs/workshop.md)にまとめた。

## 最初の実験

1. 「ごほうびを決める」で、勝利、命中、回避、ガード、HPを50以上残した勝利、12秒以内の勝利の配点を決める。初期値は命中と回避が各1点、ほかは0点。まずはこの配点で「学習スタート」を押す。
2. 岩の巨人とマシンウルフを相手に計96戦の練習を終えたら、学習前後の勝ち数や命中数を比べる。練習していないドラゴンにも同じ作戦が通じたか確かめる。
3. 結果を控え、「ごほうびを変える」で命中の配点だけを上げ、最初から学習し直す。攻撃を当てた回数と、勝った回数の両方に注目する。配点が違うので合計点だけでは比べない。
4. 「ひとりでバトル」で別の相手に挑むか、「ふたりでバトル」で近くの人と対戦する。学習した作戦はどちらにも使える。

## 開発コマンド

検証には clang-format 23.1.2、SwiftFormat 0.59.1、SwiftLint 0.65.1、uv、Python 3、xcb を使う。RuffはMakefileで版を固定している。CIはmainへのpushを対象とし、Unityとローカルネットワークを利用できるセルフホストMacで実行する。

| コマンド | 内容 |
| --- | --- |
| `scripts/editor` | Unityのインポートとコンパイル。各書き出しも含め、ログにシェーダーのコンパイルエラーがあれば失敗として扱う |
| `scripts/editor Mac` | `Builds/Paramon.app` を生成 |
| `experiments/.venv/bin/python scripts/texture_report.py Logs/Mac.log` | Unityの出力に含まれる画面・背景画像を容量順に表示 |
| `scripts/editor IOS` | iPad・ARM64向けXcodeプロジェクトを生成 |
| `scripts/capture` | Mac版から3舞台、勝利と敗北、振り返りを含む標準セットを撮影し、Desktopの「PARAMON 7」に保存 |
| `scripts/capture /保存先 settings` | 設定関連の画面を撮影。対象は scripts/capture-pages の settings を参照 |
| `scripts/capture /保存先 speeds` | 同じ対戦場面の1倍・2倍・3倍の表示を撮影 |
| `scripts/capture /保存先 effects` | 開幕と、弾、ガード、命中、回復、補充、炎、氷、雷、直接攻撃、回避、ためる動きを撮影 |
| `scripts/capture /保存先 inspect` | きせかえで選んだ6か所を拡大して撮影 |
| `scripts/capture-models /保存先 showcase` | 3会場を順に使い、相手30体を1体ずつ大きく撮影 |
| `scripts/capture /保存先 clothes` | 着替える6か所、装備なし、左右の向きを含む9枚を撮影 |
| `scripts/capture /保存先 details` | 保存数やシードの選択、以前の値との比較、HPが変化した場面と2戦の行動比較を含む46枚を撮影 |
| `scripts/capture /保存先 components` | 通常時と押したときのボタンを7色、3通りの幅で撮影 |
| `scripts/capture /保存先 rooms` | 通信せずにルームの検索から入室・切断までの見本6枚を撮影 |
| `scripts/capture /保存先 options` | 設定、利用規約案、プライバシーポリシー案を各1枚撮影 |
| `PARAMON_CAPTURE_LANGUAGE=en scripts/capture /保存先 options` | 同じ3画面を英語で撮影 |
| `scripts/capture-models /保存先 opening` | 3舞台を順に使い、対戦開始から0.45秒の姿を30体分撮影 |
| `scripts/capture-models /保存先 attacks` | 敵30体の固有技を1体につき1枚撮影 |
| `scripts/capture-models /保存先 moves` | 相手選択の「わざを見る」を30体分撮影 |
| `scripts/capture-motion Melee 132` | 直接攻撃の前後を毎秒60コマ、132枚（2.2秒）で撮影し、Blenderで効果音付きのMP4に変換 |
| `scripts/capture-motion Duel4 3000` | `Duel1`〜`Duel30` で相手を選び、初期設定・固定シードで入場から結果表示の2秒後まで撮影。ステージは番号順に交代し、指定したコマ数を上限にする |
| `scripts/capture-models /保存先` | 敵30体の選択画面を1体につき1枚撮影 |
| `scripts/editor Portraits` | 主人公の顔と衣装の見本を再生成。敵の顔は[Blenderの撮影手順](docs/art.md)を参照 |
| `scripts/font` | 表示に使う文字を集め、本文・太字・見出し用の3ファイルを再生成 |
| `scripts/editor Simulator` | Apple SiliconのiPadシミュレーター用Xcodeプロジェクトを生成 |
| `make format` | C#・Objective-C++・Swift・Pythonを整形 |
| `make lint` | 形式と静的検査 |
| `make test` | アセット、ルビ、戦闘、通信を検証 |
| `make verify` | Lint・形式・テストをまとめて実行 |

動きの確認には `scripts/capture-motion ページ名 コマ数 保存先` を使う。Mac版を事前にビルドする。`Replay` でHPが動いた時点から0.5倍再生、`ReplayBoth` で同時に両者が被弾した時点から、`ReplayMoving` で移動中に弾が当たる0.5秒前から、`Full` と `FullWin` で対峙から決着まで、`Opening` で対峙から、`FinishWin` と `FinishLoss` で決着の0.6秒前から、`Melee`、`Evading`、`Guard`、`Salvo`、`Fire`、`Ice`、`Lightning`、`Heal`、`Refill`、`Impact` で対象の動きの0.65秒前から記録を描画する。保存先の既定値はDesktopの「PARAMON 7/動き」。`Logs/Motion` に確認用の連番を残すので、長い録画では空き容量に注意する。書き出し時は[コマごとに時間を進める](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Time-captureFramerate.html)ため、表示性能の計測には使わない。

Mac版の動画撮影では [UnityのAudioRenderer](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioRenderer.html) でゲームの出力を映像と同時に記録する。マイクやMacのほかのアプリの音は録音しない。収録中はスピーカーからゲームの音は出ない。音を切った状態で保存してあれば、撮影した動画でも音は鳴らない。通常の対戦で決着直前に入るスロー演出は、時間の比較用に動画撮影では省く。

撮影先は `scripts/capture /絶対パス` で変更できる。撮影用の対戦は一時プロフィールで実行する。Unityのログは `Logs/` に残る。撮影時には一辺が1024ピクセル以上の画像について、読み込み後の解像度、圧縮方式、繰り返し方法を `Texture` で始まる行に出す。Macでの画面撮影にはログイン中のグラフィカルセッションを使う。Xcodeのビルド・テストには `xcb` が必要。実験環境にはUnity内蔵のMonoとPythonのvenvを使う。

- [ゲームの仕様と設計](docs/architecture.md)
- [画面、ルビ、操作のデザイン](docs/design.md)
- [作戦が使う行動パラメータの範囲・単位・初期値](docs/parameters.md)
- [戦闘ルールと30体の固有技](docs/battle.md)
- [バランス実験の結果と再現手順](experiments/README.md)
- [利用規約案とプライバシーポリシー案の扱い](docs/legal.md)
- [戦闘方式の独立レビュー](docs/ai-review.md)
- [P2P通信とテスト](docs/network.md)
- [開発規約](CONTRIBUTING.md)
- [実機2台での確認項目](https://github.com/TaiyoYamada/paramon/issues/1)

iPadシミュレーターにインストールした版から撮影する場合は `scripts/capture-ipad <起動中のiPadのUDID> <保存先>` を使う。各画面を撮影用の設定で起動して、ゲームから描画完了を受け取ったらPNGに保存する。90秒経っても通知が来ない場合は撮影を中止する。

`PARAMON_CAPTURE_PROFILE=1 scripts/capture-ipad booted Logs/iPad Home` で起動から2秒待ち、1,200フレームの描画間隔を測ってから撮影する。計測時だけ待ち時間の上限を180秒に延ばす。平均fpsとフレーム間隔の中央値、95・99パーセンタイルはMacのターミナルに表示し、起動ログは保存先の `logs/` に残す。カウンターを取得できない項目は -1 と記録する。シミュレーターの値はMacの負荷にも左右されるため、実機の性能評価には使わない。

第3引数を省略すると標準セットを撮影する。`Home` や `Settings` を指定すると、既定の番号でその画面を1枚撮影する。`settings`、`speeds`、`effects`、`clothes`、`inspect`、`showcase`、`details`、`rooms`、`options` を指定すると、Mac版と同じページ順、番号、ファイル名で各セットを撮影する。引数は大文字と小文字を区別する。英語で撮影する場合は `PARAMON_CAPTURE_LANGUAGE=en scripts/capture-ipad booted /保存先 options` を使う。どちらの版もページ名、順序、ファイル名の一覧は [scripts/capture-pages](scripts/capture-pages) にある。
