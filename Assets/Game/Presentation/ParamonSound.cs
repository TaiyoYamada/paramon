using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const int SoundRate = 44100;
    private readonly List<AudioClip> generatedSounds = new();
    private AudioClip depression;
    private AudioClip tap;
    private AudioClip confirm;
    private AudioClip paired;
    private AudioClip rewardGain;
    private AudioClip rewardLoss;
    private float lastRewardAt = float.NegativeInfinity;
    private AudioClip[] stepTaps;
    private AudioClip opening;
    private AudioClip victory;
    private AudioClip defeat;
    private AudioClip draw;
    private AudioClip[] launches;
    private (AudioClip Left, AudioClip Right)[] battleLaunches;
    private (AudioClip Left, AudioClip Right)[] battleSounds;
    private (AudioClip Left, AudioClip Right)[] charges;
    private readonly AudioClip[] enemyMoveSounds = new AudioClip[BattleSimulation.Enemies.Count + 1];
    private readonly AudioClip[] enemyFollowupSounds = new AudioClip[BattleSimulation.Enemies.Count + 1];
    private AudioSource enemyMoveSource;
    private BattleResult lastSoundResult;
    private float lastMoveSoundAt = float.NegativeInfinity;
    private float lastChargeSoundAt = float.NegativeInfinity;
    private BattleCue lastBattleCue;
    private float lastBattleSoundAt = float.NegativeInfinity;
    private float lastUiSoundAt = float.NegativeInfinity;
    private float lastConfirmSoundAt = float.NegativeInfinity;

    // 同時に起きたときは、発射よりも命中や防御の手応えを優先する。
    private enum BattleCue
    {
        None,
        Launch,
        Refill,
        Heal,
        Dodge,
        Guard,
        Impact,
        Block
    }

    private void LoadSounds()
    {
        var spring = SoundBuffer(.056f);
        AddNoise(spring, 0, .011f, .31f, .49f, .088f);
        AddResonance(spring, 0, .025f, 830, .097f);
        AddResonance(spring, .005f, .047f, 203, .23f);
        AddResonance(spring, .011f, .030f, 358, .09f);
        depression = CreateSound("Switch down", spring);

        var pressed = SoundBuffer(.064f);
        AddNoise(pressed, 0, .019f, .30f, .38f, .093f);
        AddResonance(pressed, 0, .044f, 463, .19f);
        AddResonance(pressed, 0, .025f, 1138, .078f);
        AddResonance(pressed, .017f, .035f, 317, .11f);
        tap = CreateSound("Tap", pressed);

        var accepted = SoundBuffer(.17f);
        AddNoise(accepted, 0, .024f, .28f, .36f, .088f);
        AddResonance(accepted, 0, .079f, 369, .19f);
        AddVoice(accepted, .019f, .139f, 517, 523, .25f, .19f, .38f);
        AddVoice(accepted, .036f, .126f, 655, 659, .14f, .09f, .41f);
        AddResonance(accepted, .036f, .068f, 1287, .062f);
        confirm = CreateSound("Confirm", accepted);

        var gain = SoundBuffer(.19f);
        AddResonance(gain, 0, .12f, 784, .23f);
        AddVoice(gain, .044f, .14f, 1150, 1175, .21f, .07f, .37f);
        AddResonance(gain, .044f, .08f, 2349, .054f);
        rewardGain = CreateSound("Reward up", gain);

        var loss = SoundBuffer(.15f);
        AddVoice(loss, 0, .094f, 392, 330, .18f, .08f, .49f);
        AddResonance(loss, .045f, .1f, 262, .26f);
        rewardLoss = CreateSound("Reward down", loss);

        var greeting = SoundBuffer(.53f);
        AddResonance(greeting, 0, .16f, 523.25f, .25f);
        AddVoice(greeting, .013f, .26f, 654, 659, .11f, .08f, .36f);
        AddResonance(greeting, .115f, .31f, 784, .25f);
        AddVoice(greeting, .123f, .38f, 1039, 1046, .103f, .11f, .45f);
        paired = CreateSpatialSound("Pair ready", greeting, .17f, .12f);

        stepTaps = new AudioClip[BattleSettings.StepCount];
        for (int step = 0; step < stepTaps.Length; step++)
        {
            float frequency = 351 * Mathf.Pow(1.12f, step);
            var notch = SoundBuffer(.068f);
            AddNoise(notch, 0, .016f, .23f, .31f, .082f);
            AddResonance(notch, 0, .057f, frequency, .24f);
            AddResonance(notch, 0, .032f, frequency * 2.38f, .060f);
            AddResonance(notch, .009f, .036f, 275, .086f);
            stepTaps[step] = CreateSound($"Notch {step + 1}", notch);
        }

        // 0.18秒のバッジ着地に合わせ、初手の前に格納庫の反響を収める。
        var faceoff = SoundBuffer(.77f);
        AddNoise(faceoff, .014f, .165f, .39f, .22f, .019f, .058f);
        AddVoice(faceoff, .027f, .153f, 81, 238, .18f, .58f, .95f, .079f);
        AddNoise(faceoff, .18f, .051f, .32f, .34f, .048f);
        AddVoice(faceoff, .18f, .218f, 172, 93, .31f, .40f, .42f);
        AddResonance(faceoff, .18f, .29f, 549, .19f);
        AddResonance(faceoff, .182f, .21f, 861, .094f);
        AddResonance(faceoff, .19f, .12f, 1484, .047f);
        AddNoise(faceoff, .52f, .17f, .29f, .23f, .029f, .047f);
        AddVoice(faceoff, .53f, .22f, 327, 527, .12f, .19f, .71f, .042f);
        opening = CreateSpatialSound("Opening", faceoff, 0, .29f);

        launches = new AudioClip[(int)BattleElement.Lightning + 1];
        battleLaunches = new(AudioClip Left, AudioClip Right)[launches.Length];
        charges = new(AudioClip Left, AudioClip Right)[launches.Length];
        // 発射音の響きを予告し、最短のチャージでも次の発射の前に消す。
        var kindle = SoundBuffer(.26f);
        AddNoise(kindle, 0, .25f, .62f, .17f, .014f, .065f);
        AddNoise(kindle, .056f, .19f, .28f, .41f, .11f, .088f);
        AddVoice(kindle, .008f, .236f, 89, 178, .18f, .62f, 1.68f, .069f);
        AddVoice(kindle, .048f, .20f, 135, 265, .092f, .49f, 1.4f, .08f);
        charges[(int)BattleElement.Fire] = CreateBattleSound("Ember", kindle, .20f);

        var frost = SoundBuffer(.26f);
        AddResonance(frost, .004f, .22f, 722, .156f);
        AddResonance(frost, .027f, .21f, 1090, .078f);
        AddResonance(frost, .06f, .193f, 1457, .064f);
        System.Array.Reverse(frost);
        AddNoise(frost, 0, .256f, .39f, .40f, .055f, .09f);
        charges[(int)BattleElement.Ice] = CreateBattleSound("Frost", frost, .23f);

        var staticField = SoundBuffer(.23f);
        AddVoice(staticField, 0, .22f, 110, 218, .142f, .63f, 1.52f, .075f);
        for (int i = 0; i < 4; i++)
        {
            float onset = .011f + i * (.067f - i * .005f);
            AddNoise(staticField, onset, .058f, .16f + i * .09f, .64f, .086f, .006f);
            AddVoice(staticField, onset, .065f, 290 + i * 68, 404 + i * 79, .086f, .94f, .8f);
        }
        charges[(int)BattleElement.Lightning] = CreateBattleSound("Static", staticField, .14f);

        var fire = SoundBuffer(.29f);
        AddNoise(fire, 0, .054f, .50f, .36f, .062f);
        AddVoice(fire, 0, .192f, 195, 79, .29f, .73f, .40f);
        AddVoice(fire, .013f, .233f, 418, 174, .15f, .46f, .53f, .021f);
        AddNoise(fire, .023f, .245f, .63f, .19f, .018f, .024f);
        AddNoise(fire, .057f, .153f, .22f, .31f, .054f, .018f);
        launches[(int)BattleElement.Fire] = CreateSpatialSound("Fire Launch", fire, 0, .21f);
        battleLaunches[(int)BattleElement.Fire] = CreateBattleSound("Fire Launch", fire, .21f);

        var ice = SoundBuffer(.30f);
        AddNoise(ice, .004f, .083f, .38f, .34f, .075f);
        AddVoice(ice, 0, .134f, 230, 114, .23f, .42f, .34f);
        AddResonance(ice, .012f, .252f, 722, .20f);
        AddResonance(ice, .017f, .254f, 743, .093f);
        AddResonance(ice, .024f, .224f, 1238, .088f);
        AddResonance(ice, .035f, .177f, 1771, .042f);
        launches[(int)BattleElement.Ice] = CreateSpatialSound("Ice Launch", ice, 0, .22f);
        battleLaunches[(int)BattleElement.Ice] = CreateBattleSound("Ice Launch", ice, .22f);

        var lightning = SoundBuffer(.245f);
        AddNoise(lightning, 0, .041f, .44f, .42f, .082f);
        AddNoise(lightning, .032f, .036f, .36f, .33f, .077f);
        AddNoise(lightning, .066f, .029f, .26f, .31f, .067f);
        AddVoice(lightning, 0, .104f, 226, 103, .27f, .95f, .32f);
        AddVoice(lightning, .033f, .094f, 271, 143, .15f, 1.07f, .30f);
        AddVoice(lightning, .059f, .154f, 682, 265, .13f, .84f, .46f);
        launches[(int)BattleElement.Lightning] = CreateSpatialSound("Lightning Launch", lightning, 0, .19f);
        battleLaunches[(int)BattleElement.Lightning] = CreateBattleSound("Lightning Launch", lightning, .19f);

        battleSounds = new(AudioClip Left, AudioClip Right)[(int)BattleCue.Block + 1];

        var refill = SoundBuffer(.252f);
        AddNoise(refill, 0, .11f, .34f, .21f, .023f, .031f);
        AddVoice(refill, .016f, .112f, 141, 344, .22f, .76f, .63f, .025f);
        AddNoise(refill, .076f, .035f, .32f, .32f, .073f);
        AddResonance(refill, .081f, .113f, 456, .19f);
        AddResonance(refill, .092f, .123f, 693, .10f);
        battleSounds[(int)BattleCue.Refill] = CreateBattleSound("Refill", refill, .16f);

        var heal = SoundBuffer(.41f);
        AddNoise(heal, 0, .19f, .20f, .19f, .025f, .051f);
        AddVoice(heal, .005f, .24f, 285, 294, .23f, .14f, .61f, .034f);
        AddVoice(heal, .046f, .272f, 427, 440, .19f, .12f, .55f, .042f);
        AddVoice(heal, .093f, .277f, 579, 587, .15f, .12f, .47f, .043f);
        AddVoice(heal, .113f, .203f, 866, 880, .055f, .08f, .44f, .035f);
        battleSounds[(int)BattleCue.Heal] = CreateBattleSound("Heal", heal, .28f);

        var dodge = SoundBuffer(.22f);
        AddResonance(dodge, 0, .072f, 198, .19f);
        AddNoise(dodge, .011f, .159f, .63f, .28f, .029f, .034f);
        AddVoice(dodge, .025f, .141f, 432, 157, .15f, .54f, .52f, .017f);
        AddNoise(dodge, .102f, .079f, .27f, .24f, .061f);
        battleSounds[(int)BattleCue.Dodge] = CreateBattleSound("Dodge", dodge, .14f);

        var guard = SoundBuffer(.228f);
        AddVoice(guard, 0, .119f, 151, 223, .24f, .51f, .41f, .019f);
        AddNoise(guard, .019f, .042f, .27f, .32f, .061f);
        AddResonance(guard, .02f, .164f, 512, .15f);
        AddResonance(guard, .021f, .171f, 537, .095f);
        AddResonance(guard, .029f, .117f, 1031, .063f);
        battleSounds[(int)BattleCue.Guard] = CreateBattleSound("Guard", guard, .21f);

        var impact = SoundBuffer(.255f);
        AddNoise(impact, 0, .062f, .65f, .32f, .043f);
        AddVoice(impact, 0, .167f, 174, 61, .41f, .53f, .34f);
        AddResonance(impact, .001f, .14f, 259, .17f);
        AddResonance(impact, .003f, .073f, 708, .12f);
        AddNoise(impact, .04f, .135f, .28f, .19f, .025f, .019f);
        battleSounds[(int)BattleCue.Impact] = CreateBattleSound("Impact", impact, .30f);

        var block = SoundBuffer(.273f);
        AddNoise(block, 0, .063f, .49f, .41f, .064f);
        AddVoice(block, 0, .138f, 241, 145, .25f, .59f, .32f);
        AddResonance(block, .002f, .213f, 592, .20f);
        AddResonance(block, .005f, .188f, 618, .13f);
        AddResonance(block, .006f, .16f, 1169, .097f);
        AddResonance(block, .011f, .105f, 1683, .048f);
        battleSounds[(int)BattleCue.Block] = CreateBattleSound("Block", block, .28f);

        var won = SoundBuffer(1.21f);
        AddVoice(won, 0, .28f, 390, 392, .24f, .27f, .49f, .023f);
        AddVoice(won, .106f, .29f, 492, 494, .24f, .24f, .48f, .024f);
        AddNoise(won, .213f, .12f, .25f, .23f, .039f, .021f);
        AddVoice(won, .216f, .61f, 196, 196, .23f, .18f, .60f, .044f);
        AddVoice(won, .223f, .64f, 780, 784, .26f, .22f, .64f, .037f);
        AddVoice(won, .237f, .563f, 584, 587, .19f, .17f, .56f, .036f);
        AddResonance(won, .255f, .54f, 1180, .078f);
        AddNoise(won, .47f, .44f, .32f, .32f, .042f, .19f);
        AddResonance(won, .635f, .47f, 1568, .084f);
        AddResonance(won, .687f, .48f, 1976, .044f);
        victory = CreateSpatialSound("Victory", won, 0, .32f);

        var lost = SoundBuffer(1.08f);
        AddNoise(lost, 0, .145f, .22f, .22f, .026f, .024f);
        AddVoice(lost, .015f, .245f, 443, 440, .23f, .19f, .47f, .023f);
        AddVoice(lost, .124f, .324f, 352, 349, .21f, .17f, .48f, .029f);
        AddVoice(lost, .27f, .484f, 296, 294, .24f, .13f, .58f, .039f);
        AddVoice(lost, .289f, .474f, 149, 147, .20f, .13f, .59f, .049f);
        AddResonance(lost, .301f, .407f, 448, .065f);
        AddNoise(lost, .47f, .45f, .29f, .30f, .042f, .18f);
        AddResonance(lost, .635f, .41f, 880, .063f);
        defeat = CreateSpatialSound("Defeat", lost, 0, .27f);

        var tied = SoundBuffer(.73f);
        AddResonance(tied, 0, .168f, 553, .15f);
        AddVoice(tied, .012f, .225f, 392, 392, .23f, .19f, .43f, .023f);
        AddResonance(tied, .162f, .28f, 565, .17f);
        AddVoice(tied, .175f, .484f, 394, 392, .25f, .17f, .59f, .025f);
        AddVoice(tied, .190f, .463f, 293, 294, .17f, .11f, .51f, .042f);
        draw = CreateSpatialSound("Draw", tied, 0, .27f);

        enemyMoveSource = gameObject.AddComponent<AudioSource>();
        enemyMoveSource.playOnAwake = false;
        LoadEnemyMoveSounds();
    }

    private void PlayTap(bool primary)
    {
        float now = Time.unscaledTime;
        // 直前の操作音にかかわらず決定音を鳴らし、決定音どうしの重なりを抑える。
        float previous = primary ? lastConfirmSoundAt : lastUiSoundAt;
        float interval = primary ? .09f : .045f;
        if (meter.mute || now - previous < interval)
            return;

        meter.PlayOneShot(primary ? confirm : tap, primary ? .75f : .64f);
        lastUiSoundAt = now;
        if (primary)
            lastConfirmSoundAt = now;
    }

    private void PlayRewardSound(bool positive)
    {
        float now = Time.unscaledTime;
        if (meter.mute || now - lastRewardAt < .13f)
            return;
        lastRewardAt = now;
        meter.PlayOneShot(positive ? rewardGain : rewardLoss, .65f);
    }

    private void PlayStepSound(int step)
    {
        float now = Time.unscaledTime;
        // 速くなぞっても、68 ms の段の音が同時に3つ重ならないようにする。
        if (meter.mute || now - lastUiSoundAt < .036f)
            return;

        meter.PlayOneShot(stepTaps[step], .70f);
        lastUiSoundAt = now;
    }

    private void PlayOpening()
    {
        if (!meter.mute)
            meter.PlayOneShot(opening, .58f);
    }

    private void PlayBattleSounds(int previousIndex, int currentIndex, float now, float playbackSpeed)
    {
        if (meter.mute || currentIndex <= previousIndex)
            return;

        if (lastSoundResult != result || now < lastMoveSoundAt || now < lastBattleSoundAt ||
            now < lastChargeSoundAt)
        {
            lastSoundResult = result;
            lastMoveSoundAt = lastBattleSoundAt = lastChargeSoundAt = float.NegativeInfinity;
        }

        var frames = result.Frames;
        BattleCue cue = BattleCue.None;
        AudioClip enemyMove = null;
        BattleElement element = default;
        bool firstFighter = true;
        bool firstCharging = false;
        bool secondCharging = false;
        float damage = 0;
        // フレーム落ちで過ぎた音が、現在の動きに重なって鳴らないようにする。
        for (int i = Mathf.Max(previousIndex + 1, currentIndex - 1); i <= currentIndex; i++)
        {
            BattleFrame previous = frames[i - 1];
            BattleFrame current = frames[i];
            enemyMove = EnemyMoveCue(previous, current) ?? enemyMove;
            BattleCue playerCue = ActionCue(previous.PlayerAction, current.PlayerAction, previous.Ammo,
                                            current.Ammo, current.PlayerHit);
            BattleCue enemyCue = ActionCue(previous.EnemyAction, current.EnemyAction, previous.EnemyAmmo,
                                           current.EnemyAmmo, current.EnemyHit);
            firstCharging |=
                previous.PlayerAction != BattleAction.Charge && current.PlayerAction == BattleAction.Charge;
            secondCharging |=
                previous.EnemyAction != BattleAction.Charge && current.EnemyAction == BattleAction.Charge;
            if (playerCue > cue)
            {
                cue = playerCue;
                element = current.PlayerElement;
                firstFighter = true;
                damage = previous.PlayerHp - current.PlayerHp;
            }
            if (enemyCue > cue)
            {
                cue = enemyCue;
                element = current.EnemyElement;
                firstFighter = false;
                damage = previous.EnemyHp - current.EnemyHp;
            }
        }

        float interval = playbackSpeed > 1 ? .21f : .13f;
        float volume = playbackSpeed > 1 ? .59f : playbackSpeed < 1 ? .67f : .84f;
        if (enemyMove != null && now - lastMoveSoundAt >= (playbackSpeed > 1 ? .065f : .045f))
        {
            enemyMoveSource.Stop();
            enemyMoveSource.clip = enemyMove;
            enemyMoveSource.panStereo = localSecond ? -.20f : .20f;
            enemyMoveSource.pitch = EnemyMovePitch(playbackSpeed);
            // 命中音と同じコマでは技音を下げ、当たった手応えを残す。
            enemyMoveSource.volume = Gains[effectLevel] * volume * (cue >= BattleCue.Impact ? .52f : .82f);
            enemyMoveSource.Play();
            lastMoveSoundAt = now;
            DuckForBattleSound(now);
        }
        if (now - lastBattleSoundAt < .072f)
            return;
        if (cue == BattleCue.None)
        {
            // ための予告音は、発射と着弾の間隔を管理する時計を進めない。
            if ((firstCharging || secondCharging) && now - lastChargeSoundAt >= .24f)
            {
                var current = frames[currentIndex];
                firstCharging &= current.PlayerAction == BattleAction.Charge;
                secondCharging &= current.EnemyAction == BattleAction.Charge;
                if (firstCharging || secondCharging)
                {
                    var charge = charges[(int)(firstCharging ? current.PlayerElement : current.EnemyElement)];
                    meter.PlayOneShot(firstCharging != localSecond ? charge.Left : charge.Right,
                                      volume * .46f);
                    lastChargeSoundAt = now;
                }
            }
            return;
        }
        if (cue <= lastBattleCue && now - lastBattleSoundAt < interval)
            return;

        if (cue == BattleCue.Impact)
            volume *= Mathf.Lerp(.83f, 1.06f, damage / 22f);
        var clips = cue == BattleCue.Launch ? battleLaunches[(int)element] : battleSounds[(int)cue];
        meter.PlayOneShot(firstFighter != localSecond ? clips.Left : clips.Right, volume);
        lastBattleCue = cue;
        lastBattleSoundAt = now;
        if (cue is BattleCue.Impact or BattleCue.Block)
            DuckForBattleSound(now);
    }

    private static BattleCue ActionCue(BattleAction previous, BattleAction current, int previousAmmo,
                                       int ammo, bool hit)
    {
        if (hit)
            return current == BattleAction.Guard ? BattleCue.Block : BattleCue.Impact;
        if (current == BattleAction.Attack && ammo < previousAmmo)
            return BattleCue.Launch;
        if (current == previous)
            return BattleCue.None;

        switch (current)
        {
        case BattleAction.Guard:
            return BattleCue.Guard;
        case BattleAction.Dodge:
            return BattleCue.Dodge;
        case BattleAction.Heal:
            return BattleCue.Heal;
        case BattleAction.Refill:
            return BattleCue.Refill;
        default:
            return BattleCue.None;
        }
    }

    private void PlayOutcomeSound(int outcome)
    {
        if (!meter.mute)
            meter.PlayOneShot(outcome > 0 ? victory : outcome < 0 ? defeat : draw);
    }

    private void UpdateEnemyMoveSound()
    {
        if (meter.mute || page != Page.Battle && (page != Page.Replay || !replayPlaying))
            StopEnemyMoveSound();
        else if (page == Page.Battle && !capture)
            enemyMoveSource.pitch = EnemyMovePitch(speed);
    }

    private void StopEnemyMoveSound()
    {
        if (enemyMoveSource.isPlaying)
            enemyMoveSource.Stop();
    }

    private static float EnemyMovePitch(float playbackSpeed) => playbackSpeed == 3
                                                                    ? 2.5f
                                                                    : Mathf.Clamp(playbackSpeed, .78f, 1.65f);

    private AudioClip EnemyMoveCue(BattleFrame previous, BattleFrame current)
    {
        var attacks = current.EnemyAttacks;
        if (attacks.Count == 0)
            return null;

        int model = attacks[0].ModelIndex;
        // 一瞬で終わる技は、エネルギーを使ったコマですでに Wait に戻る。
        if (previous.EnemyAction == BattleAction.Ability && current.EnemyAmmo < previous.EnemyAmmo)
            return enemyMoveSounds[model];

        AudioClip followup = enemyFollowupSounds[model];
        if (followup == null)
            return null;

        var previousAttacks = previous.EnemyAttacks;
        if (model == 24)
        {
            // 跳ねコマの高さが床に戻るたび、次の跳ね始めに音を付ける。
            bool wasAboveFloor = false;
            for (int i = 0; i < previousAttacks.Count; i++)
                wasAboveFloor |=
                    previousAttacks[i].Phase == BattleAttackPhase.Active && previousAttacks[i].Height > .1f;
            for (int i = 0; i < attacks.Count; i++)
                if (wasAboveFloor && attacks[i].Phase == BattleAttackPhase.Active &&
                    attacks[i].Height <= .01f)
                    return followup;
            return null;
        }

        int active = 0;
        for (int i = 0; i < attacks.Count; i++)
            if (attacks[i].Phase == BattleAttackPhase.Active)
                active++;

        if (active == 0)
            return null;

        int previousActive = 0;
        for (int i = 0; i < previousAttacks.Count; i++)
            if (previousAttacks[i].Phase == BattleAttackPhase.Active)
                previousActive++;

        // 複数の弾は一音にまとめ、残って移動しているだけの攻撃では鳴らさない。
        return active > previousActive ? followup : null;
    }

    private void LoadEnemyMoveSounds()
    {
        // 岩の割れ目が走る間、低い揺れに石の砕ける音を重ねる。
        var move = SoundBuffer(.33f);
        AddVoice(move, 0, .30f, 124, 48, .37f, .72f, .70f);
        for (int crack = 0; crack < 3; crack++)
            AddNoise(move, crack * .09f, .086f, .58f - crack * .10f, .51f, .11f);
        enemyMoveSounds[1] = CreateSound("Fissure", move);

        move = SoundBuffer(.27f);
        AddResonance(move, 0, .09f, 748, .27f);
        AddVoice(move, .021f, .225f, 191, 448, .25f, 1.13f, .51f, .035f);
        AddNoise(move, .038f, .205f, .48f, .40f, .12f, .048f);
        enemyMoveSounds[2] = CreateSound("Wolf Lunge", move);

        move = SoundBuffer(.40f);
        AddVoice(move, 0, .214f, 231, 92, .36f, .86f, .44f);
        AddNoise(move, .015f, .36f, .79f, .62f, .053f, .046f);
        AddNoise(move, .071f, .23f, .37f, .31f, .032f);
        enemyMoveSounds[3] = CreateSound("Dragon Breath", move);

        move = SoundBuffer(.17f);
        AddVoice(move, 0, .14f, 433, 124, .30f, .22f, .48f);
        AddResonance(move, .047f, .08f, 320, .17f);
        AddNoise(move, .052f, .079f, .29f, .31f, .19f);
        enemyMoveSounds[4] = CreateSound("Seed Drop", move);
        move = SoundBuffer(.28f);
        AddNoise(move, 0, .19f, .55f, .54f, .12f, .021f);
        AddVoice(move, 0, .195f, 103, 251, .29f, .70f, .53f, .026f);
        AddNoise(move, .077f, .173f, .49f, .72f, .33f, .043f);
        enemyFollowupSounds[4] = CreateSound("Sprout", move);

        move = SoundBuffer(.31f);
        AddVoice(move, 0, .083f, 1008, 723, .19f, .68f, .31f);
        AddVoice(move, .016f, .277f, 410, 423, .32f, 1.68f, .91f, .017f);
        AddVoice(move, .018f, .242f, 837, 844, .14f, .61f, .68f, .022f);
        enemyMoveSounds[5] = CreateSound("Sight Beam", move);

        move = SoundBuffer(.13f);
        AddNoise(move, 0, .030f, .48f, .66f, .24f);
        AddVoice(move, 0, .094f, 1084, 336, .31f, .27f, .31f);
        AddResonance(move, .010f, .075f, 545, .13f);
        enemyMoveSounds[6] = CreateSound("Needle", move);
        enemyFollowupSounds[6] = enemyMoveSounds[6];

        move = SoundBuffer(.38f);
        AddVoice(move, 0, .27f, 158, 95, .32f, .38f, .64f, .037f);
        AddNoise(move, .018f, .329f, .62f, .40f, .12f, .050f);
        AddResonance(move, .018f, .335f, 972, .20f);
        AddResonance(move, .10f, .238f, 1561, .17f);
        enemyMoveSounds[7] = CreateSound("Ice Wave", move);

        move = SoundBuffer(.25f);
        AddNoise(move, 0, .13f, .64f, .65f, .21f, .016f);
        AddNoise(move, .038f, .14f, .58f, .54f, .18f, .018f);
        AddVoice(move, .032f, .183f, 838, 514, .22f, .11f, .55f, .031f);
        enemyMoveSounds[8] = CreateSound("Feather Volley", move);

        move = SoundBuffer(.168f);
        AddNoise(move, 0, .031f, .68f, .61f, .16f);
        AddVoice(move, .006f, .134f, 294, 83, .34f, .51f, .42f);
        AddResonance(move, .014f, .091f, 412, .20f);
        enemyMoveSounds[9] = CreateSound("Bite", move);

        move = SoundBuffer(.39f);
        AddVoice(move, 0, .36f, 344, 506, .31f, 1.27f, .87f, .042f);
        AddVoice(move, .029f, .328f, 378, 536, .25f, .94f, .62f, .029f);
        AddVoice(move, .114f, .24f, 628, 711, .12f, .20f, .54f, .068f);
        enemyMoveSounds[10] = CreateSound("Seeking Orb", move);

        move = SoundBuffer(.18f);
        AddNoise(move, 0, .032f, .65f, .61f, .21f);
        AddResonance(move, 0, .133f, 667, .36f);
        AddResonance(move, .004f, .095f, 1207, .19f);
        enemyMoveSounds[11] = CreateSound("Left Claw", move);
        move = SoundBuffer(.19f);
        AddNoise(move, 0, .045f, .60f, .53f, .14f);
        AddResonance(move, 0, .14f, 492, .34f);
        AddResonance(move, .004f, .112f, 1003, .20f);
        enemyFollowupSounds[11] = CreateSound("Right Claw", move);

        move = SoundBuffer(.39f);
        for (int arc = 0; arc < 5; arc++)
        {
            float start = arc * .051f;
            AddNoise(move, start, .052f, .61f - arc * .075f, .59f, .14f);
            AddVoice(move, start, .099f, 454 - arc * 43, 163, .21f, 1.35f, .48f);
        }
        AddResonance(move, .047f, .29f, 275, .19f);
        enemyMoveSounds[12] = CreateSound("Shock Ring", move);

        move = SoundBuffer(.29f);
        AddVoice(move, 0, .23f, 533, 725, .26f, .34f, .52f);
        AddVoice(move, 0, .23f, 798, 546, .23f, .33f, .52f);
        AddResonance(move, .020f, .24f, 1092, .21f);
        AddResonance(move, .030f, .20f, 1467, .14f);
        enemyMoveSounds[13] = CreateSound("Cross Light", move);

        move = SoundBuffer(.27f);
        AddNoise(move, 0, .102f, .57f, .57f, .21f);
        AddVoice(move, .017f, .222f, 328, 1049, .28f, .52f, .51f, .035f);
        enemyMoveSounds[14] = CreateSound("Tail Lob", move);
        move = SoundBuffer(.24f);
        AddVoice(move, 0, .08f, 266, 111, .34f, .46f, .30f);
        AddNoise(move, .015f, .20f, .54f, .49f, .10f);
        AddVoice(move, .040f, .174f, 606, 304, .16f, .15f, .61f, .033f);
        enemyFollowupSounds[14] = CreateSound("Venom Splash", move);

        move = SoundBuffer(.26f);
        AddVoice(move, 0, .21f, 230, 392, .32f, .34f, .84f, .039f);
        AddNoise(move, .021f, .18f, .37f, .35f, .12f, .048f);
        enemyMoveSounds[15] = CreateSound("Drifting Spore", move);
        move = SoundBuffer(.24f);
        for (int spore = 0; spore < 3; spore++)
            AddVoice(move, spore * .021f, .13f, 421 + spore * 170, 178 + spore * 66, .24f, .37f, .46f);
        enemyFollowupSounds[15] = CreateSound("Spore Split", move);

        move = SoundBuffer(.397f);
        for (int hiss = 0; hiss < 3; hiss++)
            AddNoise(move, hiss * .09f, .17f, .64f - hiss * .11f, .77f, .30f, .028f);
        AddVoice(move, .034f, .30f, 278, 171, .24f, .48f, .77f, .029f);
        enemyMoveSounds[16] = CreateSound("Serpent Hiss", move);

        move = SoundBuffer(.43f);
        AddVoice(move, .010f, .386f, 129, 361, .30f, 1.28f, .92f, .052f);
        for (int scrape = 0; scrape < 5; scrape++)
            AddNoise(move, .027f + scrape * .058f, .073f, .41f, .52f, .14f);
        enemyMoveSounds[17] = CreateSound("Shell Spin", move);

        move = SoundBuffer(.23f);
        AddVoice(move, 0, .19f, 1012, 374, .31f, .37f, .57f);
        AddVoice(move, .032f, .158f, 802, 350, .12f, .17f, .38f);
        enemyMoveSounds[18] = CreateSound("First Echo", move);
        move = SoundBuffer(.27f);
        AddVoice(move, 0, .23f, 839, 292, .34f, .48f, .68f);
        AddVoice(move, .048f, .18f, 614, 251, .16f, .20f, .53f);
        enemyFollowupSounds[18] = CreateSound("Second Echo", move);

        move = SoundBuffer(.31f);
        AddVoice(move, 0, .10f, 364, 85, .37f, .91f, .40f);
        AddVoice(move, .061f, .124f, 112, 278, .22f, .46f, .58f);
        AddVoice(move, .129f, .15f, 186, 329, .14f, .34f, .58f);
        AddNoise(move, .018f, .22f, .53f, .45f, .068f);
        enemyMoveSounds[19] = CreateSound("Ink Spill", move);

        move = SoundBuffer(.22f);
        AddNoise(move, 0, .16f, .60f, .28f, .036f, .019f);
        AddVoice(move, 0, .18f, 181, 57, .29f, .65f, .57f);
        enemyMoveSounds[20] = CreateSound("Dive", move);
        move = SoundBuffer(.32f);
        AddNoise(move, 0, .28f, .79f, .62f, .10f, .029f);
        AddVoice(move, .009f, .228f, 307, 92, .37f, .58f, .56f);
        enemyFollowupSounds[20] = CreateSound("Shark Breach", move);

        move = SoundBuffer(.38f);
        AddResonance(move, 0, .35f, 488, .29f);
        AddResonance(move, .063f, .29f, 731, .22f);
        AddResonance(move, .125f, .22f, 974, .16f);
        AddNoise(move, .026f, .28f, .32f, .40f, .071f, .064f);
        enemyMoveSounds[21] = CreateSound("Orbiting Embers", move);

        move = SoundBuffer(.36f);
        AddVoice(move, 0, .332f, 203, 441, .34f, 2.48f, .91f, .022f);
        AddVoice(move, .012f, .311f, 417, 865, .18f, 1.58f, .80f, .027f);
        AddNoise(move, .013f, .196f, .37f, .63f, .23f);
        enemyMoveSounds[22] = CreateSound("Drill Bore", move);

        move = SoundBuffer(.35f);
        AddVoice(move, 0, .329f, 69, 246, .30f, .86f, .95f, .064f);
        AddVoice(move, .035f, .28f, 324, 240, .20f, 1.18f, .79f, .047f);
        enemyMoveSounds[23] = CreateSound("Magnetic Draw", move);
        move = SoundBuffer(.22f);
        AddNoise(move, 0, .041f, .57f, .63f, .15f);
        AddResonance(move, .004f, .19f, 380, .33f);
        AddResonance(move, .007f, .15f, 1278, .20f);
        enemyFollowupSounds[23] = CreateSound("Magnetic Snap", move);

        move = SoundBuffer(.32f);
        AddVoice(move, 0, .29f, 577, 268, .32f, 1.04f, .65f);
        AddNoise(move, 0, .12f, .39f, .61f, .16f);
        enemyMoveSounds[24] = CreateSound("Spinning Top", move);
        move = SoundBuffer(.18f);
        AddVoice(move, 0, .146f, 277, 693, .32f, .89f, .56f);
        AddResonance(move, 0, .115f, 855, .18f);
        AddNoise(move, 0, .046f, .54f, .53f, .16f);
        enemyFollowupSounds[24] = CreateSound("Top Bounce", move);

        move = SoundBuffer(.21f);
        for (int thorn = 0; thorn < 4; thorn++)
        {
            AddNoise(move, thorn * .012f, .075f, .32f, .63f, .21f);
            AddResonance(move, thorn * .012f, .11f, 569 + thorn * 234, .19f);
        }
        enemyMoveSounds[25] = CreateSound("Thorn Burst", move);

        move = SoundBuffer(.30f);
        AddVoice(move, 0, .13f, 742, 1353, .28f, .21f, .49f);
        AddResonance(move, .016f, .246f, 1524, .18f);
        AddResonance(move, .032f, .22f, 990, .16f);
        AddNoise(move, .028f, .14f, .37f, .71f, .27f);
        enemyMoveSounds[26] = CreateSound("Horn Lance", move);

        move = SoundBuffer(.22f);
        AddVoice(move, 0, .198f, 413, 116, .28f, .06f, .70f, .037f);
        AddNoise(move, .032f, .158f, .47f, .38f, .098f, .028f);
        enemyMoveSounds[27] = CreateSound("Vanish", move);
        move = SoundBuffer(.26f);
        AddVoice(move, 0, .225f, 109, 481, .37f, .71f, .47f);
        AddVoice(move, .022f, .19f, 183, 539, .16f, .39f, .45f);
        AddNoise(move, 0, .085f, .39f, .61f, .17f);
        enemyFollowupSounds[27] = CreateSound("Ghost Return", move);

        move = SoundBuffer(.26f);
        AddVoice(move, 0, .228f, 119, 466, .37f, .91f, .81f, .023f);
        AddVoice(move, .047f, .174f, 283, 603, .13f, .65f, .46f);
        enemyMoveSounds[28] = CreateSound("Slime Launch", move);
        move = SoundBuffer(.29f);
        AddVoice(move, 0, .218f, 201, 45, .45f, 1.01f, .52f);
        AddNoise(move, 0, .104f, .68f, .48f, .071f);
        AddVoice(move, .065f, .182f, 314, 170, .19f, .78f, .53f);
        enemyFollowupSounds[28] = CreateSound("Slime Landing", move);

        move = SoundBuffer(.49f);
        AddVoice(move, 0, .45f, 86, 245, .32f, .33f, .98f, .067f);
        for (int gust = 0; gust < 4; gust++)
            AddNoise(move, gust * .068f, .213f, .47f, .37f, .075f, .058f);
        enemyMoveSounds[29] = CreateSound("Vortex", move);

        move = SoundBuffer(.22f);
        AddNoise(move, 0, .027f, .53f, .64f, .22f);
        AddResonance(move, .002f, .175f, 1103, .33f);
        AddResonance(move, .003f, .13f, 1717, .21f);
        enemyMoveSounds[30] = CreateSound("Long Hand", move);
        move = SoundBuffer(.24f);
        AddNoise(move, 0, .036f, .56f, .57f, .15f);
        AddResonance(move, .002f, .204f, 547, .36f);
        AddResonance(move, .006f, .165f, 1117, .23f);
        enemyFollowupSounds[30] = CreateSound("Short Hand", move);
    }

    private static float[] SoundBuffer(float seconds) => new float[Mathf.RoundToInt(seconds * SoundRate)];

    private static void AddVoice(float[] samples, float start, float duration, float from, float to,
                                 float gain, float modulation,
                                 float sustain) => AddVoice(samples, start, duration, from, to, gain,
                                                            modulation, sustain, .006f);

    private static void AddVoice(float[] samples, float start, float duration, float from, float to,
                                 float gain, float modulation, float sustain, float attackSeconds)
    {
        int offset = Mathf.RoundToInt(start * SoundRate);
        int count = Mathf.Min(Mathf.RoundToInt(duration * SoundRate), samples.Length - offset);
        float phase = 0;
        for (int index = 0; index < count; index++)
        {
            float time = (float)index / SoundRate;
            float position = (float)index / count;
            float frequency = Mathf.Lerp(from, to, position * (2 - position));
            phase += frequency * (2 * Mathf.PI / SoundRate);
            float color = modulation * Mathf.Exp(-time * 24);
            float voice = Mathf.Sin(phase + color * Mathf.Sin(phase * 2.03f));
            float attack = Mathf.SmoothStep(0, 1, time / attackSeconds);
            float decay = Mathf.Exp(-position / sustain) * (1 - position);
            samples[offset + index] += voice * gain * attack * decay;
        }
    }

    private static void AddResonance(float[] samples, float start, float duration, float frequency,
                                     float gain)
    {
        int offset = Mathf.RoundToInt(start * SoundRate);
        int count = Mathf.Min(Mathf.RoundToInt(duration * SoundRate), samples.Length - offset);
        float phaseStep = frequency * (2 * Mathf.PI / SoundRate);
        float damping = Mathf.Exp(-4f / count);
        float amplitude = gain;
        for (int index = 0; index < count; index++)
        {
            float attack = Mathf.SmoothStep(0, 1, index / (SoundRate * .0018f));
            float fade = 1 - (float)index / count;
            samples[offset + index] += Mathf.Sin(index * phaseStep) * amplitude * attack * fade;
            amplitude *= damping;
        }
    }

    private static void AddNoise(float[] samples, float start, float duration, float gain, float fastRate,
                                 float slowRate) => AddNoise(samples, start, duration, gain, fastRate,
                                                             slowRate, .005f);

    private static void AddNoise(float[] samples, float start, float duration, float gain, float fastRate,
                                 float slowRate, float attackSeconds)
    {
        int offset = Mathf.RoundToInt(start * SoundRate);
        int count = Mathf.Min(Mathf.RoundToInt(duration * SoundRate), samples.Length - offset);
        var random = new System.Random(1379 + offset);
        float fast = 0;
        float slow = 0;
        for (int index = 0; index < count; index++)
        {
            float noise = (float)random.NextDouble() * 2 - 1;
            fast += (noise - fast) * fastRate;
            slow += (noise - slow) * slowRate;
            float remaining = 1 - (float)index / count;
            float onset = Mathf.SmoothStep(0, 1, index / (SoundRate * attackSeconds));
            samples[offset + index] += (fast - slow) * gain * onset * remaining * remaining;
        }
    }

    private (AudioClip Left, AudioClip Right)
        CreateBattleSound(string name, float[] samples, float reflections) =>
            (CreateSpatialSound(name + " Left", samples, -.17f, reflections),
             CreateSpatialSound(name + " Right", samples, .17f, reflections));

    private AudioClip CreateSpatialSound(string name, float[] samples, float pan, float reflections)
    {
        var stereo = new float[samples.Length * 2];
        var damped = new float[samples.Length];
        int leftWall = Mathf.RoundToInt(.013f * SoundRate);
        int rightWall = Mathf.RoundToInt(.018f * SoundRate);
        int floor = Mathf.RoundToInt(.031f * SoundRate);
        int backWall = Mathf.RoundToInt(.046f * SoundRate);
        int fadeLength = Mathf.RoundToInt(.024f * SoundRate);
        float reflected = 0;
        // 反射を減衰させて、床と両側の壁で帰ってくる時刻をずらす。
        for (int i = 0; i < samples.Length; i++)
        {
            reflected += (samples[i] - reflected) * .12f;
            damped[i] = reflected;
            float fade = Mathf.Min(1, (float)(samples.Length - i - 1) / fadeLength);
            float floorReflection = damped[Mathf.Max(0, i - floor)] * .27f;
            float leftReflection =
                damped[Mathf.Max(0, i - leftWall)] * .53f + damped[Mathf.Max(0, i - backWall)] * .20f;
            float rightReflection = damped[Mathf.Max(0, i - rightWall)] * .53f +
                                    damped[Mathf.Max(0, i - backWall - leftWall)] * .20f;
            stereo[i * 2] =
                (samples[i] * (.86f - pan) + (leftReflection * (1 + pan) + floorReflection) * reflections) *
                fade;
            stereo[i * 2 + 1] =
                (samples[i] * (.86f + pan) + (rightReflection * (1 - pan) + floorReflection) * reflections) *
                fade;
        }
        return CreateSound(name, stereo, 2);
    }

    private AudioClip CreateSound(string name, float[] samples) => CreateSound(name, samples, 1);

    private AudioClip CreateSound(string name, float[] samples, int channels)
    {
        float peak = 0;
        foreach (float sample in samples)
            peak = Mathf.Max(peak, Mathf.Abs(sample));

        // 操作音や勝敗音が余韻に重なる分の音量を残す。
        if (peak > .46f)
        {
            float gain = .46f / peak;
            for (int i = 0; i < samples.Length; i++)
                samples[i] *= gain;
        }
        var clip = AudioClip.Create(name, samples.Length / channels, channels, SoundRate, false);
        generatedSounds.Add(clip);
        clip.SetData(samples, 0);
        return clip;
    }

    private void DestroySounds()
    {
        StopEnemyMoveSound();
        foreach (AudioClip clip in generatedSounds)
            Destroy(clip);
        generatedSounds.Clear();
    }
}
}
