# 画面と操作

iPadの横画面に合わせ、ホームでは中央に自分のパラモンを置く。傾けたワードマークと、ボタンごとに異なるアイコンを描く。画面下から「きせかえ」「バトルノート」「バトルの設定」「みんなでバトル」「ひとりでバトル」を開く。きせかえではボディの色5種とアクセサリー4種を選び、中央の3Dモデルで見た目を確かめる。キャラクターを目立たせ、遊び方ごとにボタンを分ける構成はブロスタの日本語公式サイトを参照した。[ブロスタ公式](https://supercell.com/brawlstars/ja/)

## バトルと比較

「バトルの設定」で10項目のうち1つを選ぶと、現在値、範囲、短い説明が表示される。値はスライダーで変更できる。「くわしく見る」を押すと、値が行動にどう影響するかを読める。回復と補充は、開始時点の割合が終了時点の割合を超えないように2つの値を連動させる。

「ひとりでバトル」で、異なる行動をする5種類の相手を選ぶ。相手の色は選択画面で変更できる。戦闘中は左右の3Dモデルに加えて、残りHP、エネルギー、いまの行動、経過時間を表示する。再生速度は1倍と2倍を切り替えられる。

対戦が終わると、勝敗、自分と相手の残りHP、対戦時間を表示し、相手と10項目の設定を端末内のバトルノートに自動保存する。バトルノートで2件をAとBに割り当てると、残りHPと時間、設定値を横に並べて比較できる。残りHPの棒の最大は100。時間の棒は、選んだ2件のうち長い方を最大にする。変えた設定を色で示し、敵やシードの違う練習と、相手も設定を変えられる対戦では、比較条件の違いを表示する。

## ローカル対戦

同じWi-Fiに接続したiPadで、片方がルームを作り、もう片方が検索して参加する。参加者が2人そろい、設定の交換が終わると、ルームを作った人が対戦を始められる。両端末に自分のパラモンを左に表示する。結果は各端末のバトルノートに残る。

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
  --unicodes='U+0020-007E,U+3000-30FF,U+FF01-FF65' \
  --name-IDs='0,1,2,3,4,5,6,13,14,16,17' \
  --output-file=Assets/Game/Presentation/Resources/ParamonJapanese.ttf
)
```

ライセンス文は同じディレクトリの `NotoSansJP-LICENSE.txt` にある。
