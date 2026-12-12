# ローカル対戦

2台のiPad を同じ Wi-Fi に接続する。部屋を作る端末は Bonjour の `_paramon._tcp` を公開し、もう一方の端末は検索結果からその部屋に参加する。初回はローカルネットワークへのアクセスを許可する。ルーターで端末同士の通信が制限されている場合、同じ Wi-Fi でも部屋が見つからないことがある。

## Unity と Swift

`Assets/Game/Multiplayer/LocalMultiplayer.cs` から Swift の C インターフェイスを呼ぶ。Unity の `Update` で `Poll` を呼ぶと、そのフレームで部屋一覧と接続状態を更新し、メインスレッドで対戦開始や相手の操作を受け取れる。iOS 向け Xcode プロジェクトへ書き出すと、`NetworkBuildPostprocessor` が Swift ソースと `Network.framework` を UnityFramework に追加し、アプリの `Info.plist` に使用目的と Bonjour のサービス名を設定する。

衣装6枠と新しいパラメータを渡すため、通信形式は第2版を使う。第1版からの接続は名前交換時に拒否する。接続したら TCP でプレイヤー名と通信形式のバージョンを交換する。名前の交換が終わると 2 人が接続済みになる。ホストが対戦開始を送ると、同じ対戦設定とシードを双方の `MatchStarted` へ渡す。操作は送信順に届く。接続が切れた場合、再試行するとホストは部屋を開き直し、ゲストは部屋の検索に戻る。開き直した部屋では新しい対戦を始める。

TCP では 4 バイトのビッグエンディアンの長さに続けて UTF-8 の JSON を送る。JSON 部分は最大 65,536 バイト。各メッセージの種類は名前交換の `hello`、対戦開始の `match`、設定や操作を送る `action` の 3 種類。

## 通信テスト

リポジトリのルートから `cd native` で移動して実行する。

```sh
xcb -scheme ParamonNetwork -destination 'platform=macOS' test
```

テストは macOS の同じプロセスにホストとゲストを作り、Bonjour の検索、TCP 接続、名前と対戦設定とシードの一致、両方向の送信、切断と再試行を確認する。通信形式のバージョンが違う場合と、名前の交換前に対戦開始が届いた場合に接続を閉じることも確認する。iOS のアクセス許可画面と、別々の端末間の通信は実機で確認する。

- [Apple のローカルネットワークの説明](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy)
- [Apple の Network.framework への移行ガイド](https://developer.apple.com/documentation/technotes/tn3213-moving-from-multipeer-connectivity-to-network-framework)
- [Unity の iOS ネイティブプラグインの説明](https://docs.unity3d.com/6000.0/Documentation/Manual/ios-native-plugin-create.html)
