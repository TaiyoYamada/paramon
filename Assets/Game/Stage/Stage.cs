using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon
{
public sealed partial class Stage : MonoBehaviour
{
    static Stage instance;
    Camera lens;
    Light sun;
    Landscape landscape;
    readonly ActorModel[] actors = new ActorModel[2];
    readonly string[] poses = { "idle", "idle" };
    readonly float[] posesSince = new float[2];
    readonly Vector3[] targets = new Vector3[2];
    readonly Quaternion[] directions = new Quaternion[2];
    readonly float[] lastImpact = { -10, -10 };
    readonly int[] elements = { 0, 1 };
    readonly HashSet<int> matchedProjectiles = new HashSet<int>();
    bool selection;
    bool showcase;
    bool meeting;
    bool dress;
    int inspectedSlot = -1;
    bool replay;
    public static bool DecisionPanel { get; set; }
    float panelProgress;
    float? battleClock;
    float ActionTime =>
        battleClock.HasValue ? battleClock.Value + (finished ? Time.time - started : 0) : Time.time;
    bool celebration;
    float awardLead;
    Vector3 awardOrigin;
    Quaternion awardRotation;
    public static bool CompareResults { get; set; }
    float comparisonAmount;
    int outcome;
    GameObject ribbons;
    Material foil;
    BattleFrame frame;
    BattleFrame nextFrame;
    int enemySide = 1;
    float enemyRelease = -10;
    float frameStarted;
    float frameDuration;
    int preview = -1;
    float setting;
    const float HeroFacing = 151;
    float turn;
    BattleSettings demonstration;
    float started;
    bool finished;
    int winner;
    readonly Vector3[] nextPositions = new Vector3[2];
    readonly Quaternion[] nextDirections = new Quaternion[2];
    float motionDuration;
    float orbitStart, orbitEnd;
    Vector3 marginsStart, marginsEnd;
    readonly Vector3[] bodyOffset = new Vector3[2];
    float lineUp;
    float reacted = -10;
    int outfitReactionSlot = -1;
    bool homeEncouragement;
    float ReactionClock => Capture.MotionTime >= 0 ? Capture.MotionTime : Time.time;
    bool cameraReady;
    float atmosphere;

    public static void Show(int leftModel, int rightModel, int[] outfit, int[] otherOutfit = null,
                            int arena = 0, bool selection = false, bool dress = false, bool replay = false,
                            bool home = false, bool showcase = false)
    {
        if (!instance)
            instance = new GameObject("Field").AddComponent<Stage>();
        instance.gameObject.SetActive(true);
        instance.landscape.Select(arena, home || dress);
        instance.LightStage(home || dress, arena);
        if (home || selection || (dress && !instance.dress) || showcase != instance.showcase)
            instance.cameraReady = false;
        if (!dress)
            instance.inspectedSlot = -1;
        instance.selection = selection;
        instance.showcase = showcase;
        instance.meeting = false;
        instance.dress = dress;
        instance.replay = replay;
        DecisionPanel = false;
        instance.panelProgress = 0;
        instance.battleClock = null;
        instance.lineUp = 1;
        instance.celebration = false;
        if (replay)
            instance.cameraReady = false;
        if (instance.ribbons)
            instance.ribbons.SetActive(false);
        instance.preview = -1;
        instance.drawnPreview = -1;
        instance.previewReadout = "";
        instance.frame = null;
        instance.nextFrame = null;
        instance.enemyRelease = -10;
        instance.finished = false;
        instance.started = Time.time;
        if (!dress)
            instance.turn = 0;
        instance.reacted = -10;
        instance.outfitReactionSlot = -1;
        instance.homeEncouragement = false;
        instance.Spawn(0, leftModel, outfit);
        instance.Spawn(1, rightModel, otherOutfit ?? new int[6]);
        instance.lens.rect = new Rect(0, 0, 1, 1);
    }

    public static void Meet(int[] mine, int[] other)
    {
        Show(0, other == null ? -1 : 0, mine, other, home: true);
        instance.meeting = true;
    }

    public static void Celebrate(int[] outfit, int outcome, int arena, bool compare)
    {
        float lead = instance && instance.finished && outcome > 0 ? Time.time - instance.started : 0;
        Show(0, -1, outfit, arena: arena);
        var stage = instance;
        stage.awardLead = lead;
        if (lead <= 0)
        {
            stage.awardOrigin = Vector3.zero;
            stage.awardRotation = Quaternion.identity;
        }
        stage.celebration = true;
        CompareResults = compare;
        stage.comparisonAmount = compare ? 1 : 0;
        stage.outcome = outcome;
        stage.cameraReady = false;
        if (outcome <= 0)
            return;
        if (!stage.ribbons)
            stage.MakeConfetti();
        stage.ribbons.transform.SetPositionAndRotation(stage.awardOrigin, stage.awardRotation);
        stage.ribbons.SetActive(true);
    }
    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.antiAliasing = Application.isMobilePlatform ? 2 : 4;
        lens = new GameObject("Field camera").AddComponent<Camera>();
        lens.tag = "MainCamera";
        lens.gameObject.AddComponent<AudioListener>();
        lens.nearClipPlane = .07f;
        lens.farClipPlane = 95;
        lens.clearFlags = CameraClearFlags.Skybox;
        landscape = new Landscape(transform);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        sun = new GameObject("Late afternoon").AddComponent<Light>();
        sun.transform.SetParent(transform, false);
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .04f;
        sun.shadowNormalBias = .2f;
        QualitySettings.shadowDistance = 21;
    }

    void LightStage(bool indoor, int arena)
    {
        bool orbit = !indoor && arena == 1;
        bool falls = !indoor && arena == 2;
        RenderSettings.ambientSkyColor = orbit ? new Color(.54f, .51f, .86f) : new Color(.56f, .68f, .86f);
        RenderSettings.ambientEquatorColor = orbit   ? new Color(.44f, .44f, .66f)
                                             : falls ? new Color(.28f, .45f, .48f)
                                                     : new Color(.38f, .42f, .51f);
        RenderSettings.ambientGroundColor = orbit   ? new Color(.31f, .25f, .42f)
                                            : falls ? new Color(.19f, .29f, .32f)
                                                    : new Color(.31f, .24f, .21f);
        sun.color = falls ? new Color(1, .98f, .94f) : new Color(1, .86f, .71f);
        sun.intensity = indoor ? 1.06f : 1.15f;
        sun.transform.rotation = indoor ? Quaternion.Euler(38, 37, 0) : Quaternion.Euler(43, 26, 0);
        // 外周の光は機体の材質で合成し、端末の追加ライト数に左右されないようにする。
        Color rim = indoor  ? new Color(.59f, .84f, 1)
                    : orbit ? new Color(.69f, .49f, 1)
                    : falls ? new Color(.37f, 1, .89f)
                            : new Color(.66f, .83f, 1);
        Shader.SetGlobalColor("_ParamonRim", rim);
    }

    void Spawn(int side, int model, int[] outfit)
    {
        var rotation = Quaternion.Euler(0, 160 + turn, 0);
        if (dress && actors[side])
            rotation = actors[side].transform.rotation;
        if (actors[side])
            Destroy(actors[side].gameObject);
        actors[side] = model < 0 ? null : ActorModel.Create(transform, model, outfit);
        if (actors[side])
            actors[side].transform.rotation =
                showcase ? Quaternion.Euler(0, actors[side].InspectionYaw, 0) : rotation;
        poses[side] = "idle";
        posesSince[side] = ActionTime;
        lastImpact[side] = -10;
        bodyOffset[side] = Vector3.zero;
    }

    public static void Hide()
    {
        if (!instance)
            return;
        instance.lens.rect = new Rect(0, 0, 1, 1);
        instance.lens.transform.rotation = Quaternion.identity;
        instance.lens.fieldOfView = 30;
        instance.cameraReady = false;
        Shader.SetGlobalFloat("_ParamonIgnition", 0);
        instance.gameObject.SetActive(false);
    }

    public static bool Inspecting => instance.inspectedSlot >= 0;

    public static void InspectOutfit(int slot) => instance.inspectedSlot = slot;

    public static void FaceOutfit(int slot)
    {
        instance.turn = (slot == 5 ? 0 : 180) - HeroFacing;
        if (Inspecting)
            InspectOutfit(slot);
    }

    public static void Turn(float degrees) => instance.turn += degrees;

    internal static int RaisedFeet => instance.actors[0].RaisedFeet | (instance.actors[1].RaisedFeet << 4);

    public static bool React(int slot = -1)
    {
        var stage = instance;
        if (!stage.dress && stage.ReactionClock - stage.reacted < 1.05f)
            return false;
        stage.reacted = stage.ReactionClock;
        stage.outfitReactionSlot = slot;
        stage.homeEncouragement = !stage.homeEncouragement;
        return true;
    }

    public static void Preview(int index, BattleSettings settings, bool replay = false)
    {
        instance.demonstration = settings;
        instance.elements[0] = (int)settings.PlayerElement();
        float value = settings.GetValue(index);
        if (!replay && instance.preview == index && instance.setting == value)
            return;
        if (instance.preview < 0)
            instance.cameraReady = false;
        instance.preview = index;
        instance.setting = value;
        instance.started = Time.time;
    }

    public static void Display(IReadOnlyList<BattleFrame> frames, int index, bool localSecond, float clock,
                               bool seek)
    {
        var stage = instance;
        var current = frames[index];
        if (!seek && stage.frame == current)
        {
            stage.battleClock = clock;
            return;
        }

        int first = index;
        var previous = first > 0 ? frames[first - 1] : null;
        bool restore = seek || stage.frame != previous;
        if (restore)
        {
            // 発芽と跳躍の途中でも、技を放った刻みを復元する。
            while (first > 0 && clock - frames[first - 1].Time < EnemyReleaseMemory)
                first--;
            // 最初に表示する命中や弾にも、一つ前のフレームを渡して進行方向を復元する。
            stage.frame = first > 0 ? frames[first - 1] : null;
            stage.lastImpact[0] = -10;
            stage.lastImpact[1] = -10;
            stage.enemyRelease = -10;
        }

        for (int i = first; i <= index; i++)
        {
            stage.battleClock = frames[i].Time;
            Play(frames[i], localSecond);
        }

        if (restore)
        {
            stage.posesSince[localSecond ? 1 : 0] = ActionStarted(frames, index, true);
            stage.posesSince[localSecond ? 0 : 1] = ActionStarted(frames, index, false);
        }
        int nextIndex = Mathf.Min(index + 1, frames.Count - 1);
        var next = frames[nextIndex];
        int playerSide = localSecond ? 1 : 0;
        int enemySide = 1 - playerSide;
        stage.enemySide = enemySide;
        stage.nextFrame = next;
        stage.nextPositions[playerSide] = new Vector3(next.PlayerX, 0, next.PlayerZ);
        stage.nextPositions[enemySide] = new Vector3(next.EnemyX, 0, next.EnemyZ);
        stage.nextDirections[playerSide] = Quaternion.Euler(0, next.PlayerFacing, 0);
        stage.nextDirections[enemySide] = Quaternion.Euler(0, next.EnemyFacing, 0);
        stage.motionDuration = nextIndex == index ? stage.frameDuration : next.Time - current.Time;
        stage.orbitStart = ViewHeading(frames, index, localSecond);
        stage.orbitEnd = ViewHeading(frames, nextIndex, localSecond);
        stage.marginsStart = LandingMargins(frames, index, stage.orbitStart);
        stage.marginsEnd = LandingMargins(frames, nextIndex, stage.orbitEnd);
        stage.battleClock = clock;
    }

    // 突進で前後が入れ替わる時の半回転を、接触の前後に分ける。
    // シークでも同じ角度になるよう、記録上の時刻だけから求める。
    static float ViewHeading(IReadOnlyList<BattleFrame> frames, int index, bool localSecond)
    {
        const int span = 4;
        float heading = 0, unwrapped = 0;
        for (int offset = -span; offset <= span; offset++)
        {
            var moment = frames[Mathf.Clamp(index + offset, 0, frames.Count - 1)];
            float target =
                Mathf.Atan2(moment.PlayerZ - moment.EnemyZ, moment.EnemyX - moment.PlayerX) * Mathf.Rad2Deg;
            unwrapped += Mathf.DeltaAngle(unwrapped, target);
            heading += unwrapped * (span + 1 - Mathf.Abs(offset));
        }
        return heading / ((span + 1) * (span + 1)) + (localSecond ? 180 : 0) +
               Mathf.Sin(frames[index].Time * .75f) * 19;
    }

    // 左右は回避後も動かない着弾点のための余白。奥行きはジャンプと波紋の前後にカメラを引く量。
    static Vector3 LandingMargins(IReadOnlyList<BattleFrame> frames, int index, float orbit)
    {
        var current = frames[index];
        var across = Quaternion.Euler(0, orbit, 0) * Vector3.right;
        var a = FieldPoint(current.PlayerX, current.PlayerZ);
        var b = FieldPoint(current.EnemyX, current.EnemyZ);
        float limit = Mathf.Abs(Vector3.Dot(a - b, across)) * .5f + 1.33f;
        Vector3 extra = Vector3.zero;
        for (int i = Mathf.Max(0, index - 5); i <= Mathf.Min(frames.Count - 1, index + 5); i++)
        {
            float weight = Mathf.SmoothStep(1, 0, Mathf.Abs(index - i) / 6f);
            extra.z = Mathf.Max(extra.z, frames[i].EnemyHeight * 1.74f * weight);
            var attacks = frames[i].EnemyAttacks;
            for (int j = 0; j < (attacks?.Count ?? 0); j++)
            {
                var attack = attacks[j];
                if (attack.ModelIndex == 12)
                {
                    extra.y = Mathf.Max(extra.y, 1.36f * weight);
                    extra.z = Mathf.Max(extra.z, 2.13f * weight);
                }
                if (attack.ModelIndex != 14)
                    continue;
                Vector3 point = FieldPoint(attack.X, attack.Z) - (a + b) * .5f;
                float offset = Vector3.Dot(point, across);
                float near = Mathf.Max(0, Vector3.Dot(point, Vector3.Cross(Vector3.up, across)));
                float edge = Mathf.Abs(offset) + attack.Radius + .38f + near * .54f;
                float excess = (edge - limit) * Mathf.SmoothStep(1, 0, Mathf.Abs(index - i) * .25f);
                if (offset < 0)
                    extra.x = Mathf.Max(extra.x, excess);
                else
                    extra.y = Mathf.Max(extra.y, excess);
            }
        }
        return extra;
    }

    static float ActionStarted(IReadOnlyList<BattleFrame> frames, int index, bool playerOwned)
    {
        while (index > 0 && !ActionBegan(frames[index - 1], frames[index], playerOwned))
            index--;
        return frames[index].Time;
    }

    static bool ActionBegan(BattleFrame previous, BattleFrame current, bool playerOwned)
    {
        var action = playerOwned ? current.PlayerAction : current.EnemyAction;
        var previousAction = playerOwned ? previous.PlayerAction : previous.EnemyAction;
        if (action != previousAction)
            return true;
        if (action != BattleAction.Attack && action != BattleAction.Melee)
            return false;
        return playerOwned ? current.Ammo < previous.Ammo : current.EnemyAmmo < previous.EnemyAmmo;
    }

    static void Play(BattleFrame current, bool localSecond)
    {
        var stage = instance;
        if (stage.frame == current)
            return;
        bool first = stage.frame == null;
        if (!first && current.EnemyAmmo < stage.frame.EnemyAmmo &&
            stage.frame.EnemyAction == BattleAction.Ability)
            stage.enemyRelease = current.Time;
        stage.MatchProjectiles(current);
        stage.Sync(current, localSecond ? 1 : 0, current.PlayerX, current.PlayerZ, current.PlayerFacing,
                   current.PlayerAction, current.PlayerHit, current.PlayerElement, first, playerOwned: true,
                   restart: !first && ActionBegan(stage.frame, current, true));
        stage.Sync(current, localSecond ? 0 : 1, current.EnemyX, current.EnemyZ, current.EnemyFacing,
                   current.EnemyAction, current.EnemyHit, current.EnemyElement, first, playerOwned: false,
                   restart: !first && ActionBegan(stage.frame, current, false));
        stage.frame = current;
    }

    void MatchProjectiles(BattleFrame current)
    {
        frameStarted = ActionTime;
        frameDuration = frame == null ? .1f : Mathf.Max(.1f, current.Time - frame.Time);
        matchedProjectiles.Clear();
        foreach (var projectile in current.Projectiles)
        {
            if (frame == null)
                continue;
            for (int i = 0; i < frame.Projectiles.Count; i++)
            {
                var previous = frame.Projectiles[i];
                // From は前の刻みの位置をそのまま保存した値。近い別の弾にはつながない。
                if (!matchedProjectiles.Contains(i) && projectile.PlayerOwned == previous.PlayerOwned &&
                    projectile.FromX == previous.X && projectile.FromZ == previous.Z)
                {
                    matchedProjectiles.Add(i);
                    break;
                }
            }
        }
    }

    void Sync(BattleFrame current, int side, float x, float z, float bearing, BattleAction action, bool hit,
              BattleElement element, bool first, bool playerOwned, bool restart)
    {
        targets[side] = new Vector3(x, 0, z);
        directions[side] = Quaternion.Euler(0, bearing, 0);
        elements[side] = (int)element;
        var previousPosition = first         ? targets[side]
                               : playerOwned ? new Vector3(frame.PlayerX, 0, frame.PlayerZ)
                                             : new Vector3(frame.EnemyX, 0, frame.EnemyZ);
        dodgeMotion[side] = targets[side] - previousPosition;
        if (hit)
            RecordImpact(current, side, action == BattleAction.Guard, playerOwned);
        SetPose(side, ActionPose(action), restart);
    }

    static string ActionPose(BattleAction action) => action switch { BattleAction.Attack => "attack",
                                                                     BattleAction.Charge => "charge",
                                                                     BattleAction.Guard => "guard",
                                                                     BattleAction.Dodge => "dodge",
                                                                     BattleAction.Heal => "heal",
                                                                     BattleAction.Refill => "refill",
                                                                     BattleAction.Wait => "wait",
                                                                     BattleAction.Move => "run",
                                                                     BattleAction.Melee => "melee",
                                                                     BattleAction.Ability => "ability",
                                                                     _ => "idle" };

    public static void LineUp(float progress)
    {
        instance.lineUp = progress;
    }

    public static void Finish(int winningSide)
    {
        instance.lineUp = 1;
        instance.finished = true;
        instance.started = Time.time;
        instance.winner = winningSide;
        for (int side = 0; side < 2; side++)
            instance.SetPose(side, winningSide < 0       ? "idle"
                                   : side != winningSide ? "lose"
                                   : side == 0           ? "award"
                                                         : "win");
    }

    void SetPose(int side, string action, bool restart = false)
    {
        if (!restart && poses[side] == action)
            return;
        poses[side] = action;
        posesSince[side] = ActionTime;
    }

    // 1200×850の操作領域と同じ単位で、上下の余白を含む画面の高さを求める。
    static float ViewHeight
    {
        get {
            Rect safe = Screen.safeArea;
            return Screen.height / Mathf.Min(safe.width / 1200, safe.height / 850);
        }
    }

    void Aim(Vector3 position, Vector3 focus, float fieldOfView, float speed = 8)
    {
        float blend = cameraReady && frame == null ? 1 - Mathf.Exp(-Time.deltaTime * speed) : 1;
        lens.transform.position = Vector3.Lerp(lens.transform.position, position, blend);
        var direction = Quaternion.LookRotation(focus - position);
        lens.transform.rotation = Quaternion.Slerp(lens.transform.rotation, direction, blend);
        lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, fieldOfView, blend);
        cameraReady = true;
    }

    void MakeConfetti()
    {
        ribbons = new GameObject("Paper confetti");
        ribbons.transform.SetParent(transform, false);
        const int strips = 96;
        const int folds = 6;
        const int stride = (folds + 1) * 2;
        var stripsMesh = new Mesh { name = "Confetti" };
        var vertices = new Vector3[strips * stride];
        var paper = new Color32[vertices.Length];
        var shades = new[] { new Color32(255, 189, 33, 255), new Color32(255, 116, 31, 255),
                             new Color32(64, 216, 202, 255), new Color32(255, 225, 131, 255),
                             new Color32(255, 95, 61, 255) };
        var triangles = new int[strips * folds * 6];
        int index = 0;
        for (int i = 0; i < strips; i++)
        {
            // z に紙ごとの番号を渡す。曲げと飛び方はシェーダーで時刻から求める。
            for (int segment = 0; segment <= folds; segment++)
            {
                int start = i * stride + 2 * segment;
                float along = 2f * segment / folds - 1;
                vertices[start] = new Vector3(-1, along, i);
                vertices[start + 1] = new Vector3(1, along, i);
                paper[start] = paper[start + 1] = shades[i % shades.Length];
                if (segment == folds)
                    continue;
                triangles[index++] = start;
                triangles[index++] = start + 1;
                triangles[index++] = start + 2;
                triangles[index++] = start + 2;
                triangles[index++] = start + 1;
                triangles[index++] = start + 3;
            }
        }

        stripsMesh.vertices = vertices;
        stripsMesh.colors32 = paper;
        stripsMesh.triangles = triangles;
        stripsMesh.bounds = new Bounds(Vector3.up * 2, new Vector3(9, 6, 6));
        stripsMesh.UploadMeshData(true);
        ribbons.AddComponent<MeshFilter>().sharedMesh = stripsMesh;
        var renderer = ribbons.AddComponent<MeshRenderer>();
        foil = new Material(Resources.Load<Shader>("Wild"));
        renderer.sharedMaterial = foil;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    (Vector3 Eye, Vector3 Focus) AwardView(float age, float comparison)
    {
        float distance = Mathf.Lerp(5.97f, 5.78f, Mathf.SmoothStep(0, 1, age / .9f));
        distance += 1.94f * comparison;
        float center = .54f * distance * Mathf.Tan(16 * Mathf.Deg2Rad) * lens.aspect;
        return (awardOrigin + awardRotation * new Vector3(center, 1.34f, -distance),
                awardOrigin + awardRotation * new Vector3(center, .97f - .56f * comparison, 0));
    }

    void PresentResult(float age)
    {
        comparisonAmount = Mathf.MoveTowards(comparisonAmount, CompareResults ? 1 : 0, Time.deltaTime / .27f);
        var view = AwardView(age, Mathf.SmoothStep(0, 1, comparisonAmount));
        actors[0].transform.SetPositionAndRotation(awardOrigin, awardRotation * Quaternion.Euler(0, 168, 0));
        Aim(view.Eye, view.Focus, 32);
        if (outcome <= 0)
            return;
        if (ribbons.activeSelf)
        {
            foil.SetFloat("_WindTime", age);
            if (age > 4.4f)
                ribbons.SetActive(false);
        }
    }

    void LateUpdate()
    {
        pulseA = pulseB = Vector4.zero;
        lightA = lightB = Vector4.zero;
        effectVertices.Clear();
        effectColors.Clear();
        effectProfiles.Clear();
        effectTriangles.Clear();
        float age = Time.time - started;
        bool home = !actors[1] && !dress && !celebration && !meeting && !showcase;
        if ((home || preview >= 0) && Capture.MotionTime >= 0)
            age = Capture.MotionTime;
        if (Capture.Still && (home || celebration))
            age = home ? 1.18f : 1.1f;
        Shader.SetGlobalFloat("_ParamonIgnition", home ? Mathf.Clamp01(1 - age / .8f) : 0);
        atmosphere = Mathf.MoveTowards(atmosphere, home || celebration || meeting || showcase ? 1 : 0,
                                       Time.deltaTime * 3);
        float sceneTime = selection && Capture.MotionTime >= 0 ? Capture.MotionTime : ActionTime;
        Shader.SetGlobalFloat("_ParamonClothTime", home ? ActorModel.HomeClothTime(age) : sceneTime);
        landscape.Atmosphere(frame == null ? atmosphere : 0, sceneTime);
        float motion = 0;
        if (celebration)
            PresentResult(age);
        else if (meeting)
        {
            // 足元の名札と機体が同じ中心になるように、端末の縦横比を吸収する。
            float distance = ViewHeight / (2 * 153 * Mathf.Tan(16 * Mathf.Deg2Rad));
            actors[0].transform.SetPositionAndRotation(Vector3.left * (285f / 153),
                                                       Quaternion.Euler(0, 138, 0));
            if (actors[1])
                actors[1].transform.SetPositionAndRotation(Vector3.right * (285f / 153),
                                                           Quaternion.Euler(0, 222, 0));
            Aim(new Vector3(0, 1.18f, -distance), new Vector3(0, .76f, 0), 32);
        }
        else if (preview >= 0)
            Demonstrate(age);
        else if (frame != null)
        {
            motion = Mathf.Clamp01((ActionTime - frameStarted) / motionDuration);
            Follow(age, motion);
        }
        else if (selection)
        {
            // 広角だと手前の拳や鼻先が大きく写るため、選択画面の名札と一覧の間に引いて収める。
            float distance = ViewHeight / (2 * 115 * Mathf.Tan(18 * Mathf.Deg2Rad));
            actors[0].transform.SetPositionAndRotation(Vector3.left * 1.45f, Quaternion.Euler(0, 133, 0));
            float offset = 1.15f + .35f * actors[1].DisplayOffset;
            actors[1].transform.SetPositionAndRotation(Vector3.right * offset,
                                                       Quaternion.Euler(0, actors[1].DisplayYaw, 0));
            Aim(new Vector3(2.10f, 1.50f, -distance), new Vector3(2.10f, .19f, 0), 36);
        }
        else if (actors[1])
        {
            actors[0].transform.SetPositionAndRotation(Vector3.left * 1.29f, Quaternion.Euler(0, 133, 0));
            actors[1].transform.SetPositionAndRotation(Vector3.right * .58f, Quaternion.Euler(0, 227, 0));
            Aim(new Vector3(0, 1.70f, -7.0f), new Vector3(0, 1.02f, 0), 34);
        }
        else
        {
            var facing = Quaternion.Euler(0, (showcase ? actors[0].InspectionYaw : HeroFacing) + turn, 0);
            var actor = actors[0].transform;
            actor.position = Vector3.zero;
            actor.rotation = Quaternion.Slerp(actor.rotation, facing, 1 - Mathf.Exp(-Time.deltaTime * 11));
            if (showcase)
            {
                // 翼や尾が正面に回った時にも収まるように、身長と回転半径の両方で画角を決める。
                float height = actors[0].Height;
                float clearance = actors[0].Clearance;
                float span = Mathf.Max(height * 1.68f - clearance * .56f, actors[0].GroundRadius * 1.65f);
                float angle = 2 * Mathf.Atan(span / 13.2f) * Mathf.Rad2Deg;
                Aim(new Vector3(0, 1.48f + clearance * .76f, -6.6f),
                    new Vector3(0, height * .411f + clearance * .60f, 0), angle, 14);
            }
            else if (dress)
            {
                // 画角だけで寄ると靴や帽子が端に寄るため、注視点も選んだ部位に移す。
                var (height, angle) = inspectedSlot switch { 0 or
                                                             1 => (1.58f, 17.6f),
                                                             2 => (1.01f, 18.8f),
                                                             3 => (.6f, 16.8f),
                                                             4 => (.29f, 16.5f),
                                                             5 => (1.00f, 16.5f),
                                                             _ => (1.035f, 33.6f) };
                Aim(new Vector3(0, 1.37f, -5.82f), new Vector3(0, height, 0), angle, 12);
            }
            else
                Aim(new Vector3(.024f, 1.31f, -5.82f), new Vector3(.024f, .88f, 0), 29.4f);
        }
        int hidden = frame != null && !finished && frame.EnemyHidden ? enemySide : -1;
        if (finished && winner >= 0 && Recall(actors[1 - winner].transform, age))
            hidden = 1 - winner;
        for (int side = 0; side < 2; side++)
            if (actors[side])
            {
                if (actors[side].gameObject.activeSelf == (hidden == side))
                    actors[side].gameObject.SetActive(hidden != side);
                if (hidden == side)
                    continue;
                float impact = ActionTime - lastImpact[side];
                var actor = actors[side];
                var pose = poses[side];
                float phase = ActionTime - posesSince[side];
                // 立ち姿を比べるとき、読み込み時間によって一体だけ目を閉じないようにする。
                if ((selection || showcase) && frame == null && Capture.Active)
                    phase = Capture.MotionTime < 0 ? 1.25f : Capture.MotionTime;
                if (celebration)
                    actor.Pose(outcome > 0 ? "award" : outcome < 0 ? "tryAgain" : "draw", age + awardLead);
                else if (showcase)
                    actor.Pose("inspect", phase);
                else if (meeting)
                    actor.Pose("ready", age, sideSign: side == 0 ? 1 : -1);
                else if (home)
                    actor.Pose("home", age, reactionAge: ReactionClock - reacted,
                               encourage: homeEncouragement);
                else if (dress && preview < 0 && frame == null)
                    actor.Pose("dress", age, reactionAge: ReactionClock - reacted,
                               outfitSlot: outfitReactionSlot);
                else if (lineUp < 1)
                {
                    actor.Pose("idle", lineUp);
                    continue;
                }
                else
                {
                    float jolt = finished ? 0
                                          : (1 - Mathf.Clamp01(impact / ImpactDuration)) *
                                                Mathf.Clamp01(impact / .043f);
                    float dodgeSide =
                        frame == null
                            ? -1
                            : Mathf.Sign(Vector3.Dot(directions[side] * Vector3.right, dodgeMotion[side]));
                    if (frame != null && side == enemySide &&
                        (pose == "ability" || (pose == "wait" && ActionTime - enemyRelease < .24f)))
                        PoseEnemy(actor, phase, jolt, dodgeSide);
                    else
                    {
                        bool playerOwned = side != enemySide;
                        bool strike = false;
                        float windup = 0;
                        if (!finished && frame != null && nextFrame != null && nextFrame != frame)
                        {
                            var upcoming = playerOwned ? nextFrame.PlayerAction : nextFrame.EnemyAction;
                            strike = upcoming == BattleAction.Melee;
                            if ((strike || upcoming == BattleAction.Attack) &&
                                ActionBegan(frame, nextFrame, playerOwned))
                                windup = motion;
                        }
                        actor.Pose(pose, phase, jolt, dodgeSide, windup: windup, closeStrike: strike,
                                   impactAge: impact);
                    }
                }
                DrawActionEffect(side, actor.transform, pose, phase, impact);
            }
        // 口やツノから出る光は、今のフレームの関節が動き終わってから置く。
        if (frame != null && preview < 0 && !celebration && !finished && lineUp >= 1)
        {
            DrawProjectiles();
            DrawEnemyAttacks(motion);
        }
        landscape.Shadows(lens, hidden == 0 ? actors[1] : actors[0], hidden < 0 ? actors[1] : null);
        PresentEffects();
    }

    void SeparateSilhouettes(float orbit)
    {
        var left = actors[0].transform;
        var right = actors[1].transform;
        var across = Quaternion.Euler(0, orbit, 0) * Vector3.right;
        float projected = Vector3.Dot(right.position - left.position, across);
        float grounded = frame.EnemyHidden
                             ? 0
                             : 1 - Mathf.InverseLerp(.85f, 1.95f, actors[enemySide].transform.position.y);
        // 判定や床の予告は記録の座標を使う。接触中のモデルだけを対称に押し戻す。
        float gap = actors[enemySide].ContactSpace;
        float push = grounded * Mathf.Clamp((gap - projected) * .5f, 0, .85f);
        bodyOffset[0] = -across * push;
        bodyOffset[1] = across * push;
        if (push <= 0)
            return;
        left.position += bodyOffset[0];
        right.position += bodyOffset[1];
        Vector3 facing = right.position - left.position;
        facing.y = 0;
        if (facing.sqrMagnitude < .01f)
            return;
        float turn = Mathf.SmoothStep(0, 1, push / .31f);
        left.rotation = Quaternion.Slerp(left.rotation, Quaternion.LookRotation(facing), turn);
        right.rotation = Quaternion.Slerp(right.rotation, Quaternion.LookRotation(-facing), turn);
    }

    void Follow(float age, float progress)
    {
        float blend = Mathf.Lerp(progress, Mathf.SmoothStep(0, 1, progress), .3f);
        for (int i = 0; i < 2; i++)
        {
            var body = actors[i].transform;
            body.position = Vector3.Lerp(targets[i], nextPositions[i], blend);
            body.rotation = Quaternion.Slerp(directions[i], nextDirections[i], blend);
        }
        if (!finished)
            actors[enemySide].transform.position +=
                Vector3.up *
                Mathf.Lerp(frame.EnemyHeight, nextFrame?.EnemyHeight ?? frame.EnemyHeight, progress);
        float orbit = Mathf.LerpAngle(orbitStart, orbitEnd, progress);
        SeparateSilhouettes(orbit);
        // 横から見たマグネットの腕で目を隠さない。技の向きは記録のまま。
        if (actors[enemySide].BattleYaw != 0)
            actors[enemySide].transform.Rotate(0, actors[enemySide].BattleYaw, 0);
        Vector3 a = actors[0].transform.position, b = actors[1].transform.position;
        a.y = b.y = 0;
        var margins = Vector3.Lerp(marginsStart, marginsEnd, progress);
        var across = Quaternion.Euler(0, orbit, 0) * Vector3.right;
        a -= across * margins.x;
        b += across * margins.y;
        // 上のHP欄と下の再生操作の間に、両者の足元まで収める。
        var focus = (a + b) * .5f + Vector3.up * (replay ? 1 : 1.14f);
        focus.y -= Mathf.Min(.28f, (margins.x + margins.y) * .18f);
        if (!finished)
            focus.y += actors[enemySide].transform.position.y * .32f;
        float separation = Vector3.Distance(a, b);
        float distance = Mathf.Max(7.08f + margins.x + margins.y, separation * 1.05f + 3.04f);
        const float fieldOfView = 36;
        // 横幅が狭いiPadでも、遠くから向き合うときに翼や尾とスカーフを画角に入れる。
        float radius = Mathf.Max(1.04f, Mathf.Max(actors[0].GroundRadius, actors[1].GroundRadius));
        // 判断を開くときだけ右のパネルを除いた範囲に2体を収める。
        panelProgress = Mathf.MoveTowards(panelProgress, DecisionPanel && !finished ? 1 : 0,
                                          Capture.Still ? 1 : Time.unscaledDeltaTime / .2f);
        float panel = Mathf.SmoothStep(0, 1, panelProgress);
        float tangent = Mathf.Tan(.5f * fieldOfView * Mathf.Deg2Rad);
        float slope = Mathf.Lerp(lens.aspect, 780 / ViewHeight, panel) * tangent;
        float minimum = (separation * .5f + radius * Mathf.Sqrt(1 + slope * slope) + .14f) / slope;
        float approach = 1 - Mathf.SmoothStep(0, 1, lineUp);
        distance = Mathf.Max(minimum, distance * (1 - .064f * approach)) + margins.z;
        float settle = finished && !replay && winner == 0 ? Mathf.SmoothStep(0, 1, (age - .94f) / .82f) : 0;
        if (!replay && finished && winner >= 0)
        {
            float zoom = Mathf.SmoothStep(0, 1, (age - .16f) / 1.03f);
            var victor = actors[winner].transform;
            float turn = winner == 0 ? 1 : -1;
            orbit += (winner == 0 ? 17 : 23) * zoom;
            var pose = Quaternion.Euler(0, orbit + 180 - turn * Mathf.Lerp(24, 12, settle), 0);
            victor.rotation = Quaternion.Slerp(victor.rotation, pose, zoom);
            focus = Vector3.Lerp(focus, victor.position + Vector3.up * 1.03f, zoom);
            distance = Mathf.Lerp(distance, 5.23f, zoom);
            if (winner == 0)
            {
                awardOrigin = victor.position;
                awardRotation = Quaternion.Euler(0, orbit, 0);
            }
        }
        float hitTime = ActionTime - Mathf.Max(lastImpact[0], lastImpact[1]);
        float shake = Mathf.Clamp01(1 - hitTime / .22f) * .12f;
        var offset = Vector3.up * (shake * Mathf.Sin(hitTime * 63));
        // 開幕は低い視点から始め、ふりかえりではグラフの上に二人を収める。
        Quaternion angle = Quaternion.Euler(replay ? 5 : 9 - 6 * approach, orbit + 8 * approach, 0);
        if (replay)
        {
            float framing = ViewHeight / 850;
            distance = Mathf.Max(distance, 10.95f * framing);
            focus -= angle * Vector3.up * (distance * .059f / framing);
        }
        focus += angle * Vector3.right * (panel * 185 / ViewHeight * 2 * distance * tangent);
        var eye = focus + angle * Vector3.back * distance;
        if (settle > 0)
        {
            // 表彰画面と同じ顔の位置に着地させ、右側に成績を出す。
            var view = AwardView(0, 0);
            eye = Vector3.Lerp(eye, view.Eye, settle);
            focus = Vector3.Lerp(focus, view.Focus, settle);
        }
        if (selection)
            AimMovePreview(a, b, orbit);
        else
            Aim(eye + offset, focus + offset, fieldOfView - 4 * settle);
    }
}
}
