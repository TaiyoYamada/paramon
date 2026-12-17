using System;
using Paramon.Battle;
using Paramon.Presentation;

internal static class PlaybackChecks
{
    internal static void Run()
    {
        var playback = new BattlePlayback();
        // 旧版ではこのシードの開幕でスキップを押せ、8.4秒の勝利を即座に表示していた。
        var win = BattleSimulation.Run(BattleSettings.Default(), 18, 11);
        Expect(win.Won && win.Frames[0].PlayerHp == 100 && win.Frames[0].EnemyHp == 100 &&
                   Near(win.Duration, 8.4f),
               "準備した固定勝利と初期HPを再現できません。");
        Expect(!playback.RequestSkip(false, 0, false) && !playback.ConfirmSkip(false, 0, false),
               "対峙中の連打を受け付けました。");
        Expect(!playback.RequestSkip(true, 0, false), "最初の試合フレームが出る前にスキップできました。");
        Expect(!playback.ConfirmSkip(true, .1f, false), "確認画面を経由しない入力で終了しました。");
        Expect(playback.RequestSkip(true, .1f, false) && !playback.RequestSkip(true, .1f, false) &&
                   playback.SkipPending,
               "スキップ要求と確定が分離されていません。");
        playback.CancelSkip();
        Expect(!playback.ConfirmSkip(true, .1f, false), "取り消した操作が確定しました。");
        Expect(playback.RequestSkip(true, .2f, false) && playback.ConfirmSkip(true, .2f, false) &&
                   !playback.SkipPending,
               "対戦中の意図したスキップができません。");
        Expect(playback.RequestSkip(true, .2f, false) && !playback.ConfirmSkip(true, .3f, true),
               "決着済みの試合を重ねて終了しました。");

        Expect(playback.FrameDelta(.33f) == 0, "読み込み直後の差分を足しました。");
        float elapsed = BattlePlayback.Advance(0, win.Duration, playback.FrameDelta(.02f), 1);
        playback.RequestSkip(true, elapsed, false);
        playback.Suspend();
        float resumed = BattlePlayback.Advance(elapsed, win.Duration, playback.FrameDelta(60), 3);
        Expect(Near(elapsed, .02f) && Near(resumed, elapsed) && !playback.SkipPending,
               "停止中の時間や押しかけの操作が復帰時に持ち越されました。");
        Expect(Near(BattlePlayback.Advance(resumed, win.Duration, playback.FrameDelta(.02f), 3), .08f),
               "復帰後の通常の時間差分が進みません。");

        Expect(Near(BattlePlayback.Advance(7.8f, 8.4f, .10f, 3), 7.9625f),
               "減速区間をまたぐフレームで決着演出が飛びました。");
        foreach (int speed in new[] { 1, 2, 3 })
        {
            float fast = 0;
            for (int i = 0; i < 40 && fast < .20f; i++)
                fast = BattlePlayback.Advance(fast, .20f, .02f, speed);
            Expect(Near(fast, .20f), "短い試合の決着時間が変わりました。");
            float visible = 0;
            for (int i = 0; i < 2000 && visible < win.Duration; i++)
                visible = BattlePlayback.Advance(visible, win.Duration, 1f / 60, speed);
            Expect(Near(visible, win.Duration), "速度の操作が戦闘結果の時刻を変えました。");
        }

        UnityEngine.Debug.Log("対戦の再生検証：固定8.4秒の勝利、開幕連打、確認/取消、復帰、1〜3倍、短い試合");
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < .0001f;

    private static void Expect(bool ok, string reason)
    {
        if (!ok)
            throw new InvalidOperationException(reason);
    }
}
