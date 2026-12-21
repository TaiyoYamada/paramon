# PARAMON

iPad で報酬を設計し、対戦を通してキャラクターに作戦を学ばせる 3D オートバトル。学習と対戦は端末内で処理し、同じ Wi-Fi の相手とは Bonjour で対戦する。

## 必要なもの

- Unity 6000.3.29f1（iOS Build Support を含む）
- Xcode 27.2
- uv、Python 3、clang-format 23.1.2、SwiftFormat 0.59.1、SwiftLint 0.65.1、xcb

## 起動する

1. Unity Hub にこのフォルダを追加し、`Assets/Scenes/Dock.unity` を開いて再生する。
2. iPad で動かすときは `scripts/editor IOS` を実行し、`Builds/iOS/Unity-iPhone.xcodeproj` を Xcode で開いて転送する。

## コマンド

| コマンド | 内容 |
| --- | --- |
| `scripts/editor` | インポートとコンパイル |
| `scripts/editor Mac` | `Builds/Paramon.app` を書き出す |
| `scripts/editor IOS` | iPad 向けの Xcode プロジェクトを書き出す |
| `scripts/editor Simulator` | iPad シミュレーター向けの Xcode プロジェクトを書き出す |
| `scripts/capture` | Mac 版から画面を撮影する（[撮影の手順](docs/capture.md)） |
| `make format` | 整形 |
| `make lint` | 形式と静的検査 |
| `make test` | アセット、ルビ、戦闘、通信を検証 |
| `make verify` | lint とテストをまとめて実行 |

CI は main への push で、セルフホストの Mac 上で走る。

## ドキュメント

- [ゲームの仕様と設計](docs/architecture.md)
- [画面、ルビ、操作のデザイン](docs/design.md)
- [行動パラメータ](docs/parameters.md)
- [戦闘ルールと 30 体の固有技](docs/battle.md)
- [撮影の手順](docs/capture.md)
- [バランス実験](experiments/README.md)
- [P2P 通信とテスト](docs/network.md)
- [利用規約案とプライバシーポリシー案](docs/legal.md)
- [戦闘方式の独立レビュー](docs/ai-review.md)
- [開発規約](CONTRIBUTING.md)
