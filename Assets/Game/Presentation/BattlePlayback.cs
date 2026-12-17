using System;

namespace Paramon.Presentation
{
// 通信や戦闘結果とは独立して、今の端末に表示する対戦を進める。
public sealed class BattlePlayback
{
    private bool needsFreshFrame = true;
    public bool SkipPending { get; private set; }

    public void Reset()
    {
        Suspend();
    }

    public void Suspend()
    {
        needsFreshFrame = true;
        SkipPending = false;
    }

    // 呼び出し側は描画のゲーム時間の差分を渡す。画面がなかった時間は蓄積しない。
    public float FrameDelta(float displayDelta)
    {
        if (!needsFreshFrame)
            return displayDelta;
        needsFreshFrame = false;
        return 0;
    }

    public static float Advance(float elapsed, float duration, float displayDelta, int speed)
    {
        // 決着直前の境界を1フレームでまたいでも、最後の区間には減速を適用する。
        float step = displayDelta * speed;
        float normal = Math.Min(step, Math.Max(0, duration - .55f - elapsed));
        return Math.Min(duration, elapsed + normal + (step - normal) * .45f);
    }

    public static bool CanSkip(bool openingComplete, float elapsed, bool finishing)
    {
        return openingComplete && elapsed > 0 && !finishing;
    }

    public bool RequestSkip(bool openingComplete, float elapsed, bool finishing)
    {
        if (SkipPending || !CanSkip(openingComplete, elapsed, finishing))
            return false;
        SkipPending = true;
        return true;
    }

    public void CancelSkip() => SkipPending = false;

    public bool ConfirmSkip(bool openingComplete, float elapsed, bool finishing)
    {
        bool skip = SkipPending && CanSkip(openingComplete, elapsed, finishing);
        SkipPending = false;
        return skip;
    }
}
}
