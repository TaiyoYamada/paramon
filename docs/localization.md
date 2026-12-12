# PARAMON の日本語と英語

画面の文言は [ja.json](../Assets/Game/Presentation/Resources/Localization/ja.json) と [en.json](../Assets/Game/Presentation/Resources/Localization/en.json) に置く。両方で同じキーを使う。表示文からキーを引いたり、翻訳のために外部サービスへ接続したりしない。Unityの[文字列表](https://docs.unity3d.com/Packages/com.unity.localization@1.5/manual/StringTables.html)と同じく、キーとロケールで文字列を選ぶ。既存のIMGUIとルビの処理を生かし、起動と切り替え時にだけ組み込みの JsonUtility でローカルの表を読み込む。

最初の言語は日本語。ホーム右上の「設定」で切り替えると、パラメータ、装備、過去の項目の表示名も更新し、選択を PlayerPrefs の Paramon.Language に保存する。対戦相手はルール版と番号で照合する。旧ルールの記録と参加者が付けた名前は原文を残す。通信プロトコルと戦闘の分岐に翻訳文は使わない。

1. 新規文言には画面または機能と用途を示す固定キーを付け、両言語の表に追加する。例は options.title。文言を直すときはキーを変えない。
2. 通常の文字は L.T で取り出す。数値を文中に入れるときは L.F と C# の複合書式を使う。訳に応じて引数の位置を変えられる。例は stagepreview.hp_heal_complete。
3. 日本語の漢字には「［時間{じかん}］」の形式で読みを付ける。L.F で使う文だけは「［時間{{じかん}}］」のように波括弧を二重にする。
4. scripts/font で同梱フォントを更新する。make verify は日英のキー、空欄、重複、差し込み値、ルビを調べる。サイズと改行は実際の画面で確認する。UIテストやE2Eテストは行わない。
5. Mac の例は以下。撮影時の言語指定は保存しない。

```sh
scripts/editor Mac
scripts/capture "$HOME/Desktop/PARAMON 6/設定" options
PARAMON_CAPTURE_LANGUAGE=en scripts/capture "$HOME/Desktop/PARAMON 6/English/Settings" options
```

通信の許可を求めるダイアログの言語は iPadOS が選ぶ。Appleの [InfoPlist.strings](https://developer.apple.com/library/archive/documentation/General/Reference/InfoPlistKeyReference/Articles/AboutInformationPropertyListFiles.html) に従い、native/Resources の各言語の .lproj を書き出し時にアプリへ組み込む。アプリ内の切り替えは OS の言語設定を変更しない。
