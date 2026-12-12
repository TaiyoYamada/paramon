using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private Page returnFromConditions;
    private Texture2D conditionIcons;

    private void ConditionIcon(Rect rect, bool random)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        conditionIcons ??= Resources.Load<Texture2D>("Conditions");
        GUI.DrawTextureWithTexCoords(rect, conditionIcons, R(random ? .5f : 0, 0, .5f, 1));
    }

    private void SeedKey(Rect rect)
    {
        bool clicked = Press(rect);
        Rect face = Key(rect, slate, Down(rect));
        float size = Mathf.Min(55, face.height);
        ConditionIcon(R(face.x + 5, face.center.y - size / 2, size, size), randomSeed);
        face.xMin += size + 8;
        Text(face, randomSeed ? "シードを［毎回{まいかい}］かえる" : "シードをそろえる", 20, white, true,
             true);
        if (clicked)
            Go(Page.Conditions);
    }

    private void Conditions()
    {
        bool history = returnFromConditions == Page.History;
        Panel(R(28, 123, 1144, 170));
        Text(R(57, 140, 1085, 58), "シードは［乱数{らんすう}］のもとになる［数{かず}］だよ。", 30, gold, true,
             true);
        Text(
            R(55, 201, 1090, 62),
            "はじめの［距離{きょり}］、［弾{たま}］のずれ、ダメージのばらつきに［乱数{らんすう}］を［使{つか}］うよ。",
            24, white, true);

        if (history)
        {
            var records = notebook.Entries;
            Record a = records[firstRecord], b = records[secondRecord];
            ConditionRecord(610, firstRecord, "A", orange);
            ConditionRecord(28, secondRecord, "B", aqua);
            bool sameOpponent = a.Enemy == b.Enemy && a.Opponent == b.Opponent;
            Text(
                R(28, 617, 1144, 69),
                sameOpponent && a.Seed == b.Seed
                    ? "［相手{あいて}］もシードも［同{おな}］じ。［対戦成績{たいせんせいせき}］で［設定{せってい}］も［比{くら}］べよう。"
                    : "［相手{あいて}］とシードを［見{み}］たら、［対戦成績{たいせんせいせき}］で［設定{せってい}］も［比{くら}］べよう。",
                26, white, true, true);
            if (Button(R(361, 708, 478, 94), "［対戦成績{たいせんせいせき}］にもどる", orange, 27))
                Go(Page.History);
            return;
        }

        for (int i = 0; i < 2; i++)
        {
            bool random = i == 1;
            bool selected = random == randomSeed;
            float x = 28 + 582 * i;
            Rect card = R(x, 317, 562, 504);
            if (selected)
                Plate(Inset(card, -4), gold, 25);
            Panel(card);
            if (selected)
            {
                SelectionTick(new Vector2(x + 50, 364));
                Text(R(x + 74, 339, 141, 50), "いまの［設定{せってい}］", 21, gold, false, true);
            }
            ConditionIcon(R(x + 189, 342, 184, 184), random);
            Text(R(x + 25, 536, 512, 57),
                 random ? "［毎回{まいかい}］シードを［引{ひ}］き［直{なお}］す"
                        : "［同{おな}］じ［相手{あいて}］なら［毎回{まいかい}］［同{おな}］じシード",
                 27, white, true, true);
            Text(R(x + 37, 601, 488, 87),
                 random
                     ? "ちがう［条件{じょうけん}］でも、\nうまくいくか［試{ため}］したいとき。"
                     : "［設定{せってい}］だけを［変{か}］えて、\n［結果{けっか}］を［比{くら}］べたいとき。",
                 23, muted, true);
            if (Button(R(x + 33, 705, 496, 88), selected ? "このままもどる" : "こちらにかえる",
                       selected ? gold : white, 26))
            {
                randomSeed = random;
                Go(returnFromConditions);
                return;
            }
        }
    }

    private void ConditionRecord(float x, int index, string label, Color color)
    {
        var record = notebook.Entries[index];
        Panel(R(x, 318, 562, 273));
        Plate(R(x + 24, 342, 75, 65), color, 12);
        Text(R(x + 24, 342, 75, 65), label, 32, ink, true, true);
        Text(R(x + 117, 342, 415, 65), $"［記録{{きろく}}］ #{notebook.Entries.Count - index}", 28, white,
             false, true);
        Text(R(x + 32, 425, 128, 58), "［相手{あいて}］", 23, muted);
        Text(R(x + 166, 425, 370, 58), record.Opponent, 25, white, false, true);
        Text(R(x + 32, 496, 128, 58), "シード", 23, muted);
        Text(R(x + 166, 496, 370, 58), record.Seed.ToString(), 32, color, false, true);
    }
}
}
