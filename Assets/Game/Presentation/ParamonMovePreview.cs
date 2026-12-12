using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const int MovePreviewSeed = 1;
    private List<BattleFrame> movePreviewFrames;
    private float movePreviewStarted;
    private float movePreviewSpeed;
    private float movePreviewDuration;
    private float movePreviewStillTime;
    private float movePreviewLastTime;
    private int movePreviewIndex;
    private AudioSource movePreviewAudio;

    private bool PlayingMovePreview => movePreviewFrames != null;

    private void PlayMovePreview()
    {
        StopMovePreview();
        var frames = BattleSimulation.Run(player.Settings, enemy, MovePreviewSeed).Frames;
        int windup = 0;
        while (windup < frames.Count && frames[windup].EnemyAction != BattleAction.Ability)
            windup++;
        if (windup == frames.Count)
            return;

        int start = Mathf.Max(0, windup - 2);
        int release = -1;
        int still = windup;
        int end = windup;
        bool active = false;
        bool impact = false;
        for (int i = windup + 1; i < frames.Count && frames[i].Time - frames[start].Time <= 3.1f; i++)
        {
            var previous = frames[i - 1];
            var current = frames[i];
            // 次の技の構えと最初の技の持続範囲が重なっても、最初の着弾を途中で切らない。
            if (release < 0 && previous.EnemyAction == BattleAction.Ability &&
                current.EnemyAmmo < previous.EnemyAmmo)
                release = i;

            end = i;
            if (release < 0)
                continue;

            foreach (var attack in current.EnemyAttacks)
                if (!active && attack.Phase == BattleAttackPhase.Active)
                {
                    still = i;
                    active = true;
                }
            if (active && !impact && current.PlayerHit)
            {
                still = i;
                impact = true;
            }

            // 発芽や弾の着弾は、敵が構えを解いてからも続く。
            if (active && current.EnemyAttacks.Count == 0 && current.EnemyAction != BattleAction.Ability &&
                i >= release + 3)
                break;
        }

        movePreviewFrames = new List<BattleFrame>(end - start + 1);
        for (int i = start; i <= end; i++)
            movePreviewFrames.Add(frames[i]);

        float span = frames[end].Time - frames[start].Time;
        movePreviewSpeed = Mathf.Clamp((span + .26f) / 2.25f, .48f, .88f);
        movePreviewDuration = Mathf.Clamp((span + .26f) / movePreviewSpeed, 2, 4);
        if (capture)
        {
            // 撮影では技の軌道を残す。着地直後は両者が同じ位置に重なる。
            for (int i = windup; i < end; i++)
                if (frames[i].EnemyHeight > frames[still].EnemyHeight)
                    still = i;
            if (frames[still].EnemyHeight == 0)
            {
                int first = still;
                while (first > windup && frames[first - 1].EnemyAttacks.Count > 0)
                    first--;
                for (int i = Mathf.Max(first, still - 2); i < still; i++)
                    foreach (var attack in frames[i].EnemyAttacks)
                        if (attack.Phase == BattleAttackPhase.Active)
                            still = i;
            }
            movePreviewStillTime = frames[still].Time - frames[start].Time + .045f;
        }
        movePreviewStarted = Time.unscaledTime;
        movePreviewLastTime = -1;
        UpdateMovePreview();
    }

    private void StopMovePreview()
    {
        if (!PlayingMovePreview)
            return;

        movePreviewFrames = null;
        if (movePreviewAudio)
            movePreviewAudio.Stop();
        Stage.EndMovePreview();
    }

    private void UpdateMovePreview()
    {
        if (!PlayingMovePreview)
            return;

        bool still = capture && Capture.MotionTime < 0;
        float elapsed = capture ? Capture.MotionTime : Time.unscaledTime - movePreviewStarted;
        if (elapsed >= movePreviewDuration)
        {
            StopMovePreview();
            return;
        }

        float time = still ? movePreviewStillTime : elapsed * movePreviewSpeed;
        float clock = movePreviewFrames[0].Time + time;
        bool seek = movePreviewLastTime < 0 || time < movePreviewLastTime;
        if (seek)
            movePreviewIndex = 0;
        int previous = movePreviewIndex;
        while (movePreviewIndex + 1 < movePreviewFrames.Count &&
               movePreviewFrames[movePreviewIndex + 1].Time <= clock)
            movePreviewIndex++;

        Stage.Display(movePreviewFrames, movePreviewIndex, false, clock, seek);
        movePreviewLastTime = time;
        if (still || seek || meter.mute || previous == movePreviewIndex)
            return;

        AudioClip move = null;
        AudioClip contact = null;
        for (int i = Mathf.Max(previous + 1, movePreviewIndex - 1); i <= movePreviewIndex; i++)
        {
            var current = movePreviewFrames[i];
            move = EnemyMoveCue(movePreviewFrames[i - 1], current) ?? move;
            if (current.PlayerHit)
            {
                var cue = current.PlayerAction == BattleAction.Guard ? BattleCue.Block : BattleCue.Impact;
                contact = battleSounds[(int)cue].Left;
            }
        }

        if (move == null && contact == null)
            return;

        if (!movePreviewAudio)
        {
            movePreviewAudio = gameObject.AddComponent<AudioSource>();
            movePreviewAudio.playOnAwake = false;
        }
        movePreviewAudio.pitch = EnemyMovePitch(movePreviewSpeed);
        movePreviewAudio.volume = Gains[effectLevel];
        if (move != null)
            movePreviewAudio.PlayOneShot(move, contact == null ? .56f : .42f);
        if (contact != null)
            movePreviewAudio.PlayOneShot(contact, .60f);
    }
}
}
