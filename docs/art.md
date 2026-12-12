# PARAMON の美術素材

Unity が読み込むデータはリポジトリに含める。遊ぶときも、Unity で書き出すときも外部の画像サービスにアクセスしない。生成用の Blender は 5.2.3 LTS を使用した。撮影と見比べには `Logs/ArtDirection/` を使う。アプリに入れるのは採用した画像とモデルだけ。

## 地面

[Poly Haven の CC0 素材](https://polyhaven.com/license)から次の3点を選んだ。色と凹凸を別々に扱えるため、影や植生を変えても足元の土の粒や落ち葉の形が残る。配布元の 1K JPG の Diffuse と Normal (GL) をそのまま収録している。Unity では繰り返し表示し、法線は Normal Map として読み込む。

| 会場 | 素材と作者 | 色の MD5 | 法線の MD5 |
| --- | --- | --- | --- |
| 草原 | [Park Dirt](https://polyhaven.com/a/park_dirt) · Christopher Melani | `886c84c87cc21d5379675dfa404c9cc9` | `ce48b10becd7bd2146771909a076b74d` |
| 研究所 | [Forest Floor](https://polyhaven.com/a/forest_floor) · eye-candy.xyz | `d67f308e4b8be6a65989e8dc76ec40fe` | `7cb480d082527766acdf3b6c8cba50f4` |
| 滝 | [Grass Path 2](https://polyhaven.com/a/grass_path_2) · Rob Tuytel | `48cebe95af233211c9469a9bfe2f42f2` | `aa04d930b6af2bd7e3252e31776822bd` |

取得時に [Poly Haven の配布情報](https://polyhaven.com/our-api)と照合した。MD5 は配布元の同一ファイルを特定するための記録。ファイル名は `Assets/Game/Stage/Resources/<素材ID>_diff_1k.jpg` と `<素材ID>_nor_gl_1k.jpg`。射影と濃淡は `Enamel.shader`、風に動く草と小石は `Landscape.cs` と `Wild.shader` にある。勝敗の計算には使わない。

## 撮影と再制作

リポジトリ直下から次を実行する。キーは指を載せる面と外装を別々に作り、天面の高さを変えて照明を計算する。通常と押下を並べて7色を収録する。大きなパネルは9分割で描き、四隅の留め具が横に伸びないようにする。

```sh
blender=/Applications/Blender.app/Contents/MacOS/Blender
"$blender" -b --python-exit-code 1 --python scripts/render_keys.py -- --height 288 --samples 192
"$blender" -b --python-exit-code 1 --python scripts/render_keys.py -- --panel --height 768 --samples 192
"$blender" -b --python-exit-code 1 --python scripts/render_mark.py -- --width 2016 --samples 128
cp Logs/ArtDirection/Mark.png Assets/Game/Presentation/Resources/
"$blender" -b --python-exit-code 1 --python scripts/render_badges.py -- --size 768 --samples 192
"$blender" -b --python-exit-code 1 --python scripts/render_dock.py -- --samples 768 --output "$PWD/Assets/Game/Presentation/Resources/Dock.png"
"$blender" -b --python-exit-code 1 --python scripts/render_navigation.py -- --samples 512 --output "$PWD/Assets/Game/Presentation/Resources/Navigation.png"
"$blender" -b --python-exit-code 1 --python scripts/render_app_icon.py -- --design portrait --size 1024 --samples 256
"$blender" -b --python-exit-code 1 --python scripts/render_elements.py -- --size 512 --samples 256
"$blender" -b --python-exit-code 1 --python scripts/render_tags.py -- --samples 640 --output "$PWD/Assets/Game/Presentation/Resources/Tags.png"
"$blender" -b --python-exit-code 1 --python scripts/render_versus.py -- --samples 64
"$blender" -b --python-exit-code 1 --python scripts/render_lineup.py -- --samples 192
"$blender" -b --python-exit-code 1 --python scripts/render_finish.py -- --height 448 --samples 256
"$blender" -b --python-exit-code 1 --python scripts/render_conditions.py -- --size 512 --samples 192
cp Logs/ArtDirection/AppIcon/portrait-1024.png Assets/Artwork/AppIcon.png
"$blender" -b --python-exit-code 1 --python scripts/render_workshop.py -- --size 512 --samples 256
"$blender" -b --python-exit-code 1 --python scripts/render_balloon.py -- --width 1728 --samples 512
"$blender" -b --python-exit-code 1 --python scripts/render_crest.py -- --height 768 --samples 384
"$blender" -b --python-exit-code 1 --python scripts/render_battle_badges.py -- --size 768 --samples 384
for atlas in Badges Elements Finish Conditions Workshop Balloon Crest BattleBadges; do
    cp "Logs/ArtDirection/$atlas/$atlas.png" Assets/Game/Presentation/Resources/
done
"$blender" -b --python-exit-code 1 --python scripts/render_header.py -- --height 320 --samples 192
"$blender" -b --python-exit-code 1 --python scripts/render_fader.py -- --size 256 --samples 128
"$blender" -b --python-exit-code 1 --python scripts/render_adjusters.py -- --scale 4 --samples 384 --output "$PWD/Assets/Game/Presentation/Resources/Adjusters.png"
"$blender" -b --python-exit-code 1 --python scripts/render_gauges.py -- --samples 512
"$blender" -b --python-exit-code 1 --python scripts/render_timecode.py
"$blender" -b --python-exit-code 1 --python scripts/render_replay.py -- --samples 512
"$blender" -b --python-exit-code 1 --python scripts/render_collectors.py -- --scale 4 --samples 384 --output "$PWD/Assets/Game/Presentation/Resources/Collectors.png"
"$blender" -b --python-exit-code 1 --python scripts/render_venues.py -- --scale 4 --samples 384
"$blender" -b --python-exit-code 1 --python scripts/render_switches.py -- --production --samples 384
"$blender" -b --python-exit-code 1 --python scripts/render_wardrobe.py -- --final
"$blender" -b --python-exit-code 1 --python scripts/render_turn.py -- --final
cp Logs/ArtDirection/Controls/{Header,Fader}.png Assets/Game/Presentation/Resources/
cp Logs/ArtDirection/Keys3D/{Keys,Panel}.png Assets/Game/Presentation/Resources/
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --width 4096 --samples 512 --output "$PWD/Logs/ArtDirection/LaunchBay.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --launch --width 1440 --samples 768 --output "$PWD/Assets/Artwork/FirstFrame.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --reflection --width 2048 --samples 512 --output "$PWD/Assets/Game/Stage/Resources/HangarLight.exr" --preview "$PWD/Logs/ArtDirection/HangarLight.png"
cp Logs/ArtDirection/LaunchBay.png Assets/Game/Stage/Resources/
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --workshop --width 2048 --samples 384 --output "$PWD/Logs/ArtDirection/WorkshopRoom.png"
cp Logs/ArtDirection/WorkshopRoom.png Assets/Game/Presentation/Resources/Hangar.png
```

調整キーは上から通常、選択中、通常の押下、選択中の押下の4段を撮る。値の窓とアイコン用のくぼみを彫り、天板が沈むときも金属枠に埋もれない高さにしている。Unityでは押下しても当たり判定を動かさず、天板上の文字と値だけを2ポイント下げる。

相手のカードは4列5行に、通常10種、選択中10種の順に並べる。左上を0番とし、右へ進む。顔は相手の戦い方に合わせて差し替え、名前の札の手前で切る。「まとめて対戦」では、黄色の枠は今見ている種類、右上の数字と5つの印は選んだ数と戦い方を表す。会場ボタンは調整キーと同じ4段を使い、押すと会場の写真と名前が一緒に沈む。

設定の保存、結果の数値、一括対戦で選ぶ行には、同じ4段の `Switches.png` を横に3分割して使う。端を5%ずつ残し、中央だけ伸ばす。チェックは `Checks.png` の左が空、右が選択中。

格納庫はホームときせかえで共通。格納庫の戸口から草原の原画が見える。室内をあらかじめ描くため、主人公の足元に落ちる影とキャラクターの動きだけを端末上で計算できる。レンズを変更するときは `LaunchBay.cginc` とホームのカメラ、足元の床の境界を同時に確認する。

iPadの起動中はホームと同じ格納庫を表示する。[Appleの起動画面の設計指針](https://developer.apple.com/design/human-interface-guidelines/launching)に合わせ、変わる服装や操作できないボタンは描かない。iPadOS 27.2のシミュレータではUnityの標準Storyboardを使っている間は黒い画面が残り、横長の画像を中央に表示すると縦向きで白い余白が出た。上下を描き足し、縦横どちらも覆う1440×1440のRGB画像を等倍で中央に置く。中央の高さ900ポイントの範囲がホームの縦画角32度に対応する。各端末で見える範囲は少し異なる。

`Harness.LaunchImage` は[アプリ本体の画像カタログ](https://developer.apple.com/documentation/technotes/tn3118-debugging-your-apps-launch-screen)に `ParamonBay` を登録し、[`UILaunchScreen`](https://developer.apple.com/documentation/bundleresources/information-property-list/uilaunchscreen) から参照する。Unityが画面を引き取るときに `ParamonLaunch.mm` が同じ画像を重ね、最初のフレームを[描き終える](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WaitForEndOfFrame.html)と0.12秒で消す。Unityの更新時には[出力先の構成](https://docs.unity3d.com/Manual/StructureOfXcodeProject.html)と `UnityAppController` のフック、起動時の画面収録を確認する。OSが以前の起動画面を保持することがあるため新しいシミュレータでも確認する。

反射用には同じ部屋を高さ1.4 mの位置から全方向に撮る。EXRは2対1、RGB各16ビット浮動小数点。確認用のPNGは明るい部分を圧縮しているため代用できない。Unityで[鏡面反射用の処理](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporterSettings-cubemapConvolution.html)をして一辺256のキューブマップに変換する。入室時に切り替えるため、動いている間に全方向を撮影し直す必要はない。

屋外と同じ照明では白い胸板に強い光が集まった。格納庫では正面の光を左に寄せ、入口からの暖かい光で縁を照らす。冷たい逆光も試したが、白い顔の下半分が青黒くなった。対戦に移ると空の反射と屋外の2灯に戻す。

設定の保存、対戦成績、通信ルーム、一括対戦では格納庫を整備机の側から撮影した `Hangar.png` を使う。戸口の夕日と床への映り込みを同じ照明で描く。

## 全周の遠景と圧縮

Blenderの正距円筒カメラで俯角15度から仰角30度までを描く。手前は実際の3Dの草、地面、影で、奥の森と建物は全周画像。水平だけを繰り返し、`Backdrop.shader` で経度の境界をまたぐ微分の差を直す。試作は `--width 3072 --samples 3`。草原、研究所、滝を作り直すには次を実行する。

```sh
mkdir -p Logs/ArtDirection/World
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Grassland --width 14336 --samples 160 --output "$PWD/Logs/ArtDirection/World/GrasslandSky.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Ruins --width 12288 --samples 112 --output "$PWD/Logs/ArtDirection/World/RuinsSky.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Falls --width 16384 --samples 256 --output "$PWD/Logs/ArtDirection/World/FallsSky.png"
cp Logs/ArtDirection/World/{GrasslandSky,RuinsSky,FallsSky}.png Assets/Game/Stage/Resources/
```

滝では水のメッシュに[頂点の色属性](https://docs.blender.org/api/main/bpy.types.AttributeGroupMesh.html)を付け、同じカメラで水の見える割合、落下時間、筋ごとの位相をRGBに保存する。上端との高低差を h m として、緑は `sqrt(2h/9.81)/4`。二段の滝では各段で時間がゼロに戻る。手前の枝や岩で隠れた場所は黒、霧や輪郭は見える割合で3成分すべてが小さくなる。

```sh
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Falls --flow --width 8192 --samples 32 --output "$PWD/Logs/ArtDirection/World/RiverFlow.png"
cp Logs/ArtDirection/World/RiverFlow.png Assets/Game/Stage/Resources/
```

Unity側では `RiverFlow.png` を色補正せず、緑と青を赤で割って時間と位相を戻す。現在の再生時刻から各点への落下時間を引くと、その水が上端を通った時刻になる。同じ時刻の水に同じ明暗を乗せて流す。背景の座標や岩は動かさない。`scripts/capture-motion Flow 195` でカメラを固定した相手選択画面を撮れる。

Unityの [TextureImporter](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporter.SetPlatformTextureSettings.html) で iPad は ASTC 4×4、Mac は BC7 に指定する。元の寸法にミップマップを付けたままでは、明示指定後もRGBA32になった。草原の縮小画像を外すと24.5 MBになるが、遠景のぼかしに必要なため、全周画像の各辺を2の累乗へ切り上げ、縮小画像を含めて圧縮する。草原は16,384×2,048で42.7 MB。横幅は [Apple GPUの仕様表](https://developer.apple.com/metal/Metal-Feature-Set-Tables.pdf) にあるApple3の2Dテクスチャ上限に当たる。画角の決まった格納庫と整備室には縮小画像を持たせない。画像サイズはUnityの書き出しログにある `Used Assets` の値で、iPad実機のメモリ使用量は別途測る。

## UIの画像と出力サイズ

ホームの吹き出しは操作できる範囲が360×120で、周囲の影のために各辺に36ずつ余白を取る。余白のうち外側24で影を透明にする。Blenderで4倍の1728×768として出力し、文字とタップ範囲は本体の位置を使う。

画像を画面上で小さく描くとき、縮小用の画像がないとロゴや行動アイコンの輪郭に階段が出る。背景の整備室を除き、UIのミップマップは残す。これを保ちながら圧縮するため、固定の枠に描く画像は[縦横を近い2の累乗に合わせる](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporterNPOTScale.html)。リプレイの卓ときせかえの部位カードは、大きいiPadでも奥行や細い縫い目を残すため上の寸法にそろえる。キー・見出し・ロゴは描画時に画像の縦横比を使うため元の寸法を維持する。

`scripts/editor Mac` の実行後、`Logs/Mac.log` の `Used Assets` にUnityが出力した概算値を集計できる。差を比べるときは、最初のログを別名で保存し、次の書き出しの後に次のように渡す。

```sh
experiments/.venv/bin/python scripts/texture_report.py Logs/before.log Logs/Mac.log
```

対象はPresentationとStageのResources直下のPNG。差は新しい値から古い値を引いたもの。元のPNGや配布用ファイルのサイズ、実行時のメモリ量とは異なる。素材に変更がないと、Unityが集計を省略する場合がある。画面は同じ寸法で撮影し、文字の周囲、金属の縁、アトラスの境界を目視で比べる。

## 会場選択の画像

3会場とも対戦用の風景を別のカメラから撮る。640×256の横長の画像を高さ55の枠に収める。草原と研究所の遠くの山や空に使う原画は `scripts/stages/art` に置き、会場ボタンの画像とは分ける。

```sh
for world in Grassland Ruins Falls; do
    "$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- "$world" --card --width 640 --samples 256 --output "$PWD/Assets/Game/Stage/Resources/$world.png"
done
```

## ロゴ

ホームのロゴは文字の輪郭を座標で描き、天面と下の層の厚みを変えて撮影する。「O」の耳と目は主人公から取り入れた。ゲーム内では横幅423の枠に縦横比を保って置く。

左側の「きせかえ」と「対戦成績」は、台座と名前の板を一緒に成形してある。`Dock.png` の上段は通常、下段は押したとき。216角の絵の左上から、絵柄の中心は (108, 85)、文字の中心は (108, 163) に置き、押したときだけ両方を7下げる。下の主ボタンを横切る光は、細い線と周りのぼけを1枚にし、天面の内側で動かす。

`Navigation.png` は左から音あり、消音、戻る、明るいボタンの進む矢印、暗いボタンの進む矢印。特に対戦成績で相手とシードを比べるボタンは小さいため、白い矢印を使っている。

## 50体の見分け方

[モデルを再制作](architecture.md#3d素材)するとき、`scripts/generate_actors.py` の `PALETTE` がスピード型と主人公の色、`COATINGS` が大技・ガード・よける・回復の順で並べた色になる。目や口、白い反射、ゴム部分には色を上書きしない。材質ごとに金属度・滑らかさ・発光の3値を単精度で書き、続く15バイトに5通りのRGBを書く。同じ形状を戦い方の数だけ複製せずに、共有するメッシュに対応する材質を割り当てる。

元の色の写真は `Portraits/1.png` から `10.png`、残りは番号の後に `-1` から `-4` を付ける。会場での姿と顔の表示を見比べるときは、Mac版のビルド後に `scripts/capture-models "$HOME/Desktop/PARAMON 4/相手50体" variants` で全50枚を保存する。戦闘結果の計算や記録の形式には、色の情報は加えていない。

## 服と関節の陰影

密着した部分と、体から離れて動く部分を分けるために、Blenderで各頂点の周りの空間を調べる。法線方向ほど密に半球に4,096本の光線を飛ばし、近くで遮られた量から開放度を定める。服や装備が外れたあとも影が残るのを避けるため、素体には取り外せる服の影を焼かない。同じ関節は18 cm、親子の関節は10.5 cm、その他の組み合わせは6.5 cmまでの影を使う。

`scripts/generate_actors.py` の引数 `-- --ao-samples 64 --output Logs/ArtDirection/Contact/64` で低サンプルの試作を別の場所へ書き出せる。本番は標準の4,096本。形状の一部を調整した場合は `-- --species 5 9` のように相手の種類を指定して書き出せる。共通のパレットやバイナリ形式を変更したときは全員を作り直す。Unityでは [Mesh.colors32](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Mesh-colors32.html) のアルファに入れ、`ActorSurface.shader` で明るさと反射を調整する。目やランプの光には掛けない。


頂点色の赤には主人公の布の種類を渡す。岩は32、綾織りは128、襟や手首のリブは255、その他は0。モデルの部位ごとの座標を使うため、袖が動いても模様が布と一緒に動く。織り目の幅が画面上の2画素に近づくと模様を消す。金具と布が同じ関節にあるときは、同じ材質にまとめない。生成元のパレット順を変更するときは `ActorModel.Load` の布の色番号も確認する。

服の形や色を変えたときは、`scripts/editor Portraits` で着替えの見本を作り直す。左右のそでと胴をまとめたホーム用のジャケットとアプリアイコンには別のカメラを使うため、上の `render_badges.py` と `render_app_icon.py` も実行する。

## 相手の表面と表情

`scripts/actor_paint.py` では直立姿勢で模様をつける。頂点色の緑が色の倍率の変化量、青が光沢の変化量。どちらも128が変化なしで、128を引いて254で割ると変化量になる。頂点に持たせることで、腕や顔を動かすたびに皮膚の模様を計算せずに済む。発光部、瞳、主人公の衣装には模様を加えない。

恐竜の頬と脇腹、太腿には皮膚に縁をつないだ28枚の鱗がある。岩の大きな平面は角の頂点だけでは細かい割れ目を表せない。そこで岩の部分には [Rock Face](https://polyhaven.com/a/rock_face) の1K JPGの赤成分を3方向から投影し、法線の向きに合わせて混ぜている。写真はGreg Zaal、処理はDario Barresi、[CC0](https://polyhaven.com/license)。原本は `Assets/Game/Actors/Resources/rock_face_diff_1k.jpg`、MD5は `220c637db6056b45e7c0a17e6ed8514e`。

植物とエイリアンの目は上下のまぶただけが回転し、アンドロイドでは画面上の発光部が横線に変わる。対戦相手の選択中と、ガード、エネルギー補充、回避の各動作に合わせて目を閉じる。静止画撮影では選択後1.25秒のポーズを使う。動画は `scripts/capture-motion Model4 134`、`Model5`、`Model10` で、102、108、114コマ目を中心に確認する。
