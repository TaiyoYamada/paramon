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

        public Setting(string name, string unit, string shortText, string longText, float min, float max,
                       float step, Func<BattleSettings, float> get, Action<BattleSettings, float> set)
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

    internal static readonly Setting[] Settings = {
        new Setting(
            "チャージ［時間{じかん}］", "［秒{びょう}］",
            "［攻撃{こうげき}］する［前{まえ}］にためる［時間{じかん}］。",
            "［短{みじか}］いと［早{はや}］く［撃{う}］てる。［長{なが}］いと1［発{ぱつ}］が［強{つよ}］くなるぶん、［撃{う}］つまでに［時間{じかん}］がかかる。0.9［秒{びょう}］［以上{いじょう}］で2［発{はつ}］［以下{いか}］なら、ガードにもダメージを［通{とお}］しやすい。",
            .2f, 1.5f, .1f, s => s.ChargeTime, (s, v) => s.ChargeTime = v),
        new Setting(
            "［連射数{れんしゃすう}］", "［発{はつ}］",
            "1［回{かい}］の［攻撃{こうげき}］で［撃{う}］つ［弾{たま}］の［数{かず}］。",
            "［少{すく}］ないと1［発{ぱつ}］が［強{つよ}］く、エネルギーが［残{のこ}］りやすい。［多{おお}］いと［後半{こうはん}］の［弾{たま}］も［当{あ}］てられるぶん、エネルギーを［多{おお}］く［使{つか}］う。",
            1, 5, 1, s => s.BurstShots, (s, v) => s.BurstShots = v),
        new Setting(
            "チャージ［中断{ちゅうだん}］", "%", "どれくらい［危{あぶ}］ないとチャージをやめるか。",
            "［低{ひく}］いと［少{すこ}］しの［危険{きけん}］でもガードや［回避{かいひ}］に［切{き}］り［替{か}］えやすい。［高{たか}］いとため［続{つづ}］けやすく、［相手{あいて}］の［攻撃{こうげき}］を［受{う}］けやすい。",
            0, 1, .01f, s => s.InterruptThreshold, (s, v) => s.InterruptThreshold = v),
        new Setting(
            "ガードの［目安{めやす}］", "%", "ガードを［選{えら}］ぶ［危険{きけん}］の［大{おお}］きさ。",
            "［低{ひく}］いとガードでダメージを［抑{おさ}］えやすいぶん、［攻撃{こうげき}］に［使{つか}］える［時間{じかん}］が［減{へ}］る。［高{たか}］いと［強{つよ}］い［攻撃{こうげき}］の［予告{よこく}］までガードを［控{ひか}］える。",
            0, 1, .01f, s => s.GuardThreshold, (s, v) => s.GuardThreshold = v),
        new Setting(
            "［回避{かいひ}］の［目安{めやす}］", "%",
            "よけるのを［選{えら}］ぶ［危険{きけん}］の［大{おお}］きさ。",
            "［低{ひく}］いとよけやすいぶん、1［回{かい}］につきエネルギーを2［使{つか}］う。［高{たか}］いとエネルギーが［残{のこ}］りやすく、［攻撃{こうげき}］を［受{う}］けやすい。",
            0, 1, .01f, s => s.DodgeThreshold, (s, v) => s.DodgeThreshold = v),
        new Setting(
            "ガード［時間{じかん}］", "［秒{びょう}］", "ガードを［続{つづ}］ける［時間{じかん}］。",
            "［短{みじか}］いと［次{つぎ}］の［攻撃{こうげき}］に［早{はや}］く［移{うつ}］れる。［長{なが}］いと［連射{れんしゃ}］の［後半{こうはん}］まで［守{まも}］りやすいぶん、［次{つぎ}］の［行動{こうどう}］が［遅{おそ}］くなる。",
            .2f, 1.2f, .1f, s => s.GuardDuration, (s, v) => s.GuardDuration = v),
        new Setting(
            "［回復開始{かいふくかいし}］", "%",
            "［体力{たいりょく}］がいくつまで［減{へ}］ると［回復{かいふく}］するか。",
            "［高{たか}］いと［早{はや}］めに［回復{かいふく}］して［体力{たいりょく}］を［保{たも}］てる。［低{ひく}］いと［回復{かいふく}］できる［回数{かいすう}］をあとに［残{のこ}］せるぶん、［先{さき}］に［倒{たお}］されやすい。",
            0, 1, .01f, s => s.HealStart,
            (s, v) =>
            {
                s.HealStart = v;
                s.HealEnd = Math.Max(s.HealEnd, v);
            }),
        new Setting(
            "［回復終了{かいふくしゅうりょう}］", "%",
            "［体力{たいりょく}］がいくつまで［戻{もど}］ると［回復{かいふく}］をやめるか。",
            "［高{たか}］いと［多{おお}］く［回復{かいふく}］できるぶん、［攻撃{こうげき}］に［戻{もど}］るまで［時間{じかん}］がかかる。［低{ひく}］いと［早{はや}］く［攻撃{こうげき}］に［戻{もど}］れる。",
            0, 1, .01f, s => s.HealEnd,
            (s, v) =>
            {
                s.HealEnd = v;
                s.HealStart = Math.Min(s.HealStart, v);
            }),
        new Setting(
            "［補充開始{ほじゅうかいし}］", "%",
            "エネルギーがいくつまで［減{へ}］ると［補充{ほじゅう}］するか。",
            "［高{たか}］いと［早{はや}］めに［補充{ほじゅう}］して、［連射{れんしゃ}］や［回避{かいひ}］のエネルギーを［残{のこ}］せる。［低{ひく}］いと［補充{ほじゅう}］するまで［長{なが}］く［戦{たたか}］える。",
            0, 1, .01f, s => s.RefillStart,
            (s, v) =>
            {
                s.RefillStart = v;
                s.RefillEnd = Math.Max(s.RefillEnd, v);
            }),
        new Setting(
            "［補充終了{ほじゅうしゅうりょう}］", "%",
            "エネルギーがいくつまで［戻{もど}］ると［補充{ほじゅう}］をやめるか。",
            "［高{たか}］いとエネルギーをたくさん［用意{ようい}］できるぶん、［補充{ほじゅう}］に［時間{じかん}］がかかる。［低{ひく}］いと［早{はや}］く［攻撃{こうげき}］に［戻{もど}］れる。",
            0, 1, .01f, s => s.RefillEnd,
            (s, v) =>
            {
                s.RefillEnd = v;
                s.RefillStart = Math.Min(s.RefillStart, v);
            })
    };

    internal static readonly string[] Enemies = { "ラッシュ", "バスター", "シェル", "ステップ", "リペア" };

    internal static readonly string[] Traits = {
        "［短{みじか}］いチャージですばやく［連射{れんしゃ}］する。",
        "［長{なが}］くためて、ガードを［貫{つらぬ}］く［攻撃{こうげき}］を［放{はな}］つ。",
        "［攻撃{こうげき}］を［読{よ}］んで［長{なが}］くガードする。",
        "［攻撃{こうげき}］の［予告{よこく}］に［反応{はんのう}］してよける。",
        "［減{へ}］った［体力{たいりょく}］を［早{はや}］めに［回復{かいふく}］する。"
    };

    internal static readonly string[] Colors = { "ソーダ", "レモン", "ベリー", "メロン", "モモ" };
    internal static readonly string[] Accessories = { "なし", "スター", "アンテナ", "クラウン" };

    internal static string Action(BattleAction action)
    {
        switch (action)
        {
        case BattleAction.Attack:
            return "［攻撃{こうげき}］";
        case BattleAction.Charge:
            return "チャージ";
        case BattleAction.Guard:
            return "ガード";
        case BattleAction.Dodge:
            return "［回避{かいひ}］";
        case BattleAction.Heal:
            return "［回復{かいふく}］";
        case BattleAction.Refill:
            return "［補充{ほじゅう}］";
        default:
            return "［待機{たいき}］";
        }
    }
}
}
