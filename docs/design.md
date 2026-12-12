# 画面と操作

iPadの横画面に合わせ、ホームの中央に自分のパラモンを置く。画面下の「きせかえ」「対戦成績」「パラメータ調整」「みんなでバトル」「ひとりでバトル」から各画面を開く。きせかえでは帽子、顔、上着、ズボン、靴、背中の6か所を別々に選び、中央の3Dモデルで見た目を確かめる。画面は黒と白を基調に、いま選んでいる項目と主な操作をオレンジで示す。

## パラメータ調整と保存

10項目を10段階で調整できる。スライダーの左右には、その方向に値を動かしたときの利点と欠点を常に表示する。項目や値を変えると、3Dモデルが距離や動作の変化を見せる。ためる時間を変えると、弾の種類も炎・氷・雷の順に切り替わる。攻撃のためや弾を撃つのをやめるかどうかは、相手の攻撃から予想されるダメージが中断とガードの両方の値に達するかで決まる。実際の対戦では、パラモンが相手の位置や自分の状態に応じて動きを選ぶ。

「設定を保存」では、設定に名前をつけて端末に最大20件保存できる。保存済みの設定を選ぶと、読み込み、上書き、削除ができる。きせかえと調整中の設定も端末に残る。

## ひとりでバトルと対戦成績

10種類の相手に5つの戦い方があり、最初から50体を選べる。相手を選ぶと戦い方と特別な技を確認できる。対戦場所は草原と未来都市、森の研究所、大きな滝の3つ。場所によって見た目が変わる。対戦のはじまりを同じにすると、相手ごとに毎回同じシードを使う。ばらばらにすると、対戦ごとにシードを引き直す。

対戦中は残りHP、エネルギー、行動、経過時間を表示する。再生速度を1倍と2倍で切り替えられる。対戦の勝敗、自分と相手の残りHP、対戦時間、選んだ相手、シード、設定を「対戦成績」に自動で保存する。保存した2件は、設定の値と対戦成績を並べて比べられる。更新前の対戦と設定も端末に残る。

「まとめて対戦」では、選んだ複数の相手と一度に対戦する。結果画面では、勝率、残りHP、時間、攻撃回数、命中率、回避率、回復量、エネルギー切れの回数から見たい数字を選ぶ。勝率は全対戦に占める勝利の割合。ほかの数字は対戦ごとの値と、それらの平均を表示する。回避率は相手の攻撃のうち、横によけて当たらなかった割合。前回の一括対戦と相手の組み合わせ、対戦のはじまりが同じなら、前回と今回の成績を並べて表示する。

## ローカル対戦

同じWi-Fiに接続したiPadで、片方がルームを作り、もう片方が検索して参加する。参加者が2人そろい、設定の交換が終わると、ルームを作った人が対戦を始められる。両端末の左側に自分のパラモンを表示する。結果は各端末の「対戦成績」に残る。

## 開発用撮影

開発用撮影では `Home`、`Dress`、`Settings`、`Presets`、`Enemies`、`Battle`、`Result`、`History`、`Batch`、`BatchResult`、`Multiplayer`、`Ruins`、`Falls` を指定できる。`Ruins` と `Falls` は森の研究所と大きな滝での対戦を開く。従来の `Analysis` は `History` と同じ画面を開く。

## 日本語と音

画面の漢字は読みを持つまとまりごとに組み、上段にひらがなのルビを描く。端末が持つ日本語フォントに依存しないよう、SIL Open Font LicenseのNoto Sans JPを同梱する。入力できる名前はかな、英数字、空白、ハイフンに絞る。ボタン、攻撃の命中、結果表示の音はゲーム内で合成する。

### 日本語フォントの再生成

画面文言を変えたら、リポジトリのルートで次を実行する。Google Fontsの固定リビジョンからNoto Sans JPを取得し、ウェイト600の静的フォントに変換する。画面文言に使う文字と、名前入力用のASCII・かな、全角句読点を残す。出力に入る更新日時は元フォントの日時に固定する。

```sh
(
set -e
export SOURCE_DATE_EPOCH=1667216068
font_build_dir=$(mktemp -d)
trap 'rm -r "$font_build_dir"' EXIT
python3 -m venv "$font_build_dir/venv"
"$font_build_dir/venv/bin/python" -m pip install fonttools==4.69.1
curl -fLsS 'https://raw.githubusercontent.com/google/fonts/295d98a7a0c17c68f1341eaeea354e7960ea70d3/ofl/notosansjp/NotoSansJP%5Bwght%5D.ttf' \
  -o "$font_build_dir/NotoSansJP.ttf"
printf '%s  %s\n' 'c2f3b4d463500a2ddcd3849cded1fceeb9fd6d1c32e6cbecd568453ba50fc68f' \
  "$font_build_dir/NotoSansJP.ttf" | shasum -a 256 -c -
"$font_build_dir/venv/bin/fonttools" varLib.instancer "$font_build_dir/NotoSansJP.ttf" \
  wght=600 --output "$font_build_dir/NotoSansJP-600.ttf"
cat Assets/Game/Presentation/*.cs > "$font_build_dir/text.txt"
"$font_build_dir/venv/bin/pyftsubset" "$font_build_dir/NotoSansJP-600.ttf" \
  --text-file="$font_build_dir/text.txt" \
  --unicodes='U+0020-007E,U+3000-30FF,U+FF01-FF65,U+2190,U+2192,U+2212' \
  --name-IDs='0,1,2,3,4,5,6,13,14,16,17' \
  --output-file=Assets/Game/Presentation/Resources/ParamonJapanese.ttf
)
```

ライセンス文は同じディレクトリの `NotoSansJP-LICENSE.txt` にある。
