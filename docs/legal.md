# 利用ルールとプライバシーの公開前確認

アプリ内の文案は公開前の案。Appleの標準EULAを差し替えず、補足の利用ルールとして扱う。事業者、問い合わせ先、施行日を決めてから正式な文書を用意する。広告・課金なし、国内の子ども向けワークショップでの利用を前提とする。

## 確認したデータの流れ

- `ParamonGame.cs` はプレイヤー名、調整値、見た目、名前付き設定を `PlayerPrefs` に保存し、対戦日時、相手名、結果、設定などの履歴も同じ端末に保存する。消音設定も保存する。設定名やプレイヤー名に実名などを入力できるため、入力しないよう案内する。
- `LocalSession.swift` はBonjourでルーム名を近くの端末に知らせ、ローカルネットワークで接続する。プレイヤー名、調整値、見た目、対戦に必要な情報を相手に送る。通信はTLSなし。相手端末の履歴に名前が残りうるため、接続先と通信の保護を公開前に再検討する。
- 個別の名前付き設定は削除できる。全データを消す画面は確認できない。iOSではアプリ削除による端末内データの削除を想定するが、バックアップや相手端末の履歴は別に扱う必要がある。実機で確認する。
- UnityのAnalytics、広告、課金、クラッシュ報告は `UnityConnectSettings.asset` で無効。アプリの外部サーバー送信は確認したソースには見当たらないが、SDK・ビルド設定やOSによる通信を含め公開前に実機で確認する。撮影用の起動引数では画像や音声をファイルに出力するため、配布ビルドでの扱いを確認する。

## 公開前に決めること

運営主体、問い合わせ先、施行日、対象地域、保護者への案内、データの保存期間とバックアップ・削除方法を確定する。実際の配布物とSDKの通信を調べ、プライバシーポリシーとApp Storeの申告を一致させる。将来、個人情報の取得や外部送信を追加する場合は、子どもの同意に関する取扱いを含めて見直す。内容は公開前に法務確認を受ける。

## 参照先

- [Apple標準EULA](https://www.apple.com/legal/internet-services/itunes/dev/stdeula/)
- [Apple App Privacy Details](https://developer.apple.com/app-store/app-privacy-details/)
- [Apple App Review Guidelines](https://developer.apple.com/app-store/review/guidelines/)
- [App Store Connectのプライバシー情報管理](https://developer.apple.com/help/app-store-connect/manage-app-information/manage-app-privacy/)
- [個人情報保護委員会：法改正について](https://www.ppc.go.jp/files/pdf/260717_kaiseihounitsuite.pdf)
