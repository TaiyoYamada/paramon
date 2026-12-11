# パラモン

CSEd’27 AIコースで使用する、iPad横画面の3Dオートバトル。参加者はロボットのAI設定を変え、5体の敵や会場の参加者と対戦する。戦闘、履歴、着せ替えは端末内で動く。参加者同士の対戦にはBonjourが使えるローカルネットワークを使う。開催日は2027年2月20日。

## 起動する

1. Unity Hubで **6000.3.29f1** と **iOS Build Support** をインストールする。Macの検証ではXcode 27.2を使った。
2. このフォルダをUnity Hubに追加し、`Assets/Scenes/Dock.unity` を開いて再生する。ホームで「ひとりでバトル」を選び、相手を選ぶ。
3. iPad用に書き出すには、リポジトリ直下で `scripts/editor IOS` を実行する。`Builds/iOS/Unity-iPhone.xcodeproj` をXcodeで開き、署名チームを選んでiPadに転送する。会場機には同じバージョンを入れる。
4. 「みんなでバトル」で一方がルームを作り、もう一方がルームを探して参加する。初回はローカルネットワークの利用を許可する。

## 開発コマンド

検証には clang-format 23.1.2、SwiftFormat 0.59.1、SwiftLint 0.65.1、uv、Python 3、xcb を使う。RuffはMakefileで版を固定している。CIはmainへのpushを対象とし、Unityとローカルネットワークを利用できるセルフホストMacで実行する。

| コマンド | 内容 |
| --- | --- |
| `scripts/editor` | Unityのインポートとコンパイル |
| `scripts/editor Mac` | `Builds/Paramon.app` を生成 |
| `scripts/editor IOS` | iPad・ARM64向けXcodeプロジェクトを生成 |
| `scripts/capture` | Mac版から8画面を撮影し、Desktopの「Paramon スクリーンショット」に保存 |
| `scripts/editor Simulator` | Apple SiliconのiPadシミュレーター用Xcodeプロジェクトを生成 |
| `make format` | C#・Swift・Pythonを整形 |
| `make lint` | 形式と静的検査 |
| `make test` | アセット、ルビ、戦闘、通信を検証 |
| `make verify` | Lint・形式・テストをまとめて実行 |

撮影先は `scripts/capture /絶対パス` で変更できる。撮影用の対戦は一時プロフィールで実行する。Unityのログは `Logs/` に残る。Macでの画面撮影にはログイン中のグラフィカルセッションを使う。Xcodeのビルド・テストには `xcb` が必要。実験環境にはUnity内蔵のMonoとPythonのvenvを使う。

- [ゲームの仕様と設計](docs/architecture.md)
- [画面、ルビ、操作のデザイン](docs/design.md)
- [AI設定の範囲・単位・初期値](docs/parameters.md)
- [戦闘ルール、数値実験、再現手順](experiments/README.md)
- [戦闘方式の独立レビュー](docs/ai-review.md)
- [P2P通信とテスト](docs/network.md)
- [開発規約](CONTRIBUTING.md)
- [実機2台での確認項目](https://github.com/TaiyoYamada/paramon/issues/1)

iPadシミュレーターにインストールした版から撮影する場合は `scripts/capture-ipad <起動中のiPadのUDID> <保存先>` を使う。各画面を撮影用の設定で起動して、シミュレーターのフレームバッファをPNGに保存する。
