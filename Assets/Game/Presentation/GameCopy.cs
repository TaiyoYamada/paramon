using Paramon.Battle;

namespace Paramon.Presentation
{
internal static class GameCopy
{
    internal sealed class Setting
    {
        public readonly string Name;
        public readonly string Unit;
        public readonly int Digits;
        public readonly string[] Effects;

        public Setting(string name, string unit, int digits, params string[] effects)
        {
            Name = name;
            Unit = unit;
            Digits = digits;
            Effects = effects;
        }

        public string Format(float value) => value.ToString(Digits == 0 ? "0" : "0.0") + Unit;
    }

    internal static readonly Setting[] Settings = {
        new Setting("［相手{あいて}］との［距離{きょり}］", " m", 1,
                    "［直接攻撃{ちょくせつこうげき}］が［届{とど}］きやすい",
                    "［相手{あいて}］の［直接攻撃{ちょくせつこうげき}］も［届{とど}］きやすい",
                    "［相手{あいて}］の［直接攻撃{ちょくせつこうげき}］が［届{とど}］きにくい",
                    "［自分{じぶん}］も［直接攻撃{ちょくせつこうげき}］が［届{とど}］きにくい"),
        new Setting("ためる［時間{じかん}］", "［秒{びょう}］", 1,
                    "すばやく［攻撃{こうげき}］できる", "1［発{ぱつ}］が［弱{よわ}］くなる",
                    "［攻撃{こうげき}］が［強{つよ}］く、［弾{たま}］も［速{はや}］い",
                    "［攻撃{こうげき}］を［出{だ}］すまでが［長{なが}］い"),
        new Setting("［続{つづ}］けて［攻撃{こうげき}］する［回数{かいすう}］", "［回{かい}］", 0,
                    "エネルギーを［残{のこ}］しやすい",
                    "ため［直{なお}］す［回数{かいすう}］が［増{ふ}］えやすい",
                    "ため［直{なお}］さず［何度{なんど}］も［攻撃{こうげき}］できる",
                    "エネルギーを［多{おお}］く［使{つか}］う"),
        new Setting("［攻撃{こうげき}］をやめるダメージ", "", 0,
                    "ガードやよける［動{うご}］きに［移{うつ}］りやすい",
                    "ためや［連射{れんしゃ}］がとぎれやすい",
                    "ためや［連射{れんしゃ}］を［続{つづ}］けやすい",
                    "［攻撃中{こうげきちゅう}］にダメージを［受{う}］けやすい"),
        new Setting("ガードを［始{はじ}］めるダメージ", "", 0,
                    "［小{ちい}］さいダメージから［守{まも}］りやすい",
                    "［弱{よわ}］い［攻撃{こうげき}］にも［反応{はんのう}］する",
                    "［弱{よわ}］い［攻撃{こうげき}］で［手{て}］を［止{と}］めにくい",
                    "ガードやよける［反応{はんのう}］が［減{へ}］る"),
        new Setting("［横{よこ}］によける［距離{きょり}］", " m", 1,
                    "よけるエネルギーが［少{すく}］なくすむ",
                    "ガードができるときはガードを［選{えら}］ぶ",
                    "ガードより［先{さき}］によけることがある",
                    "エネルギーを［多{おお}］く［使{つか}］う"),
        new Setting("ガードする［時間{じかん}］", "［秒{びょう}］", 1,
                    "［次{つぎ}］の［行動{こうどう}］に［早{はや}］く［移{うつ}］れる",
                    "［後{あと}］から［来{く}］た［弾{たま}］に［弱{よわ}］い",
                    "［続{つづ}］けて［来{く}］る［弾{たま}］にも［強{つよ}］い",
                    "［動{うご}］けない［時間{じかん}］が［長{なが}］くなる"),
        new Setting("［回復{かいふく}］を［始{はじ}］めるHP", "", 0,
                    "HPが［少{すく}］なくなるまで［戦{たたか}］える",
                    "［回復前{かいふくまえ}］に［倒{たお}］されやすい",
                    "HPが［多{おお}］めでも［回復{かいふく}］できる",
                    "2［回{かい}］の［回復{かいふく}］を［早{はや}］く［使{つか}］いやすい"),
        new Setting("［回復{かいふく}］する［時間{じかん}］", "［秒{びょう}］", 1,
                    "［次{つぎ}］の［行動{こうどう}］に［早{はや}］く［移{うつ}］れる",
                    "1［回{かい}］で［戻{もど}］るHPが［少{すく}］ない",
                    "1［回{かい}］で［戻{もど}］るHPが［多{おお}］い",
                    "［回復中{かいふくちゅう}］は［守{まも}］れない"),
        new Setting("エネルギーをためる［時間{じかん}］", "［秒{びょう}］", 1,
                    "［次{つぎ}］の［行動{こうどう}］に［早{はや}］く［移{うつ}］れる",
                    "1［回{かい}］にたまるエネルギーが［少{すく}］ない",
                    "まとめてエネルギーがたまる",
                    "ためている［間{あいだ}］は［守{まも}］れない")
    };

    internal static readonly string[] Questions = {
        "［相手{あいて}］と どれだけはなれる？",
        "［攻撃{こうげき}］をためるのは［何秒{なんびょう}］？",
        "［何回{なんかい}］つづけて［攻撃{こうげき}］する？",
        "［何{なん}］ダメージ［受{う}］けそうなら［攻撃中断{こうげきちゅうだん}］？",
        "［何{なん}］ダメージ［受{う}］けそうなら［守{まも}］る？",
        "どこまで［横{よこ}］によける？",
        "［何秒{なんびょう}］ガードする？",
        "［自分{じぶん}］のHPがいくつ［以下{いか}］で［回復{かいふく}］？",
        "［何秒{なんびょう}］かけて［回復{かいふく}］する？",
        "エネルギーをためるのは［何秒{なんびょう}］？"
    };

    internal static string SettingConnection(int index, BattleSettings settings)
    {
        string At(int other) => Settings[other].Format(settings.GetValue(other));
        switch (index)
        {
        case 0:
            return "この［距離{きょり}］を［目安{めやす}］に［移動{いどう}］。［攻撃{こうげき}］するときに［近{ちか}］ければ［直接攻撃{ちょくせつこうげき}］、［遠{とお}］ければ［弾{たま}］。";
        case 1:
            return "［攻撃前{こうげきまえ}］にためる［時間{じかん}］。この［秒数{びょうすう}］だと［弾{たま}］の［種類{しゅるい}］は " +
                   Element(settings.PlayerElement()) + "。";
        case 2:
            return At(1) + " ためた［後{あと}］の［最大回数{さいだいかいすう}］。エネルギーが［足{た}］りないと［止{と}］まる。";
        case 3:
            return "［予想{よそう}］ダメージがこの［値{あたい}］とガードの " + At(4) +
                   "［両方{りょうほう}］に［届{とど}］くと、ためや［連射{れんしゃ}］をやめて［守{まも}］ることがある。";
        case 4:
            return "ガードやよける［判断{はんだん}］に［使{つか}］う［予想{よそう}］ダメージ。ためや［連射中{れんしゃちゅう}］は " + At(3) +
                   " にも［届{とど}］く［必要{ひつよう}］がある。";
        case 5:
            int cost = BattleSimulation.DodgeCost(settings);
            var first = BattleSimulation.Defense(settings, BattleAction.Wait, settings.GuardThreshold,
                                                 0, BattleSimulation.MaxAmmo, 0, 0);
            string action = first == BattleAction.Dodge ? "よけるのが［先{さき}］" : "ガードが［先{さき}］";
            return $"よけるとエネルギーを {cost} ［使{{つか}}］う。［両方{{りょうほう}}］できるときは {action}。";
        case 6:
            return "ガードしている［間{あいだ}］は［動{うご}］けない。［当{あ}］たったときのダメージが［減{へ}］る。";
        case 7:
            return "HPがこの［値{あたい}］［以下{いか}］で［回復{かいふく}］。エネルギーが2［必要{ひつよう}］で、1バトルに2［回{かい}］まで。";
        case 8:
            return "HPが " + At(7) +
                   " ［以下{いか}］で［回復{かいふく}］できる。HPは［回復{かいふく}］が［終{お}］わったときに［戻{もど}］る。";
        case 9:
            return "エネルギーが2［以下{いか}］のときにためられる。［終{お}］わったときにまとめてたまる。";
        default:
            throw new System.ArgumentOutOfRangeException(nameof(index));
        }
    }

    internal static readonly string[] Models = { "［岩{いわ}］の［巨人{きょじん}］",
                                                 "マシンウルフ",
                                                 "ドラゴン",
                                                 "［植物{しょくぶつ}］",
                                                 "アンドロイド",
                                                 "［昆虫{こんちゅう}］",
                                                 "［深海{しんかい}］",
                                                 "［鳥{とり}］",
                                                 "［恐竜{きょうりゅう}］",
                                                 "エイリアン" };
    internal static readonly string[] Styles = { "スピード", "［大技{おおわざ}］", "ガード", "よける",
                                                 "［回復{かいふく}］" };
    internal static readonly string[] Traits = {
        "［早{はや}］めに［攻撃{こうげき}］を［始{はじ}］める。",
        "［時間{じかん}］をかけて［強{つよ}］い［攻撃{こうげき}］を［出{だ}］す。",
        "［相手{あいて}］の［攻撃{こうげき}］をガードする。", "［横{よこ}］に［大{おお}］きくよける。",
        "［減{へ}］ったHPを［回復{かいふく}］する。"
    };

    internal static readonly string[] Abilities = {
        "［岩{いわ}］の［盾{たて}］   ガードしている［間{あいだ}］のダメージが［少{すく}］ない。",
        "［速{はや}］い［足{あし}］   ［相手{あいて}］との［距離{きょり}］をすばやく［変{か}］える。",
        "［炎{ほのお}］の［息{いき}］   ［炎{ほのお}］の［弾{たま}］が［広{ひろ}］く［届{とど}］く。",
        "［根{ね}］の［力{ちから}］   1［回{かい}］の［回復{かいふく}］でHPがたくさん［戻{もど}］る。",
        "［予備{よび}］の［電池{でんち}］   エネルギーがたくさんたまる。",
        "［羽{は}］ばたき   よけたあと、［次{つぎ}］もすぐによけやすい。",
        "［海{うみ}］の［冷{つめ}］たさ   ［氷{こおり}］が［当{あ}］たると、［相手{あいて}］の［動{うご}］きが［長{なが}］く［遅{おそ}］くなる。",
        "［速{はや}］い［羽{はね}］   ［飛{と}］ばした［弾{たま}］が［早{はや}］く［届{とど}］く。",
        "［長{なが}］い［爪{つめ}］   ［少{すこ}］し［離{はな}］れたところから［爪{つめ}］が［届{とど}］く。",
        "［曲{ま}］がる［雷{かみなり}］   ［雷{かみなり}］の［弾{たま}］が［相手{あいて}］を［追{お}］いかける。"
    };

    internal static readonly string[] Arenas = { "［草原{そうげん}］と［未来都市{みらいとし}］",
                                                 "［森{もり}］の［研究所{けんきゅうじょ}］",
                                                 "［大{おお}］きな［滝{たき}］" };
    internal static readonly string[] Slots = { "［帽子{ぼうし}］", "［顔{かお}］", "［上着{うわぎ}］",
                                                "ズボン",           "［靴{くつ}］", "［背中{せなか}］" };
    internal static readonly string[,] Clothes = {
        { "なし", "キャップ", "ヘルメット" },     { "なし", "ゴーグル", "マスク" },
        { "なし", "ジャケット", "プロテクター" }, { "なし", "ショーツ", "カーゴ" },
        { "なし", "スニーカー", "ブーツ" },       { "なし", "リュック", "ブースター" }
    };

    internal static readonly string[] Metrics = {
        "［勝率{しょうりつ}］",       "［残{のこ}］りHP",
        "［時間{じかん}］",           "［攻撃回数{こうげきかいすう}］",
        "［命中率{めいちゅうりつ}］", "［回避率{かいひりつ}］",
        "［回復量{かいふくりょう}］", "エネルギー［切{ぎ}］れの［回数{かいすう}］"
    };

    internal static string MetricValue(int metric, float value)
    {
        switch (metric)
        {
        case 0:
        case 4:
        case 5:
            return value.ToString("0%");
        case 2:
            return value.ToString("0.0") + "［秒{びょう}］";
        default:
            return value.ToString("0.#");
        }
    }

    internal const string DodgeRateHelp =
        "［相手{あいて}］の［攻撃{こうげき}］のうち、［横{よこ}］によけて［当{あ}］たらなかった［割合{わりあい}］。";

    internal static string Element(BattleElement element)
    {
        switch (element)
        {
        case BattleElement.Fire:
            return "［炎{ほのお}］";
        case BattleElement.Ice:
            return "［氷{こおり}］";
        case BattleElement.Lightning:
            return "［雷{かみなり}］";
        default:
            throw new System.ArgumentOutOfRangeException(nameof(element));
        }
    }

    internal static string EnemyName(int enemy) => Models[enemy / Styles.Length] +
                                                   " / " + Styles[enemy % Styles.Length];

    internal static string Action(BattleAction action)
    {
        switch (action)
        {
        case BattleAction.Attack:
            return "［弾{たま}］";
        case BattleAction.Melee:
            return "［直接攻撃{ちょくせつこうげき}］";
        case BattleAction.Charge:
            return "ためる";
        case BattleAction.Guard:
            return "ガード";
        case BattleAction.Dodge:
            return "よける";
        case BattleAction.Heal:
            return "［回復{かいふく}］";
        case BattleAction.Refill:
            return "エネルギーをためる";
        case BattleAction.Move:
            return "［移動{いどう}］";
        case BattleAction.Ability:
            return "［特別{とくべつ}］な［技{わざ}］";
        default:
            return "［待機{たいき}］";
        }
    }
}
}
