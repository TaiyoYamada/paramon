using System;
using Paramon.Battle;

namespace Paramon.Presentation
{
    internal static class GameCopy
    {
        internal sealed class Setting
        {
            public readonly string Name;
            public readonly string Unit;
            public readonly string Short;
            public readonly string Long;
            public readonly float Min;
            public readonly float Max;
            public readonly float Step;
            public readonly Func<BattleSettings, float> Get;
            public readonly Action<BattleSettings, float> Set;

            public Setting(string name, string unit, string shortText, string longText,
                float min, float max, float step, Func<BattleSettings, float> get,
                Action<BattleSettings, float> set)
            {
                Name = name;
                Unit = unit;
                Short = shortText;
                Long = longText;
                Min = min;
                Max = max;
                Step = step;
                Get = get;
                Set = set;
            }

            public string Format(float value)
            {
                if (Unit == "%")
                    return UnityEngine.Mathf.RoundToInt(value * 100) + "%";
                return value.ToString(Step == 1 ? "0" : "0.0") + Unit;
            }
        }

        internal static readonly Setting[] Settings =
        {
            new Setting("チャージ［時間{じかん}］", "［秒{びょう}］",
                "［攻撃{こうげき}］する［前{まえ}］にためる［時間{じかん}］。",
                "［短{みじか}］いと、ため［終{お}］わってすぐに［攻撃{こうげき}］できる。［時間{じかん}］を［変{か}］え、［相手{あいて}］が［先{さき}］に［攻撃{こうげき}］するか［見{み}］てみよう。",
                .2f, 1.5f, .1f, s => s.ChargeTime, (s, v) => s.ChargeTime = v),
            new Setting("［連射数{れんしゃすう}］", "［発{はつ}］",
                "1［回{かい}］の［攻撃{こうげき}］で［撃{う}］つ［弾{たま}］の［数{かず}］。",
                "［増{ふ}］やすと1［回{かい}］でたくさん［撃{う}］てる。そのぶんエネルギーが［早{はや}］くなくなり、［補充{ほじゅう}］が［必要{ひつよう}］になる。",
                1, 5, 1, s => s.BurstShots, (s, v) => s.BurstShots = v),
            new Setting("チャージ［中断{ちゅうだん}］", "%",
                "どれくらい［危{あぶ}］ないとチャージをやめるか。",
                "［相手{あいて}］の［攻撃{こうげき}］の［予告{よこく}］がこの［割合{わりあい}］［以上{いじょう}］なら、ためている［途中{とちゅう}］で［中断{ちゅうだん}］を［選{えら}］ぶ。",
                0, 1, .01f, s => s.InterruptThreshold, (s, v) => s.InterruptThreshold = v),
            new Setting("ガードの［目安{めやす}］", "%",
                "ガードを［選{えら}］ぶ［危険{きけん}］の［大{おお}］きさ。",
                "［攻撃{こうげき}］の［予告{よこく}］がこの［割合{わりあい}］［以上{いじょう}］のとき、ガードでダメージを［抑{おさ}］える。［下{さ}］げるとガードを［選{えら}］びやすい。",
                0, 1, .01f, s => s.GuardThreshold, (s, v) => s.GuardThreshold = v),
            new Setting("［回避{かいひ}］の［目安{めやす}］", "%",
                "よけるのを［選{えら}］ぶ［危険{きけん}］の［大{おお}］きさ。",
                "［攻撃{こうげき}］の［予告{よこく}］がこの［割合{わりあい}］［以上{いじょう}］のとき、よけようとする。［下{さ}］げると［回避{かいひ}］を［選{えら}］びやすい。",
                0, 1, .01f, s => s.DodgeThreshold, (s, v) => s.DodgeThreshold = v),
            new Setting("ガード［時間{じかん}］", "［秒{びょう}］",
                "ガードを［続{つづ}］ける［時間{じかん}］。",
                "［長{なが}］くするとガードする［時間{じかん}］が［増{ふ}］える。ガードを［終{お}］えてから［次{つぎ}］の［行動{こうどう}］を［選{えら}］ぶ。",
                .2f, 1.2f, .1f, s => s.GuardDuration, (s, v) => s.GuardDuration = v),
            new Setting("［回復開始{かいふくかいし}］", "%",
                "［体力{たいりょく}］がいくつまで［減{へ}］ると［回復{かいふく}］するか。",
                "［残{のこ}］り［体力{たいりょく}］がこの［割合{わりあい}］［以下{いか}］になると、［回復{かいふく}］を［始{はじ}］める。［回復終了{かいふくしゅうりょう}］とセットで［調整{ちょうせい}］しよう。",
                0, 1, .01f, s => s.HealStart, (s, v) => { s.HealStart = v; s.HealEnd = Math.Max(s.HealEnd, v); }),
            new Setting("［回復終了{かいふくしゅうりょう}］", "%",
                "［体力{たいりょく}］がいくつまで［戻{もど}］ると［回復{かいふく}］をやめるか。",
                "［回復{かいふく}］を［始{はじ}］めたら、［体力{たいりょく}］がこの［割合{わりあい}］に［届{とど}］くまで［続{つづ}］ける。",
                0, 1, .01f, s => s.HealEnd, (s, v) => { s.HealEnd = v; s.HealStart = Math.Min(s.HealStart, v); }),
            new Setting("［補充開始{ほじゅうかいし}］", "%",
                "エネルギーがいくつまで［減{へ}］ると［補充{ほじゅう}］するか。",
                "［残{のこ}］りのエネルギーがこの［割合{わりあい}］［以下{いか}］になると、［補充{ほじゅう}］を［始{はじ}］める。［補充終了{ほじゅうしゅうりょう}］とセットで［調整{ちょうせい}］しよう。",
                0, 1, .01f, s => s.RefillStart, (s, v) => { s.RefillStart = v; s.RefillEnd = Math.Max(s.RefillEnd, v); }),
            new Setting("［補充終了{ほじゅうしゅうりょう}］", "%",
                "エネルギーがいくつまで［戻{もど}］ると［補充{ほじゅう}］をやめるか。",
                "［補充{ほじゅう}］を［始{はじ}］めたら、エネルギーがこの［割合{わりあい}］に［届{とど}］くまで［続{つづ}］ける。",
                0, 1, .01f, s => s.RefillEnd, (s, v) => { s.RefillEnd = v; s.RefillStart = Math.Min(s.RefillStart, v); })
        };

        internal static readonly string[] Enemies = { "ラッシュ", "バスター", "シェル", "ステップ", "リペア" };

        internal static readonly string[] Traits =
        {
            "［少{すく}］ない［弾{たま}］ですばやく［連射{れんしゃ}］する。",
            "［長{なが}］くためて［重{おも}］い［一撃{いちげき}］を［放{はな}］つ。",
            "［攻撃{こうげき}］を［読{よ}］んでガードする。",
            "［攻撃{こうげき}］の［予告{よこく}］に［反応{はんのう}］してよける。",
            "［減{へ}］った［体力{たいりょく}］をこまめに［回復{かいふく}］する。"
        };

        internal static readonly string[] Colors = { "ソーダ", "レモン", "ベリー", "メロン", "モモ" };
        internal static readonly string[] Accessories = { "なし", "スター", "アンテナ", "クラウン" };

        internal static string Action(BattleAction action)
        {
            switch (action)
            {
                case BattleAction.Attack: return "［攻撃{こうげき}］";
                case BattleAction.Charge: return "チャージ";
                case BattleAction.Guard: return "ガード";
                case BattleAction.Dodge: return "［回避{かいひ}］";
                case BattleAction.Heal: return "［回復{かいふく}］";
                case BattleAction.Refill: return "［補充{ほじゅう}］";
                default: return "［待機{たいき}］";
            }
        }
    }
}
