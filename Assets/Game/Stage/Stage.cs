using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon
{
public sealed partial class Stage : MonoBehaviour
{
    static Stage instance;
    Camera lens;
    Landscape landscape;
    readonly ActorModel[] actors = new ActorModel[2];
    readonly string[] poses = { "idle", "idle" };
    readonly float[] posesSince = new float[2];
    readonly Vector3[] targets = new Vector3[2];
    readonly Quaternion[] directions = new Quaternion[2];
    readonly float[] lastImpact = { -10, -10 };
    readonly int[] elements = { 0, 1 };
    readonly List<Vector3> projectileOrigins = new List<Vector3>();
    readonly HashSet<int> matchedProjectiles = new HashSet<int>();
    bool selection;
    bool dress;
    bool replay;
    bool freezeForCapture;
    float replayClock;
    float ActionTime => replay || freezeForCapture ? replayClock : Time.time;
    bool celebration;
    int outcome;
    Mesh confetti;
    GameObject ribbons;
    const int RibbonCount = 64;
    readonly Vector3[] ribbonVertices = new Vector3[RibbonCount * 4];
    BattleFrame frame;
    float frameStarted;
    float frameDuration;
    int preview = -1;
    float setting;
    const float ShowcaseFacing = 151;
    float turn;
    BattleSettings demonstration;
    float started;
    bool finished;
    int winner;
    float orbit;
    float reacted = -10;
    bool cameraReady;
    float atmosphere;

    public static void Show(int leftModel, int rightModel, int[] outfit, int[] otherOutfit = null,
                            int arena = 0, bool selection = false, bool dress = false, bool replay = false)
    {
        if (!instance)
            instance = new GameObject("Field").AddComponent<Stage>();
        instance.gameObject.SetActive(true);
        instance.landscape.Select(arena);
        instance.selection = selection;
        instance.dress = dress;
        instance.replay = replay;
        instance.freezeForCapture = false;
        instance.replayClock = 0;
        instance.celebration = false;
        if (replay)
            instance.cameraReady = false;
        if (instance.ribbons)
            instance.ribbons.SetActive(false);
        instance.preview = -1;
        instance.frame = null;
        instance.finished = false;
        instance.started = Time.time;
        instance.orbit = 0;
        if (!dress)
            instance.turn = 0;
        instance.reacted = -10;
        instance.Spawn(0, leftModel, outfit);
        instance.Spawn(1, rightModel, otherOutfit ?? new int[6]);
        instance.lens.rect = new Rect(0, 0, 1, 1);
    }

    public static void Celebrate(int[] outfit, int outcome, int arena)
    {
        Show(0, -1, outfit, arena: arena);
        var stage = instance;
        stage.celebration = true;
        stage.outcome = outcome;
        stage.cameraReady = false;
        if (outcome <= 0)
            return;
        if (!stage.ribbons)
            stage.MakeConfetti();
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
        RenderSettings.ambientSkyColor = new Color(.86f, .87f, .91f);
        RenderSettings.ambientEquatorColor = new Color(.68f, .63f, .57f);
        RenderSettings.ambientGroundColor = new Color(.39f, .35f, .30f);
        var sun = new GameObject("Late afternoon").AddComponent<Light>();
        sun.transform.SetParent(transform, false);
        sun.type = LightType.Directional;
        sun.color = new Color(1, .91f, .79f);
        sun.intensity = 1.10f;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .04f;
        sun.shadowNormalBias = .2f;
        QualitySettings.shadowDistance = 21;
        sun.transform.rotation = Quaternion.Euler(43, 26, 0);
        var rim = new GameObject("Meadow bounce").AddComponent<Light>();
        rim.transform.SetParent(transform, false);
        rim.type = LightType.Directional;
        rim.color = new Color(.73f, .85f, 1);
        rim.intensity = .57f;
        rim.transform.rotation = Quaternion.Euler(25, 213, 0);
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
            actors[side].transform.rotation = rotation;
        poses[side] = "idle";
        posesSince[side] = ActionTime;
        lastImpact[side] = -10;
    }

    public static void Hide()
    {
        if (!instance)
            return;
        instance.lens.rect = new Rect(0, 0, 1, 1);
        instance.lens.transform.rotation = Quaternion.identity;
        instance.lens.fieldOfView = 30;
        instance.cameraReady = false;
        instance.gameObject.SetActive(false);
    }

    public static void FaceOutfit(bool back) => instance.turn = (back ? 0 : 180) - ShowcaseFacing;

    public static void Turn(float degrees) => instance.turn += degrees;

    public static void React() => instance.reacted = Time.time;

    public static void Preview(int index, BattleSettings settings, bool replay = false)
    {
        instance.demonstration = settings;
        instance.elements[0] = (int)settings.PlayerElement();
        float value = settings.GetValue(index);
        if (!replay && instance.preview == index && instance.setting == value)
            return;
        instance.preview = index;
        instance.setting = value;
        instance.started = Time.time;
    }

    public static void CaptureMoment(IReadOnlyList<BattleFrame> frames, int index, float clock)
    {
        instance.freezeForCapture = true;
        Review(frames, index, false, clock, true);
    }

    public static void Review(IReadOnlyList<BattleFrame> frames, int index, bool localSecond, float clock,
                              bool seek)
    {
        var stage = instance;
        var current = frames[index];
        if (!seek && stage.frame == current)
        {
            stage.replayClock = clock;
            return;
        }

        int first = index;
        var previous = first > 0 ? frames[first - 1] : null;
        bool restore = seek || stage.frame != previous;
        if (restore)
        {
            while (first > 0 && clock - frames[first - 1].Time < ImpactDuration)
                first--;
            // 最初に表示する命中や弾にも、一つ前のフレームを渡して進行方向を復元する。
            stage.frame = first > 0 ? frames[first - 1] : null;
            stage.lastImpact[0] = -10;
            stage.lastImpact[1] = -10;
        }

        for (int i = first; i <= index; i++)
        {
            stage.replayClock = frames[i].Time;
            Play(frames[i], localSecond);
        }

        if (restore)
        {
            stage.posesSince[localSecond ? 1 : 0] = ActionStarted(frames, index, true);
            stage.posesSince[localSecond ? 0 : 1] = ActionStarted(frames, index, false);
        }
        if (seek)
            for (int side = 0; side < 2; side++)
                stage.actors[side].transform.SetPositionAndRotation(stage.targets[side],
                                                                    stage.directions[side]);
        stage.replayClock = clock;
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

    public static void Play(BattleFrame current, bool localSecond)
    {
        var stage = instance;
        if (stage.frame == current)
            return;
        bool first = stage.frame == null;
        stage.MatchProjectiles(current);
        stage.Sync(localSecond ? 1 : 0, current.PlayerX, current.PlayerZ, current.PlayerFacing,
                   current.PlayerAction, current.PlayerHit, current.PlayerElement, first, playerOwned: true,
                   restart: !first && ActionBegan(stage.frame, current, true));
        stage.Sync(localSecond ? 0 : 1, current.EnemyX, current.EnemyZ, current.EnemyFacing,
                   current.EnemyAction, current.EnemyHit, current.EnemyElement, first, playerOwned: false,
                   restart: !first && ActionBegan(stage.frame, current, false));
        stage.frame = current;
    }

    void MatchProjectiles(BattleFrame current)
    {
        frameStarted = ActionTime;
        frameDuration = frame == null ? .1f : Mathf.Max(.1f, current.Time - frame.Time);
        projectileOrigins.Clear();
        matchedProjectiles.Clear();
        foreach (var projectile in current.Projectiles)
        {
            var end = new Vector3(projectile.X, ProjectileHeight, projectile.Z);
            Vector3 origin = end;
            float closest = Mathf.Pow(19 * frameDuration, 2);
            int match = -1;
            if (frame != null)
                for (int i = 0; i < frame.Projectiles.Count; i++)
                {
                    var previous = frame.Projectiles[i];
                    if (matchedProjectiles.Contains(i) || projectile.PlayerOwned != previous.PlayerOwned ||
                        projectile.Element != previous.Element)
                        continue;
                    var point = new Vector3(previous.X, ProjectileHeight, previous.Z);
                    float distance = (point - end).sqrMagnitude;
                    if (distance < closest)
                    {
                        closest = distance;
                        match = i;
                        origin = point;
                    }
                }
            if (match >= 0)
                matchedProjectiles.Add(match);
            projectileOrigins.Add(origin);
        }
    }

    void Sync(int side, float x, float z, float bearing, BattleAction action, bool hit, BattleElement element,
              bool first, bool playerOwned, bool restart)
    {
        targets[side] = new Vector3(x, 0, z);
        directions[side] = Quaternion.Euler(0, bearing, 0);
        elements[side] = (int)element;
        if (first)
            actors[side].transform.SetPositionAndRotation(targets[side], directions[side]);
        if (hit)
            RecordImpact(side, action == BattleAction.Guard, playerOwned);
        SetPose(side, action == BattleAction.Move ? "run" : action.ToString().ToLowerInvariant(), restart);
    }

    public static void Finish(int winningSide)
    {
        instance.finished = true;
        instance.started = Time.time;
        instance.winner = winningSide;
        for (int side = 0; side < 2; side++)
            instance.SetPose(side, winningSide < 0 ? "idle" : side == winningSide ? "win" : "lose");
    }

    void SetPose(int side, string action, bool restart = false)
    {
        if (!restart && poses[side] == action)
            return;
        poses[side] = action;
        posesSince[side] = ActionTime;
    }

    void Aim(Vector3 position, Vector3 focus, float fieldOfView, float speed = 8)
    {
        float blend = cameraReady ? 1 - Mathf.Exp(-Time.deltaTime * speed) : 1;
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
        confetti = ribbons.AddComponent<MeshFilter>().mesh;
        confetti.MarkDynamic();
        confetti.vertices = ribbonVertices;
        var paper = new Color32[ribbonVertices.Length];
        var shades =
            new[] { new Color32(255, 199, 38, 0), new Color32(255, 131, 30, 0), new Color32(80, 206, 221, 0),
                    new Color32(255, 237, 174, 0), new Color32(239, 100, 73, 0) };
        var triangles = new List<int>();
        for (int i = 0; i < RibbonCount; i++)
        {
            int start = i * 4;
            for (int corner = 0; corner < 4; corner++)
                paper[start + corner] = shades[i % shades.Length];
            triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }
        confetti.colors32 = paper;
        confetti.SetTriangles(triangles, 0);
        var renderer = ribbons.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = new Material(Resources.Load<Shader>("Wild"));
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void PresentResult(float age)
    {
        float distance = Mathf.Lerp(5.97f, 5.78f, Mathf.SmoothStep(0, 1, age / .9f));
        float center = .54f * distance * Mathf.Tan(16 * Mathf.Deg2Rad) * lens.aspect;
        actors[0].transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 168, 0));
        Aim(new Vector3(center, 1.34f, -distance), new Vector3(center, .97f, 0), 32);
        if (outcome <= 0)
            return;
        ribbons.SetActive(age < 6.2f);
        if (!ribbons.activeSelf)
            return;
        for (int i = 0; i < RibbonCount; i++)
        {
            float fall = age - .10f - (i % 17) * .125f;
            int start = i * 4;
            float angle = i * 2.39996f;
            float spread = .21f + Mathf.Min(1.2f, fall * .73f);
            float y = 2.67f + .42f * Mathf.Cos(angle) - fall * (.57f + (i % 7) * .072f);
            var point = new Vector3(.24f + Mathf.Sin(angle) * spread + .13f * Mathf.Sin(fall * 3 + angle), y,
                                    -.18f + Mathf.Cos(angle) * spread);
            var turn = Quaternion.Euler(fall * 187 + i * 19, fall * 97 + i * 52, fall * 124 + i * 31);
            float size = fall >= 0 && y > .06f ? .020f + (i % 5) * .003f : 0;
            Vector3 side = turn * Vector3.right * size;
            Vector3 end = turn * Vector3.up * (size * 1.6f);
            ribbonVertices[start] = point - side - end;
            ribbonVertices[start + 1] = point + side - end;
            ribbonVertices[start + 2] = point + side + end;
            ribbonVertices[start + 3] = point - side + end;
        }
        confetti.vertices = ribbonVertices;
        confetti.RecalculateBounds();
    }

    void LateUpdate()
    {
        effectVertices.Clear();
        effectColors.Clear();
        effectTriangles.Clear();
        float age = Time.time - started;
        bool home = !actors[1] && !dress && !celebration;
        atmosphere = Mathf.MoveTowards(atmosphere, home || celebration ? 1 : 0, Time.deltaTime * 3);
        landscape.Atmosphere(atmosphere);
        if (celebration)
            PresentResult(age);
        else if (preview >= 0)
            Demonstrate(age);
        else if (frame != null)
            Follow(age);
        else if (actors[1])
        {
            actors[0].transform.SetPositionAndRotation(Vector3.left * 1.29f, Quaternion.Euler(0, 133, 0));
            actors[1].transform.SetPositionAndRotation(Vector3.right * .58f, Quaternion.Euler(0, 227, 0));
            Aim(new Vector3(0, 1.70f, -7.0f), new Vector3(0, selection ? .14f : 1.02f, 0),
                selection ? 46 : 34);
        }
        else
        {
            float greeting = Mathf.Sin(Mathf.PI * Mathf.Clamp01((Time.time - reacted) / .65f));
            float glance = Mathf.Sin(age * .7f) * 7 + Mathf.Sin(age * .42f) * 5;
            var facing =
                Quaternion.Euler(0, ShowcaseFacing + turn + (home ? glance * .58f + 16 * greeting : 0), 0);
            var actor = actors[0].transform;
            actor.position = Vector3.zero;
            actor.rotation = Quaternion.Slerp(actor.rotation, facing, 1 - Mathf.Exp(-Time.deltaTime * 11));
            float sway = home ? .22f * Mathf.Sin(age * .26f) : 0;
            if (dress)
                Aim(new Vector3(0, 1.37f, -5.82f), new Vector3(0, 1.02f, 0), 35);
            else
                Aim(new Vector3(.05f + sway, 1.31f, -5.82f), new Vector3(.05f, .965f, 0), 32);
        }
        for (int side = 0; side < 2; side++)
            if (actors[side])
            {
                float impact = ActionTime - lastImpact[side];
                var actor = actors[side];
                var pose = poses[side];
                float phase = ActionTime - posesSince[side];
                bool reacting = impact < ImpactDuration && !finished;
                if (celebration)
                    actor.Pose(outcome > 0 ? "award" : outcome < 0 ? "tryAgain" : "draw", age);
                else if (home)
                {
                    float greeting = Time.time - reacted;
                    actor.Pose(greeting < .91f ? "greet" : "home", greeting < .91f ? greeting : age);
                }
                else
                    actor.Pose(reacting ? "hit" : pose, reacting ? impact : phase);
                DrawActionEffect(side, actor.transform, pose, phase, impact);
            }
        landscape.Shadows(actors[0], actors[1]);
        PresentEffects();
    }

    void Follow(float age)
    {
        float blend = 1 - Mathf.Exp(-Time.deltaTime * 23);
        for (int i = 0; i < 2; i++)
        {
            var body = actors[i].transform;
            body.position = Vector3.Lerp(body.position, targets[i], blend);
            body.rotation = Quaternion.Slerp(body.rotation, directions[i], blend);
        }
        Vector3 a = actors[0].transform.position, b = actors[1].transform.position;
        var focus = (a + b) * .5f + Vector3.up;
        float desired = Mathf.Atan2(a.z - b.z, b.x - a.x) * Mathf.Rad2Deg + Mathf.Sin(frame.Time * .75f) * 19;
        orbit =
            frame.Time <= .1f ? desired : Mathf.LerpAngle(orbit, desired, 1 - Mathf.Exp(-Time.deltaTime * 6));
        float distance = Mathf.Max(7.8f, Vector3.Distance(a, b) * 1.08f + 3.30f);
        if (!replay && finished && winner >= 0)
        {
            float zoom = Mathf.SmoothStep(0, 1, age / .95f);
            focus = Vector3.Lerp(focus, actors[winner].transform.position + Vector3.up, zoom);
            distance = Mathf.Lerp(distance, 4.76f, zoom);
        }
        float hitTime = ActionTime - Mathf.Max(lastImpact[0], lastImpact[1]);
        float shake = Mathf.Clamp01(1 - hitTime / .22f) * .12f;
        var offset = Vector3.up * (shake * Mathf.Sin(hitTime * 63));
        if (replay)
            distance = Mathf.Max(distance, 8.6f);
        Quaternion angle = Quaternion.Euler(9, orbit, 0);
        if (replay)
            focus -= angle * Vector3.up * (distance * .049f);
        Aim(focus + angle * Vector3.back * distance + offset, focus + offset, 36, 13);
        if (!finished)
            DrawProjectiles();
    }
}
}
