# ローカル対戦

2台のiPad を同じ Wi-Fi に接続する。部屋を作る端末は Bonjour の `_paramon._tcp` を公開し、もう一方の端末は検索結果からその部屋に参加する。初回はローカルネットワークへのアクセスを許可する。ルーターで端末同士の通信が制限されている場合、同じ Wi-Fi でも部屋が見つからないことがある。

## Unity と Swift

`Assets/Game/Multiplayer/LocalMultiplayer.cs` から Swift の C インターフェイスを呼ぶ。Unity の `Update` で `Poll` を呼ぶと、そのフレームで部屋一覧と接続状態を更新し、メインスレッドで対戦開始や相手の操作を受け取れる。iOS 向け Xcode プロジェクトへ書き出すと、`NetworkBuildPostprocessor` が Swift ソースと `Network.framework` を UnityFramework に追加し、アプリの `Info.plist` に使用目的と Bonjour のサービス名を設定する。

学習した行動方針で両端末が同じ戦闘を再現できるよう、通信バージョンは第4版を使う。接続したら TCP でプレイヤー名と通信バージョンを交換し、バージョンが違えば対戦を始めず接続を閉じる。名前の交換が終わると、両者が対戦用のプロフィールを共有する。学習済みの設定には DQN の重みが入る。対戦用のプロフィールでは端末内の保存形式と別の版番号を使い、版番号が合わない設定で対戦を始めない。両端末は同じ重みとシードを使い、探索を行わずに戦闘を計算する。ホストが対戦識別子、設定、シードを送る。ゲストは識別子を受領確認で返し、ホストは待っている対戦と識別子が一致してから `MatchStarted` を通知する。ゲストにも同じ設定とシードを渡す。10 秒以内に確認が届かない場合は接続を閉じる。操作は送信順に届く。接続が切れた場合、再試行するとホストは部屋を開き直し、ゲストは部屋の検索に戻る。開き直した部屋では新しい対戦を始める。

TCP では 4 バイトのビッグエンディアンの長さに続けて UTF-8 の JSON を送る。JSON 部分は最大 65,536 バイト。各メッセージの種類は名前交換の `hello`、対戦開始の `match`、受領確認の `matchAck`、設定や操作を送る `action` の 4 種類。

## 通信テスト

リポジトリのルートから `cd native` で移動して実行する。

```sh
xcb -scheme ParamonNetwork -destination 'platform=macOS' test
```

テストは macOS の同じプロセスにホストとゲストを作り、Bonjour の検索、TCP 接続、名前と対戦設定とシードの一致、両方向の送信、切断と再試行を確認する。受領確認を返さず切断した場合にホストが対戦を始めないことも確認する。通信形式のバージョンが違う場合と、名前の交換前に対戦開始が届いた場合に接続を閉じることも確認する。iOS のアクセス許可画面と、別々の端末間の通信は実機で確認する。

- [Apple のローカルネットワークの説明](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy)
- [Apple の Network.framework への移行ガイド](https://developer.apple.com/documentation/technotes/tn3213-moving-from-multipeer-connectivity-to-network-framework)
- [Unity の iOS ネイティブプラグインの説明](https://docs.unity3d.com/6000.0/Documentation/Manual/ios-native-plugin-create.html)
