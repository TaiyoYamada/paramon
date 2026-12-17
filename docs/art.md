# PARAMON の美術素材

Unity が読み込むデータはリポジトリに含める。遊ぶときも、Unity で書き出すときも外部の画像サービスにアクセスしない。生成用の Blender は 5.2.3 LTS を使用した。撮影と見比べには `Logs/ArtDirection/` を使う。アプリに入れるのは採用した画像とモデルだけ。

## 機体と発着場

主人公は人型の飛行ロボット。白いセラミック外装、発光する顔の表示器と回転軸、片側の受信アンテナが目印。目の発光パネルがまばたきやウインクで動く。背中のブースターには左右逆にねじった7枚ずつの羽根と、4段の発光マークを付ける。初めて遊ぶときは日よけとブースターを装備し、保存済みの6か所の着せ替えは引き継ぐ。

PM03のパレットは全員共通。主人公の青い外装色は `ActorModel.Load` で専用の色を当て、`ActorSurface.shader` で暗い部分にも光を回す。色を変える場合は、Blenderのアイコン撮影に使う `courier_colors` も合わせる。

ロボットの顔・すねの装甲・日よけは、輪郭と厚さの違うリングをつないで面を張り、稜線に面取りを付ける。吸気口、関節の軸、センサー、背面の排気口は形状として作る。焼付け塗装の粒、方向のある磨き跡、擦れた面のつやはシェーダーで分ける。目とセンサーの発光には傷をかけない。

頭、胴、脚、装備を含む主人公と30体の相手は `scripts/generate_actors.py` で形状を生成する。格納庫では天井と壁の反射を、屋外では視線と法線から決めた方向の全周画像をバイザーや金属に映す。布、皮膚、硬い装甲には別の粗さを使う。`SurfaceNoise.cs` で作る256角のテクスチャは床と機体で共有し、遠くでは縮小した画像を使う。

発着場では朝日の方角に合わせて装甲の縁を暖色で照らす。足元の円形台は床面の座標から描き、外周の誘導灯と目盛り、足の接地影と映り込みを重ねる。マシンウルフの胸と耳には発光部を設け、ドラゴンの翼には膜と支柱を別々に作った。

屋外の床の継ぎ目、留め具、ライン、反射は `Enamel.shader` で計算する。手前で視差が出る手すりと誘導灯は `Landscape.Runway` で1個のメッシュにまとめる。会場に合わせてデッキの塗装と発光色を変える。装備、床、手すりは戦闘の判定に使わない。

動く機体の映り込みは床面で反転したカメラから [Camera.RenderWithShader](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Camera.RenderWithShader.html) で撮る。対象は `ParamonMirror` タグのある機体だけ。`Mirror.shader` で384×256の色と輪郭を描き、床の傷に応じて参照位置とぼけの強さを変える。腕や足が床から離れるほど反射を薄くする。

## 素材の再制作

リポジトリ直下で次の変数を設定し、作り直す素材の行を実行する。Blenderで直接保存するものと、確認用の書き出し先からコピーするものがある。既存の `.meta` はそのまま使う。

```sh
blender=/Applications/Blender.app/Contents/MacOS/Blender
ui="$PWD/Assets/Game/Presentation/Resources"
stage="$PWD/Assets/Game/Stage/Resources"
```

### 音楽

```sh
"$blender" -b --python-exit-code 1 --python scripts/render_music.py
```

4曲とも16小節で、最後の音の残響を曲の先頭に重ねる。出力先は `Assets/Game/Presentation/Resources`。32 kHz、16ビット、ステレオのWAVにそろえる。ステージと曲の対応は `ParamonGear.ArenaTracks`、合成と音量の確認は `scripts/render_music.py`、ファイル形式と長さの確認は `scripts/verify_assets.py` で行う。

### ホームとアプリアイコン

アプリアイコンは1024×1024のRGB画像を使う。`InterfaceTextures` で圧縮とミップマップを切り、この原寸から端末ごとの大きさに縮小する。

```sh
"$blender" -b --python-exit-code 1 --python scripts/render_mark.py -- --width 2016 --samples 128
cp Logs/ArtDirection/Mark.png "$ui/"
"$blender" -b --python-exit-code 1 --python scripts/render_dock.py -- --samples 768 --output "$ui/Dock.png"
"$blender" -b --python-exit-code 1 --python scripts/render_instruments.py -- --size 1024 --samples 384 --output "$ui/Instruments.png"
"$blender" -b --python-exit-code 1 --python scripts/render_igniter.py -- --scale 4 --samples 384 --output "$ui/Igniter.png"
"$blender" -b --python-exit-code 1 --python scripts/render_balloon.py -- --width 1728 --samples 512 --output "$ui/Balloon.png"
"$blender" -b --python-exit-code 1 --python scripts/render_app_icon.py -- --design portrait --size 1024 --samples 256
cp Logs/ArtDirection/AppIcon/portrait-1024.png Assets/Artwork/AppIcon.png
```

### 共通の部品と設定画面

```sh
"$blender" -b --python-exit-code 1 --python scripts/render_switchgear.py -- --scale 1 --samples 240 --output "$ui/Keys.png"
"$blender" -b --python-exit-code 1 --python scripts/render_chassis.py -- --size 1024 --samples 224 --output "$ui/Panel.png"
"$blender" -b --python-exit-code 1 --python scripts/render_header.py -- --height 320 --samples 192
cp Logs/ArtDirection/Controls/Header.png "$ui/"
"$blender" -b --python-exit-code 1 --python scripts/render_navigation.py -- --samples 512 --output "$ui/Navigation.png"
"$blender" -b --python-exit-code 1 --python scripts/render_tags.py -- --samples 640 --output "$ui/Tags.png"
"$blender" -b --python-exit-code 1 --python scripts/render_throttle.py -- --scale 3 --samples 224 --output "$ui/Throttle.png"
"$blender" -b --python-exit-code 1 --python scripts/render_cartridges.py -- --width 640 --samples 192 --output "$ui/Cartridges.png"
"$blender" -b --python-exit-code 1 --python scripts/render_records.py -- --width 1228 --samples 256 --output "$ui/Records.png"
"$blender" -b --python-exit-code 1 --python scripts/render_adjusters.py -- --scale 4 --samples 384 --output "$ui/Adjusters.png"
"$blender" -b --python-exit-code 1 --python scripts/render_switches.py -- --production --samples 384
"$blender" -b --python-exit-code 1 --python scripts/render_venues.py -- --scale 4 --samples 384
"$blender" -b --python-exit-code 1 --python scripts/render_wardrobe.py -- --final
"$blender" -b --python-exit-code 1 --python scripts/render_turn.py -- --final
"$blender" -b --python-exit-code 1 --python scripts/render_workshop.py -- --size 512 --samples 256
cp Logs/ArtDirection/Workshop/Workshop.png "$ui/"
"$blender" -b --python-exit-code 1 --python scripts/render_elements.py -- --size 512 --samples 256
cp Logs/ArtDirection/Elements/Elements.png "$ui/"
```

`Keys.png` は7色の通常と押下を収録する。指を載せる面の高さを変えて、それぞれ照明を計算する。接地影は四隅を含めて金属のフレームの外側で滑らかに消す。幅の狭いボタンは、反射をそろえた中央部の一部を両端と同じ画素密度で切り出す。中央だけに粗いミップが選ばれると、音量や戻るのボタンに縦の帯が入るため。`Panel.png` は9分割で描き、四隅の留め具が伸びないようにする。見出しや計器が共有する材質と撮影の処理は `render_keys.py` にある。

### 対戦とリプレイ

```sh
"$blender" -b --python-exit-code 1 --python scripts/render_companions.py -- --size 1024 --samples 256 --output "$ui/Companions.png"
"$blender" -b --python-exit-code 1 --python scripts/render_moves.py -- --size 320 --samples 192 --output "$ui/Abilities.png"
"$blender" -b --python-exit-code 1 --python scripts/render_playback.py -- --size 384 --samples 192 --output "$ui/Playback.png"
"$blender" -b --python-exit-code 1 --python scripts/render_trophy.py -- --size 448 --samples 128 --output "$ui/Cup.png"
"$blender" -b --python-exit-code 1 --python scripts/render_equipment.py -- --size 384 --samples 160 --output "$ui/Stats.png"
"$blender" -b --python-exit-code 1 --python scripts/render_equipment.py -- --options --size 512 --samples 320 --output "$ui/Options.png"
"$blender" -b --python-exit-code 1 --python scripts/render_gauges.py -- --scale 4 --samples 256 --output "$ui/Gauges.png"
"$blender" -b --python-exit-code 1 --python scripts/render_versus.py -- --samples 64
"$blender" -b --python-exit-code 1 --python scripts/render_lineup.py -- --samples 192
"$blender" -b --python-exit-code 1 --python scripts/render_finish.py -- --height 448 --samples 256
cp Logs/ArtDirection/Finish/Finish.png "$ui/"
"$blender" -b --python-exit-code 1 --python scripts/render_conditions.py -- --size 512 --samples 192
cp Logs/ArtDirection/Conditions/Conditions.png "$ui/"
"$blender" -b --python-exit-code 1 --python scripts/render_crest.py -- --height 768 --samples 384
cp Logs/ArtDirection/Crest/Crest.png "$ui/"
"$blender" -b --python-exit-code 1 --python scripts/render_actions.py -- --size 448 --samples 160 --output "$ui/Moves.png"
"$blender" -b --python-exit-code 1 --python scripts/render_timecode.py
"$blender" -b --python-exit-code 1 --python scripts/render_replay.py -- --samples 512
```

`Abilities.png` は相手の固有技30種をモデルID順に左上から5列6行に並べる。`Moves.png` は設定と対戦で共用する4列3行の行動アイコン。ガードと回復の継続時間には時計を重ねる。`Cup.png` は4列4行の回転で、左上から右へ毎秒24コマで進み、右下の正面で止まる。`Playback.png` は4列2行の再生キー。`Gauges.png` は上段が自機のオレンジ、下段が相手の青緑。体力ゲージと文字はUnityで重ねる。

調整キーは上から通常、選択中、通常の押下、選択中の押下の4段を撮る。値の窓とアイコン用のくぼみを彫り、天板が沈むときも金属枠に埋もれない高さにしている。Unityでは押下しても当たり判定を動かさず、天板上の文字と値だけを2ポイント下げる。

相手選択では5列2行、「まとめて対戦」では2列5行で、どちらも1ページに10体を並べる。相手と会場のカードは `Cartridges.png` を共用し、上から選択中の枠、通常の枠、顔用の背景を収録する。顔か会場の写真を窓に描き、名前と選択中のチェックを重ねる。

`Throttle.png` は左にレール、右につまみを置く。上段が消灯と通常、下段が点灯と押下。Unityはつまみの位置でレールを分け、左側だけ点灯させる。

設定の保存、結果の数値、一括対戦で選ぶ行には、同じ4段の `Switches.png` を横に3分割して使う。端を5%ずつ残し、中央だけ伸ばす。

## 格納庫と起動画面

`render_hangar.py` が `render_skyport.py` の雲海、建物、発進路を組み立て、ホームの背景と起動画面、反射用の全周画像を出力する。整備室の窓に使う風景を更新するときは、先に最初の行で原画を作る。

```sh
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Grassland --card --width 1984 --samples 24 --output "$PWD/scripts/stages/art/Grassland.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --width 4096 --samples 192 --output "$stage/LaunchBay.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --opening --width 2048 --samples 128 --output "$stage/Opening.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --launch --width 1440 --samples 144 --output "$PWD/Assets/Artwork/FirstFrame.png"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --reflection --width 2048 --samples 112 --output "$stage/HangarLight.exr"
"$blender" -b --python-exit-code 1 --python scripts/render_hangar.py -- --workshop --width 2048 --samples 48 --output "$ui/Hangar.png"
```

格納庫はホームときせかえで共通。発進路と整備用アームの向こうに雲海と浮かぶ空港が見える。室内をあらかじめ描くため、主人公の足元に落ちる影とキャラクターの動きだけを端末上で計算できる。画角を変えるときは `LaunchBay.cginc` とホームのカメラ、足元の床の境界を同時に確認する。

iPadの起動中はホームと同じ格納庫を表示する。[Appleの起動画面の設計指針](https://developer.apple.com/design/human-interface-guidelines/launching)に合わせ、変わる服装や操作できないボタンは描かない。iPadOS 27.2のシミュレータではUnityの標準Storyboardを使っている間は黒い画面が残り、横長の画像を中央に表示すると縦向きで白い余白が出た。上下を描き足し、縦横どちらも覆う1440×1440のRGB画像を等倍で中央に置く。中央の高さ900ポイントの範囲がホームの縦画角29.6度に対応する。各端末で見える範囲は少し異なる。

`Harness.LaunchImage` は[アプリ本体の画像カタログ](https://developer.apple.com/documentation/technotes/tn3118-debugging-your-apps-launch-screen)に `ParamonBay` を登録し、[`UILaunchScreen`](https://developer.apple.com/documentation/bundleresources/information-property-list/uilaunchscreen) から参照する。Unityが画面を引き取るときに `ParamonLaunch.mm` が同じ画像を重ね、最初のフレームを[描き終える](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WaitForEndOfFrame.html)と0.12秒で消す。Unityの更新時には[出力先の構成](https://docs.unity3d.com/Manual/StructureOfXcodeProject.html)と `UnityAppController` のフック、起動時の画面収録を確認する。OSが以前の起動画面を保持することがあるため新しいシミュレータでも確認する。

連絡艇は `SkyFerry.Build` で作ったメッシュを `Landscape` で旋回させる。機首方向はローカル座標の+X。格納庫の柱や壁との前後関係には、空だけを白く描いた `Opening.png` を使う。縦画角、焦点位置、絞りは `LaunchBay.png` と共通にする。濃度は空が見える割合を示すので、UnityではsRGBを無効にして読む。両方の画像を `LaunchBayUV` で引く。連絡艇の発光量を頂点色のアルファに記録し、尾灯だけを点滅させる。

反射用には同じ部屋を高さ1.4 mの位置から全方向に撮る。EXRは2対1、RGB各16ビット浮動小数点。確認用のPNGは明るい部分を圧縮しているため代用できない。Unityで[鏡面反射用の処理](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporterSettings-cubemapConvolution.html)をして一辺256のキューブマップに変換する。入室時に切り替えるため、動いている間に全方向を撮影し直す必要はない。

屋外と同じ照明では白い胸板に強い光が集まった。格納庫では正面の光を左に寄せ、入口からの暖かい光で縁を照らす。冷たい逆光も試したが、白い顔の下半分が青黒くなった。対戦に移ると選んだ会場の全周画像と屋外の2灯に切り替える。

設定の保存、対戦成績、ルーム検索、一括対戦では格納庫を整備机の側から撮影した `Hangar.png` を使う。戸口の光と床への映り込みを同じ照明で描く。

## 全周の遠景と圧縮

`ruins.py` の惑星と環は同じ自転軸を使う。環の濃淡は氷とちりの密度を中心からの距離で変えて描く。正面のほかに、経度67度には六枚の集光鏡、経度−151度には昇降機の中継所がある。`falls.py` では空中水路と貯水槽が滝の一部を隠す。構造物を変えたら滝のカラー画像と流れの情報を一緒に作り直す。

Blenderの正距円筒カメラで俯角15度から仰角30度までを描く。空中都市は雲海の上の高層ビルと浮遊環、軌道ラボは惑星を望む宇宙施設、光の滝は光が流れ落ちる巨大な構造物。会場の順と内部名はそれぞれ `Grassland`、`Ruins`、`Falls` のまま。`Vista.cginc` で空、床、機体の反射の経度と緯度をそろえる。`Backdrop.shader` で経度の境界をまたぐ微分の差を直す。

```sh
mkdir -p Logs/ArtDirection/World
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Grassland --width 8192 --samples 48 --output "$PWD/Logs/ArtDirection/World/GrasslandSky.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Ruins --width 8192 --samples 192 --output "$PWD/Logs/ArtDirection/World/RuinsSky.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Falls --width 8192 --samples 160 --output "$PWD/Logs/ArtDirection/World/FallsSky.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Falls --flow --width 8192 --samples 48 --output "$PWD/Logs/ArtDirection/World/RiverFlow.png"
cp Logs/ArtDirection/World/{GrasslandSky,RuinsSky,FallsSky,RiverFlow}.png Assets/Game/Stage/Resources/
```

光の滝の流れに `scripts/stages/flow.py` で[頂点の色属性](https://docs.blender.org/api/main/bpy.types.AttributeGroupMesh.html)を付け、同じカメラで見える割合、落下時間、筋ごとの位相をRGBに保存する。上端との高低差を h m として、緑は `sqrt(2h/9.81)/6`。遮られた場所は黒く、輪郭では見える割合で3成分すべてが小さくなる。

Unity側では `RiverFlow.png` を色補正せず、緑と青を赤で割って時間と位相を戻す。現在の再生時刻から各点への落下時間を引くと、その水が上端を通った時刻になる。同じ時刻の水に同じ明暗を乗せて流す。背景の座標や構造物は動かさない。`scripts/capture-motion Flow 195` でカメラを固定した相手選択画面を撮れる。

Unityの [TextureImporter](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporter.SetPlatformTextureSettings.html) で iPad は ASTC 4×4、Mac は BC7 に指定する。全周画像の寸法を8,192×1,024にそろえ、遠景のぼかしと反射に使う縮小画像を含めて圧縮する。画角の決まった格納庫と整備室には縮小画像を持たせない。

## UIの画像と出力サイズ

ホームの吹き出しは操作できる範囲が360×120で、周囲の影のために各辺に36ずつ余白を取る。余白のうち外側24で影を透明にする。Blenderで4倍の1728×768として出力し、文字とタップ範囲は本体の位置を使う。

画像を画面上で小さく描くとき、縮小用の画像がないとロゴや行動アイコンの輪郭に階段が出る。UIのミップマップは、整備室の背景を除いて残す。顔と装備の画像、キー、ナビゲーションには個別のインポート設定を使う。これを保ちながら圧縮するため、固定の枠に描く画像は[縦横を近い2の累乗に合わせる](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/TextureImporterNPOTScale.html)。リプレイの卓ときせかえの部位カードは、大きいiPadでも奥行や細い縫い目を残すため上の寸法にそろえる。キー・見出し・ロゴは描画時に画像の縦横比を使うため元の寸法を維持する。

`scripts/editor Mac` の実行後、`Logs/Mac.log` の `Used Assets` にUnityが出力した概算値を集計できる。差を比べるときは、最初のログを別名で保存し、次の書き出しの後に次のように渡す。

```sh
experiments/.venv/bin/python scripts/texture_report.py Logs/before.log Logs/Mac.log
```

対象はPresentationとStageのResources直下のPNG。差は新しい値から古い値を引いたもの。元のPNGや配布用ファイルのサイズ、実行時のメモリ量とは異なる。素材に変更がないと、Unityが集計を省略する場合がある。画面は同じ寸法で撮影し、文字の周囲、金属の縁、アトラスの境界を目視で比べる。

## 会場選択の画像

3会場とも対戦用の風景を別のカメラから撮る。640×256の横長の画像を会場カードの窓に収める。格納庫の窓用の原画は `scripts/stages/art` に分けて置く。

```sh
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Grassland --card --width 640 --samples 48 --output "$PWD/Assets/Game/Stage/Resources/Grassland.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Ruins --card --width 640 --samples 192 --output "$PWD/Assets/Game/Stage/Resources/Ruins.png"
"$blender" -b --python-exit-code 1 --python scripts/stages/panorama.py -- Falls --card --width 640 --samples 144 --output "$PWD/Assets/Game/Stage/Resources/Falls.png"
```

## ロゴ

ホームのロゴは文字の輪郭を座標で描き、天面と下の層の厚みを変えて撮影する。「O」には旧機体のフィン、バイザー、左右の発光センサーを残した。ゲーム内では横幅423の枠に縦横比を保って置く。

左側の「きせかえ」と「対戦成績」は `Dock.png` の台座に `Instruments.png` のジャケットと手帳を重ねる。台座の上段は通常、下段は押下。216角の台座の中央に絵と名前を置き、押したときは両方を7ポイント下げる。主ボタンは `Igniter.png` の左半分が通常、右半分が押下で、文字と矢印をUnityで重ねる。

`Navigation.png` は左から音あり、消音、戻る、明るいボタンの進む矢印、暗いボタンの進む矢印。特に対戦成績で相手とシードを比べるボタンは小さいため、白い矢印を使っている。

## 30体のモデルと撮影

目は `scripts/rival_eyes.py` で薄い1つの曲面にそろえて描き、突出した眼球や球状の反射を重ねない。機械は淡い角丸の表示、生き物は彩色レンズ、精霊は模様として描き分ける。視線の向き・輪郭は各モデルで調整し、試合とカードは同じ目の形状を使う。装甲・ひれ・飾り羽の曲率と付け根は `scripts/actors_regalia.py` で調整する。各断面を進行方向に直交させ、先端に向かって断面をねじり、中央に別の材質の細い稜線を半分ほど埋め込む。関節・頭部以外の形状は維持し、相手用の共通パレットに目専用の色を加えた。主人公と練習用の的のモデルは変えていない。

`RivalRelief.png` は縦横1024画素のデータ画像で、Rはねじと切削溝、Gは重なった鱗、Bは羽弁と葉脈、Aは水紋の高さ。色補正や透過処理をせずに読み込み、折り返しは両方向とも繰り返しにする。Unityでは相手の材質分類の下位3ビットに1〜4を入れ、元の座標の3方向から同じチャンネルを引く。模様は法線の傾き、明るさ、光沢に反映する。図鑑の撮影では `scripts/portrait_relief.py` が同じ画像をBlenderの凹凸に渡す。

```sh
experiments/.venv/bin/python scripts/render_rival_relief.py
"$blender" -b --python-exit-code 1 --python scripts/generate_actors.py -- --ao-samples 256 --species {1..30}
```

対戦相手の陰影は256本の光線で計算する。カード画像は24サンプルで撮影する。下の192サンプルは高品質で撮り直す際の例。

敵30体はそれぞれ専用の形状と材質の組み合わせを持つ。パレットは `scripts/generate_actors.py` の `PALETTE` で共有する。各モデルの部品は関節と材質を指定し、Unity側は同じ材質を使い回す。バイナリと再生成の手順は [3D素材](architecture.md#3d素材) を参照。

相手の顔はBlenderで撮り、1024×512の透過PNGを `Portraits/1.png` から `30.png` に保存する。変更した相手だけ撮るときは `--species 5 9` のようにモデルIDを指定する。主人公の頭部9通りと装備12点は `scripts/editor Portraits` で撮る。

```sh
"$blender" -b --python-exit-code 1 --python scripts/generate_actors.py -- --portraits --size 512 --samples 192 --output "$ui/Portraits"
scripts/editor Portraits
```

Mac版をビルドしてから `capture-models` を実行すると、指定した画面をモデルID順に30枚ずつ保存する。動画はページ名とフレーム数を指定する。

```sh
shots="$HOME/Desktop/PARAMON 7"
scripts/capture-models "$shots/キャラクター"
scripts/capture-models "$shots/固有技" attacks
scripts/capture-models "$shots/技の実演" moves
scripts/capture-motion Move1 180 "$shots/動き"
```

通常の画面は `scripts/capture` で撮る。iPadシミュレーターの画面はビルドをインストールした端末を起動し、`scripts/capture-ipad` で撮る。どちらも標準の出力先は `~/Desktop/PARAMON 7` の中にある。

敵の予兆と技は `StageEnemyAttacks` が描画する。フレームに記録した位置・高さ・向きに合わせて演出を変え、姿を消す技ではモデルの表示も切り替える。歩く機体は足の接地、飛ぶ機体は翼やひれの動きを使って姿勢を変える。

## 服と関節の陰影

主人公の上着を外したときは、首に巻いたスカーフと後ろへ流れる2本の布を表示する。袖とパンツは、腕・脚の付け根と曲がる関節に頂点を割り当てて変形させる。布の模様には変形前の座標を使い、関節の動きで模様がずれないようにする。

密着した部分と、体から離れて動く部分を分けるために、Blenderで各頂点の周りの空間を調べる。法線方向ほど密に半球に4,096本の光線を飛ばし、近くで遮られた量から開放度を定める。服や装備が外れたあとも影が残るのを避けるため、素体には取り外せる服の影を焼かない。同じ関節は18 cm、親子の関節は10.5 cm、その他の組み合わせは6.5 cmまでの影を使う。

`scripts/generate_actors.py` の引数 `-- --ao-samples 64 --output Logs/ArtDirection/Contact/64` で低サンプルの試作を別の場所へ書き出せる。本番は標準の4,096本。形状の一部を調整した場合は `-- --species 5 9` のように相手の種類を指定して書き出せる。共通のパレットやバイナリ形式を変更したときは全員を作り直す。Unityでは [Mesh.colors32](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Mesh-colors32.html) のアルファに入れ、`ActorSurface.shader` で明るさと反射を調整する。目やランプの光には掛けない。

頂点色の赤には表面の種類を渡す。岩は32、生物の表皮は64、ドラゴンと恐竜の鱗は80、綾織りは128、スカーフは207、襟や手首のリブは255、その他は0。モデルの部位ごとの座標を使うため、袖が動いても模様が布と一緒に動く。織り目の幅が画面上の2画素に近づくと模様を消す。鱗の溝は16×16個の点を不規則にずらし、近い2点までの距離の差を使って描く。金具と布が同じ関節にあるときは、同じ材質にまとめない。生成元のパレット順を変更するときは `ActorModel.Load` の布の色番号も確認する。

服の形や色を変えたときは、`scripts/editor Portraits` で着替えの見本を作り直す。主人公の顔やキャップを変更したときは、対戦アイコンを描く `render_companions.py` とアプリアイコンの `render_app_icon.py` も実行する。ホームのジャケットと対戦記録の手帳は `render_instruments.py` で個別に造形している。

## 相手の表面と表情

`scripts/actor_paint.py` では直立姿勢で模様をつける。頂点色の緑が色の倍率の変化量、青が光沢の変化量。どちらも128が変化なしで、128を引いて254で割ると変化量になる。頂点に持たせることで、腕や顔を動かすたびに皮膚の模様を計算せずに済む。発光部、瞳、主人公の衣装には模様を加えない。

岩の大きな平面は角の頂点だけでは細かい割れ目を表せない。そこで岩の部分には [Rock Face](https://polyhaven.com/a/rock_face) の1K JPGの赤成分を3方向から投影し、法線の向きに合わせて混ぜている。写真はGreg Zaal、処理はDario Barresi、[CC0](https://polyhaven.com/license)。原本は `Assets/Game/Actors/Resources/rock_face_diff_1k.jpg`、MD5は `220c637db6056b45e7c0a17e6ed8514e`。

植物とエイリアンの目は上下のまぶただけが回転し、アンドロイドでは画面上の発光部が横線に変わる。待機中はそれぞれの間隔でまばたきする。対戦中は、植物はガード、アンドロイドはエネルギー補充、エイリアンは回避に合わせて目を閉じる。静止画撮影では選択後1.25秒のポーズを使う。動画は `scripts/capture-motion Model4 134`、`Model5`、`Model10` で、102、108、114コマ目を中心に確認する。

### 輪郭で見分ける3体

マシンウルフは大きな耳と短い吻、丸い胸、救助章。ドラゴンは幅のある頭と丸い口元、左右へ広がる翼。コブラは横に開く葉のフードと低い幅広の頭、輪になった尾。形状は `scripts/rival_silhouettes.py` で調整する。元の関節座標を保ったまま頭・胴・装飾の比率を変え、対戦とカード撮影に同じ形状を使う。

```sh
"$blender" -b --python-exit-code 1 --python scripts/generate_actors.py -- --ao-samples 256 --species 2 3 16
"$blender" -b --python-exit-code 1 --python scripts/generate_actors.py -- --portraits --size 512 --samples 32 --species 2 3 16
```

`scripts/rival_personality.py` は3体の主な色面を整理する。ウルフは救助パック、ドラゴンは一枚の腹当て、コブラは胴表面に沿う胸色を描く。頭の彫りを弱めて目と顔の輪郭を読みやすくし、鱗や切削模様は胴・翼・装甲に残す。待機と鑑賞では耳と尾、胸と翼、首とフードそれぞれに固有の間を付ける。技の開始条件、効果、対戦の計算は変更しない。
