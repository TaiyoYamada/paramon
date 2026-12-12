# PARAMON の美術素材

Unity が読み込むデータはリポジトリに含める。遊ぶときも、Unity で書き出すときも外部の画像サービスにアクセスしない。生成用の Blender は 5.2.3 LTS を使用した。撮影と見比べには `Logs/ArtDirection/` を使う。アプリに入れるのは採用した画像とモデルだけ。

## 機体と発着場

主人公は競技用のスーツを着たパイロット。顔は曲面のバイザーと左右の発光センサーで表し、首元と関節は黒、外装は白、視線を集めたい胸のコアと肩はオレンジにした。初めて遊ぶときは背中のブースターだけを装備する。保存済みの6か所の装備は引き継ぐ。装備の取り外しで外装に穴が空かないよう、下の素体も作る。

頭、胴、脚、装備を含む主人公と30体の相手は `scripts/generate_actors.py` で形状を生成する。格納庫では天井と壁の反射を、屋外では視線と法線から決めた方向の全周画像をバイザーや金属に映す。布、皮膚、硬い装甲には別の粗さを使う。`SurfaceNoise.cs` で作る256角のテクスチャは床と機体で共有し、遠くでは縮小した画像を使う。

屋外の床の継ぎ目、留め具、ライン、反射は `Enamel.shader` で計算する。手前で視差が出る手すりと誘導灯は `Landscape.Runway` で1個のメッシュにまとめる。会場に合わせてデッキの塗装と発光色を変える。装備、床、手すりは戦闘の判定に使わない。

動く機体の映り込みは床面で反転したカメラから [Camera.RenderWithShader](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Camera.RenderWithShader.html) で撮る。対象は `ParamonMirror` タグのある機体だけ。`Mirror.shader` で384×256の色と輪郭を描き、床の傷に応じて参照位置とぼけの強さを変える。腕や足が床から離れるほど反射を薄くする。

## 撮影と再制作

リポジトリ直下から次を実行する。キーは指を載せる面と外装を別々に作り、天面の高さを変えて照明を計算する。通常と押下を並べて7色を収録する。大きなパネルは9分割で描き、四隅の留め具が横に伸びないようにする。

```sh
blender=/Applications/Blender.app/Contents/MacOS/Blender
"$blender" -b --python-exit-code 1 --python scripts/render_keys.py -- --height 288 --samples 192
"$blender" -b --python-exit-code 1 --python scripts/render_keys.py -- --panel --height 768 --samples 192
"$blender" -b --python-exit-code 1 --python scripts/render_mark.py -- --width 2016 --samples 128
cp Logs/ArtDirection/Mark.png Assets/Game/Presentation/Resources/
"$blender" -b --python-exit-code 1 --python scripts/render_badges.py -- --size 768 --samples 96
"$blender" -b --python-exit-code 1 --python scripts/render_dock.py -- --samples 768 --output "$PWD/Assets/Game/Presentation/Resources/Dock.png"
"$blender" -b --python-exit-code 1 --python scripts/render_navigation.py -- --samples 512 --output "$PWD/Assets/Game/Presentation/Resources/Navigation.png"
"$blender" -b --python-exit-code 1 --python scripts/render_app_icon.py -- --design portrait --size 1024 --samples 96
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
"$blender" -b --python-exit-code 1 --python scripts/render_venues.py -- --scale 4 --samples 384
"$blender" -b --python-exit-code 1 --python scripts/render_switches.py -- --production --samples 384
"$blender" -b --python-exit-code 1 --python scripts/render_wardrobe.py -- --final
"$blender" -b --python-exit-code 1 --python scripts/render_turn.py -- --final
cp Logs/ArtDirection/Controls/{Header,Fader}.png Assets/Game/Presentation/Resources/
cp Logs/ArtDirection/Keys3D/{Keys,Panel}.png Assets/Game/Presentation/Resources/
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Grassland --card --width 1984 --samples 24 --output "$PWD/scripts/stages/art/Grassland.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --width 4096 --samples 80 --output "$PWD/Logs/ArtDirection/LaunchBay.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --launch --width 1440 --samples 80 --output "$PWD/Assets/Artwork/FirstFrame.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --reflection --width 2048 --samples 48 --output "$PWD/Assets/Game/Stage/Resources/HangarLight.exr" --preview "$PWD/Logs/ArtDirection/HangarLight.png"
cp Logs/ArtDirection/LaunchBay.png Assets/Game/Stage/Resources/
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --workshop --width 2048 --samples 48 --output "$PWD/Logs/ArtDirection/WorkshopRoom.png"
cp Logs/ArtDirection/WorkshopRoom.png Assets/Game/Presentation/Resources/Hangar.png
```

調整キーは上から通常、選択中、通常の押下、選択中の押下の4段を撮る。値の窓とアイコン用のくぼみを彫り、天板が沈むときも金属枠に埋もれない高さにしている。Unityでは押下しても当たり判定を動かさず、天板上の文字と値だけを2ポイント下げる。

相手のカードは2列5行で、1ページに10体を並べる。顔の透過画像を上、名前を下に置く。選択したカードは金色とチェックで示す。「まとめて対戦」でも同じカードを使い、選んだ数と30体分の選択状況を下のパネルに表示する。会場ボタンは調整キーと同じ4段を使い、押すと会場の写真と名前が一緒に沈む。

設定の保存、結果の数値、一括対戦で選ぶ行には、同じ4段の `Switches.png` を横に3分割して使う。端を5%ずつ残し、中央だけ伸ばす。チェックは `Checks.png` の左が空、右が選択中。

格納庫はホームときせかえで共通。磁気リングと整備用アームの向こうに空中都市が見える。室内をあらかじめ描くため、主人公の足元に落ちる影とキャラクターの動きだけを端末上で計算できる。レンズを変更するときは `LaunchBay.cginc` とホームのカメラ、足元の床の境界を同時に確認する。

iPadの起動中はホームと同じ格納庫を表示する。[Appleの起動画面の設計指針](https://developer.apple.com/design/human-interface-guidelines/launching)に合わせ、変わる服装や操作できないボタンは描かない。iPadOS 27.2のシミュレータではUnityの標準Storyboardを使っている間は黒い画面が残り、横長の画像を中央に表示すると縦向きで白い余白が出た。上下を描き足し、縦横どちらも覆う1440×1440のRGB画像を等倍で中央に置く。中央の高さ900ポイントの範囲がホームの縦画角32度に対応する。各端末で見える範囲は少し異なる。

`Harness.LaunchImage` は[アプリ本体の画像カタログ](https://developer.apple.com/documentation/technotes/tn3118-debugging-your-apps-launch-screen)に `ParamonBay` を登録し、[`UILaunchScreen`](https://developer.apple.com/documentation/bundleresources/information-property-list/uilaunchscreen) から参照する。Unityが画面を引き取るときに `ParamonLaunch.mm` が同じ画像を重ね、最初のフレームを[描き終える](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WaitForEndOfFrame.html)と0.12秒で消す。Unityの更新時には[出力先の構成](https://docs.unity3d.com/Manual/StructureOfXcodeProject.html)と `UnityAppController` のフック、起動時の画面収録を確認する。OSが以前の起動画面を保持することがあるため新しいシミュレータでも確認する。

反射用には同じ部屋を高さ1.4 mの位置から全方向に撮る。EXRは2対1、RGB各16ビット浮動小数点。確認用のPNGは明るい部分を圧縮しているため代用できない。Unityで[鏡面反射用の処理](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporterSettings-cubemapConvolution.html)をして一辺256のキューブマップに変換する。入室時に切り替えるため、動いている間に全方向を撮影し直す必要はない。

屋外と同じ照明では白い胸板に強い光が集まった。格納庫では正面の光を左に寄せ、入口からの暖かい光で縁を照らす。冷たい逆光も試したが、白い顔の下半分が青黒くなった。対戦に移ると選んだ会場の全周画像と屋外の2灯に切り替える。

設定の保存、対戦成績、通信ルーム、一括対戦では格納庫を整備机の側から撮影した `Hangar.png` を使う。戸口の光と床への映り込みを同じ照明で描く。

## 全周の遠景と圧縮

Blenderの正距円筒カメラで俯角15度から仰角30度までを描く。空中都市は雲海の上の高層ビルと浮遊環、軌道ラボは惑星を望む宇宙施設、光の滝は光が流れ落ちる巨大な構造物。会場の順と内部名はそれぞれ `Grassland`、`Ruins`、`Falls` のまま。`Vista.cginc` で空、床、機体の反射の経度と緯度をそろえる。`Backdrop.shader` で経度の境界をまたぐ微分の差を直す。

```sh
mkdir -p Logs/ArtDirection/World
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Grassland --width 8192 --samples 18 --output "$PWD/Logs/ArtDirection/World/GrasslandSky.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Ruins --width 8192 --samples 16 --output "$PWD/Logs/ArtDirection/World/RuinsSky.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Falls --width 8192 --samples 16 --output "$PWD/Logs/ArtDirection/World/FallsSky.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Falls --flow --width 8192 --samples 12 --output "$PWD/Logs/ArtDirection/World/RiverFlow.png"
cp Logs/ArtDirection/World/{GrasslandSky,RuinsSky,FallsSky,RiverFlow}.png Assets/Game/Stage/Resources/
```

光の滝の流れに `scripts/stages/flow.py` で[頂点の色属性](https://docs.blender.org/api/main/bpy.types.AttributeGroupMesh.html)を付け、同じカメラで見える割合、落下時間、筋ごとの位相をRGBに保存する。上端との高低差を h m として、緑は `sqrt(2h/9.81)/6`。遮られた場所は黒く、輪郭では見える割合で3成分すべてが小さくなる。

Unity側では `RiverFlow.png` を色補正せず、緑と青を赤で割って時間と位相を戻す。現在の再生時刻から各点への落下時間を引くと、その水が上端を通った時刻になる。同じ時刻の水に同じ明暗を乗せて流す。背景の座標や構造物は動かさない。`scripts/capture-motion Flow 195` でカメラを固定した相手選択画面を撮れる。

Unityの [TextureImporter](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporter.SetPlatformTextureSettings.html) で iPad は ASTC 4×4、Mac は BC7 に指定する。全周画像の寸法を8,192×1,024にそろえ、遠景のぼかしと反射に使う縮小画像を含めて圧縮する。画角の決まった格納庫と整備室には縮小画像を持たせない。

## UIの画像と出力サイズ

ホームの吹き出しは操作できる範囲が360×120で、周囲の影のために各辺に36ずつ余白を取る。余白のうち外側24で影を透明にする。Blenderで4倍の1728×768として出力し、文字とタップ範囲は本体の位置を使う。

画像を画面上で小さく描くとき、縮小用の画像がないとロゴや行動アイコンの輪郭に階段が出る。背景の整備室を除き、UIのミップマップは残す。これを保ちながら圧縮するため、固定の枠に描く画像は[縦横を近い2の累乗に合わせる](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporterNPOTScale.html)。リプレイの卓ときせかえの部位カードは、大きいiPadでも奥行や細い縫い目を残すため上の寸法にそろえる。キー・見出し・ロゴは描画時に画像の縦横比を使うため元の寸法を維持する。

`scripts/editor Mac` の実行後、`Logs/Mac.log` の `Used Assets` にUnityが出力した概算値を集計できる。差を比べるときは、最初のログを別名で保存し、次の書き出しの後に次のように渡す。

```sh
experiments/.venv/bin/python scripts/texture_report.py Logs/before.log Logs/Mac.log
```

対象はPresentationとStageのResources直下のPNG。差は新しい値から古い値を引いたもの。元のPNGや配布用ファイルのサイズ、実行時のメモリ量とは異なる。素材に変更がないと、Unityが集計を省略する場合がある。画面は同じ寸法で撮影し、文字の周囲、金属の縁、アトラスの境界を目視で比べる。

## 会場選択の画像

3会場とも対戦用の風景を別のカメラから撮る。640×256の横長の画像を高さ55の枠に収める。格納庫の窓用の原画は `scripts/stages/art` に分けて置く。

```sh
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Grassland --card --width 640 --samples 16 --output "$PWD/Assets/Game/Stage/Resources/Grassland.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Ruins --card --width 640 --samples 24 --output "$PWD/Assets/Game/Stage/Resources/Ruins.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Falls --card --width 640 --samples 22 --output "$PWD/Assets/Game/Stage/Resources/Falls.png"
```

## ロゴ

ホームのロゴは文字の輪郭を座標で描き、天面と下の層の厚みを変えて撮影する。「O」には主人公のヘルメットのフィン、バイザー、左右の発光センサーを入れた。ゲーム内では横幅423の枠に縦横比を保って置く。

左側の「きせかえ」と「対戦成績」は、台座と名前の板を一緒に成形してある。`Dock.png` の上段は通常、下段は押したとき。216角の絵の左上から、絵柄の中心は (108, 85)、文字の中心は (108, 163) に置き、押したときだけ両方を7下げる。下の主ボタンを横切る光は、細い線と周りのぼけを1枚にし、天面の内側で動かす。

`Navigation.png` は左から音あり、消音、戻る、明るいボタンの進む矢印、暗いボタンの進む矢印。特に対戦成績で相手とシードを比べるボタンは小さいため、白い矢印を使っている。

## 30体のモデルと撮影

敵30体はそれぞれ専用の形状と材質の組み合わせを持つ。パレットは `scripts/generate_actors.py` の `PALETTE` で共有する。各モデルの部品は関節と材質を指定し、Unity側は同じ材質を使い回す。バイナリと再生成の手順は [3D素材](architecture.md#3d素材) を参照。

顔の透過画像は `Portraits/1.png` から `30.png`。Mac版のビルド後、`scripts/capture-models "$HOME/Desktop/PARAMON 6/相手"` で選択画面30枚、`scripts/capture-models "$HOME/Desktop/PARAMON 6/固有技" attacks` で固有技30枚を保存する。どちらもモデルID順。選択画面ではカードの顔と中央の姿を、固有技の撮影では相手の姿勢と攻撃の形を確認できる。

敵の予兆と技は `StageEnemyAttacks` が描画する。フレームに記録した位置・高さ・向きに合わせて演出を変え、姿を消す技ではモデルの表示も切り替える。歩く機体は足の接地、飛ぶ機体は翼やひれの動きを使って姿勢を変える。

## 服と関節の陰影

主人公の上着を外したときは、首に巻いたスカーフと後ろへ流れる2本の布を表示する。袖とパンツは、腕・脚の付け根と曲がる関節に頂点を割り当てて変形させる。布の模様には変形前の座標を使い、関節の動きで模様がずれないようにする。

密着した部分と、体から離れて動く部分を分けるために、Blenderで各頂点の周りの空間を調べる。法線方向ほど密に半球に4,096本の光線を飛ばし、近くで遮られた量から開放度を定める。服や装備が外れたあとも影が残るのを避けるため、素体には取り外せる服の影を焼かない。同じ関節は18 cm、親子の関節は10.5 cm、その他の組み合わせは6.5 cmまでの影を使う。

`scripts/generate_actors.py` の引数 `-- --ao-samples 64 --output Logs/ArtDirection/Contact/64` で低サンプルの試作を別の場所へ書き出せる。本番は標準の4,096本。形状の一部を調整した場合は `-- --species 5 9` のように相手の種類を指定して書き出せる。共通のパレットやバイナリ形式を変更したときは全員を作り直す。Unityでは [Mesh.colors32](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Mesh-colors32.html) のアルファに入れ、`ActorSurface.shader` で明るさと反射を調整する。目やランプの光には掛けない。


頂点色の赤には表面の種類を渡す。岩は32、生物の表皮は64、ドラゴンと恐竜の鱗は80、綾織りは128、スカーフは207、襟や手首のリブは255、その他は0。モデルの部位ごとの座標を使うため、袖が動いても模様が布と一緒に動く。織り目の幅が画面上の2画素に近づくと模様を消す。鱗の溝は16×16個の点を不規則にずらし、近い2点までの距離の差を使って描く。金具と布が同じ関節にあるときは、同じ材質にまとめない。生成元のパレット順を変更するときは `ActorModel.Load` の布の色番号も確認する。

服の形や色を変えたときは、`scripts/editor Portraits` で着替えの見本を作り直す。左右のそでと胴をまとめたホーム用のジャケットとアプリアイコンには別のカメラを使うため、上の `render_badges.py` と `render_app_icon.py` も実行する。

## 相手の表面と表情

`scripts/actor_paint.py` では直立姿勢で模様をつける。頂点色の緑が色の倍率の変化量、青が光沢の変化量。どちらも128が変化なしで、128を引いて254で割ると変化量になる。頂点に持たせることで、腕や顔を動かすたびに皮膚の模様を計算せずに済む。発光部、瞳、主人公の衣装には模様を加えない。

岩の大きな平面は角の頂点だけでは細かい割れ目を表せない。そこで岩の部分には [Rock Face](https://polyhaven.com/a/rock_face) の1K JPGの赤成分を3方向から投影し、法線の向きに合わせて混ぜている。写真はGreg Zaal、処理はDario Barresi、[CC0](https://polyhaven.com/license)。原本は `Assets/Game/Actors/Resources/rock_face_diff_1k.jpg`、MD5は `220c637db6056b45e7c0a17e6ed8514e`。

植物とエイリアンの目は上下のまぶただけが回転し、アンドロイドでは画面上の発光部が横線に変わる。待機中はそれぞれの間隔でまばたきする。対戦中は、植物はガード、アンドロイドはエネルギー補充、エイリアンは回避に合わせて目を閉じる。静止画撮影では選択後1.25秒のポーズを使う。動画は `scripts/capture-motion Model4 134`、`Model5`、`Model10` で、102、108、114コマ目を中心に確認する。
