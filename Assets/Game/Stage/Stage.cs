using System.Collections.Generic;
using Paramon.Battle;
using UnityEngine;

namespace Paramon
{
public sealed class Stage : MonoBehaviour
{
    static Stage instance;
    Camera lens;
    Landscape landscape;
    readonly ActorModel[] actors = new ActorModel[2];
    readonly string[] poses = { "idle", "idle" };
    readonly float[] posesSince = new float[2];
    readonly Vector3[] targets = new Vector3[2];
    readonly Quaternion[] directions = new Quaternion[2];
    readonly List<Transform> lights = new List<Transform>();
    readonly List<Material> colors = new List<Material>();
    readonly float[] lastImpact = { -10, -10 };
    readonly int[] elements = { 0, 1 };
    int used;
    bool selection;
    BattleFrame frame;
    int preview = -1;
    float setting;
    float turn;
    BattleSettings demonstration;
    float started;
    bool finished;
    int winner;
    float orbit;

    public static void Show(int leftModel, int rightModel, int[] outfit, int[] otherOutfit = null,
                            int arena = 0, bool selection = false)
    {
        if (!instance)
            instance = new GameObject("Field").AddComponent<Stage>();
        instance.gameObject.SetActive(true);
        instance.landscape.Select(arena);
        instance.selection = selection;
        instance.preview = -1;
        instance.frame = null;
        instance.finished = false;
        instance.started = Time.time;
        instance.orbit = 0;
        instance.turn = 0;
        instance.Spawn(0, leftModel, outfit);
        instance.Spawn(1, rightModel, otherOutfit ?? new int[6]);
        instance.lens.rect = new Rect(0, 0, 1, 1);
    }
    void Awake()
    {
        Application.targetFrameRate = 60;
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
        sun.type = LightType.Directional;
        sun.color = new Color(1, .91f, .81f);
        sun.intensity = 1.17f;
        sun.shadows = LightShadows.Soft;
        sun.shadowBias = .04f;
        sun.shadowNormalBias = .2f;
        QualitySettings.shadowDistance = 21;
        sun.transform.rotation = Quaternion.Euler(43, 34, 0);
        var shader = Resources.Load<Shader>("Pulse");
        foreach (Color color in new[] { new Color(1, .26f, .035f), new Color(.14f, .75f, 1),
                                        new Color(.8f, .35f, 1), new Color(.1f, 1, .42f),
                                        new Color(1, .79f, .08f), new Color(.22f, .85f, 1, .34f) })
            colors.Add(new Material(shader) { color = color });
    }

    void Spawn(int side, int model, int[] outfit)
    {
        if (actors[side])
            Destroy(actors[side].gameObject);
        actors[side] = model < 0 ? null : ActorModel.Create(transform, model, outfit);
        poses[side] = "idle";
        posesSince[side] = Time.time;
        lastImpact[side] = -10;
    }

    public static void Hide()
    {
        if (!instance)
            return;
        instance.lens.rect = new Rect(0, 0, 1, 1);
        instance.lens.transform.rotation = Quaternion.identity;
        instance.lens.fieldOfView = 30;
        instance.gameObject.SetActive(false);
    }

    public static void Turn(float degrees) => instance.turn += degrees;

    public static void Preview(int index, BattleSettings settings)
    {
        instance.demonstration = settings;
        instance.elements[0] = (int)settings.PlayerElement();
        float value = settings.GetValue(index);
        if (instance.preview == index && instance.setting == value)
            return;
        instance.preview = index;
        instance.setting = value;
        instance.started = Time.time;
    }

    public static void Play(BattleFrame current, bool localSecond)
    {
        var stage = instance;
        if (stage.frame == current)
            return;
        bool first = stage.frame == null;
        stage.frame = current;
        stage.Sync(localSecond ? 1 : 0, current.PlayerX, current.PlayerZ, current.PlayerFacing,
                   current.PlayerAction, current.PlayerHit, current.PlayerElement, first);
        stage.Sync(localSecond ? 0 : 1, current.EnemyX, current.EnemyZ, current.EnemyFacing,
                   current.EnemyAction, current.EnemyHit, current.EnemyElement, first);
    }

    void Sync(int side, float x, float z, float bearing, BattleAction action, bool hit, BattleElement element,
              bool first)
    {
        targets[side] = new Vector3(x, 0, z);
        directions[side] = Quaternion.Euler(0, bearing, 0);
        elements[side] = (int)element;
        if (first)
            actors[side].transform.SetPositionAndRotation(targets[side], directions[side]);
        if (hit)
            lastImpact[side] = Time.time;
        SetPose(side, action == BattleAction.Move ? "run" : action.ToString().ToLowerInvariant());
    }

    public static void Finish(int winningSide)
    {
        instance.finished = true;
        instance.started = Time.time;
        instance.winner = winningSide;
        for (int side = 0; side < 2; side++)
            instance.SetPose(side, winningSide < 0 ? "idle" : side == winningSide ? "win" : "lose");
    }

    void SetPose(int side, string action)
    {
        if (poses[side] == action)
            return;
        poses[side] = action;
        posesSince[side] = Time.time;
    }

    void Glow(Vector3 point, Vector3 scale, int tint, Quaternion rotation)
    {
        if (used == lights.Count)
        {
            var pulse = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(pulse.GetComponent<Collider>());
            pulse.transform.SetParent(transform, false);
            lights.Add(pulse.transform);
        }
        var effect = lights[used++];
        effect.gameObject.SetActive(true);
        effect.SetPositionAndRotation(point, rotation);
        effect.localScale = scale;
        effect.GetComponent<Renderer>().sharedMaterial = colors[tint];
    }

    void LateUpdate()
    {
        used = 0;
        float age = Time.time - started;
        if (preview >= 0)
            Demonstrate(age);
        else if (frame != null)
            Follow(age);
        else if (actors[1])
        {
            actors[0].transform.SetPositionAndRotation(Vector3.left * 1.16f, Quaternion.Euler(0, 133, 0));
            actors[1].transform.SetPositionAndRotation(Vector3.right * 1.16f, Quaternion.Euler(0, 227, 0));
            lens.fieldOfView = selection ? 40 : 34;
            lens.transform.position = new Vector3(0, 1.73f, -7.3f);
            lens.transform.LookAt(new Vector3(0, selection ? .20f : 1.02f, 0));
        }
        else
        {
            actors[0].transform.SetPositionAndRotation(
                Vector3.zero, Quaternion.Euler(0, 154 + turn + Mathf.Sin(age * .55f) * 6, 0));
            lens.fieldOfView = 35;
            lens.transform.position = new Vector3(.27f * Mathf.Sin(age * .27f), 1.32f, -5.56f);
            lens.transform.LookAt(new Vector3(0, .97f, 0));
        }
        landscape.Shadows(actors[0].transform.position,
                          actors[1] ? actors[1].transform.position : Vector3.right * 90);
        for (int side = 0; side < 2; side++)
            if (actors[side])
            {
                float impact = Time.time - lastImpact[side];
                var actor = actors[side];
                var pose = poses[side];
                float phase = Time.time - posesSince[side];
                bool reacting = impact < .13f && !finished;
                actor.Pose(reacting ? "hit" : pose, reacting ? impact : phase);
                var center = actor.transform.position + Vector3.up * 1.02f;
                if (impact < .25f)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        var axis = Quaternion.Euler(0, i * 67, i * 107) * Vector3.up;
                        Glow(center + axis * (.3f + impact * 3.2f),
                             new Vector3(.025f, .025f, .2f) * (1 - impact * 4), 4,
                             Quaternion.LookRotation(axis));
                    }
                }
                if (impact < .32f)
                {
                    float radius = .28f + 1.17f * Mathf.Sqrt(impact / .32f);
                    for (int i = 0; i < 18; i++)
                    {
                        var yaw = Quaternion.Euler(0, i * 20, 0);
                        Glow(actor.transform.position + Vector3.up * .06f + yaw * Vector3.forward * radius,
                             new Vector3(radius * .38f, .04f, .11f) * (1 - impact * 2.9f), 4, yaw);
                    }
                }
                if (pose == "charge" || pose == "ability")
                    Glow(center + actor.transform.forward * .56f,
                         Vector3.one * (.20f + Mathf.Min(phase, .95f) * .46f), elements[side],
                         Quaternion.identity);
                if (pose == "guard")
                    Glow(center + actor.transform.forward * .48f, new Vector3(1.35f, 1.85f, .35f), 5,
                         actor.transform.rotation);
                if (pose == "heal" || pose == "refill")
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float angle = phase * 4 + i * 2.4f;
                        var offset = new Vector3(Mathf.Cos(angle) * .59f,
                                                 Mathf.Repeat(phase * 2 + i * .32f, 1.8f) - .9f,
                                                 Mathf.Sin(angle) * .59f);
                        Glow(center + offset, new Vector3(.075f, .22f, .075f), pose == "heal" ? 3 : 4,
                             Quaternion.identity);
                    }
                }
            }
        for (int i = used; i < lights.Count; i++)
            lights[i].gameObject.SetActive(false);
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
        if (finished && winner >= 0)
        {
            float zoom = Mathf.SmoothStep(0, 1, age / .95f);
            focus = Vector3.Lerp(focus, actors[winner].transform.position + Vector3.up, zoom);
            distance = Mathf.Lerp(distance, 4.76f, zoom);
        }
        lens.fieldOfView = 36;
        float hitTime = Time.time - Mathf.Max(lastImpact[0], lastImpact[1]);
        float shake = Mathf.Clamp01(1 - hitTime / .19f) * .085f;
        lens.transform.position = focus + Quaternion.Euler(9, orbit, 0) * Vector3.back * distance +
                                  Vector3.up * (shake * Mathf.Sin(Time.time * 133));
        lens.transform.LookAt(focus);
        if (!finished)
            foreach (var orb in frame.Projectiles)
                Glow(new Vector3(orb.X, 1.06f, orb.Z), Vector3.one * .39f, (int)orb.Element,
                     Quaternion.identity);
    }

    void Demonstrate(float age)
    {
        float x = -1.1f;
        float z = 0;
        float t = age % 3;
        string pose = "idle";
        if (preview == 0)
            x = 1.1f - setting;
        if (preview == 1 || preview == 2)
        {
            float delay = preview == 1 ? setting : .35f;
            float duration = preview == 2 ? setting * .19f : .25f;
            pose = t < delay ? "charge" : t < delay + duration ? "attack" : "idle";
            if (t >= delay && t < delay + duration)
                Glow(new Vector3(Mathf.Lerp(x, 1.1f, Mathf.Repeat(t - delay, .19f) / .19f), 1, 0),
                     Vector3.one * (.18f + delay * .22f), elements[0], Quaternion.identity);
        }
        if (preview == 3 || preview == 4)
        {
            float damage = 3 + Mathf.Floor(t) * 9.5f;
            bool react = damage >= demonstration.GuardThreshold &&
                         (preview == 4 || damage >= demonstration.InterruptThreshold);
            pose = react ? "guard" : preview == 3 ? "charge" : "idle";
            Glow(new Vector3(Mathf.Lerp(1.1f, x, t % 1), 1, 0), Vector3.one * (damage * .023f), 1,
                 Quaternion.identity);
        }
        if (preview == 5)
        {
            z = -setting * Mathf.Sin(Mathf.PI * Mathf.Min(1, t / 1.4f));
            pose = t < 1.4f ? "dodge" : "idle";
        }
        if (preview == 6 && t < setting)
            pose = "guard";
        if (preview == 7 && 100 - t * 40 <= setting)
            pose = "heal";
        if (preview == 8 && t < setting)
            pose = "heal";
        if (preview == 9 && t < setting)
            pose = "refill";
        SetPose(0, pose);
        actors[0].transform.SetPositionAndRotation(new Vector3(x, 0, z),
                                                   Quaternion.Euler(0, 108 + 20 * z, 0));
        actors[1].transform.SetPositionAndRotation(Vector3.right * 1.1f, Quaternion.Euler(0, 242, 0));
        lens.fieldOfView = 35;

        float distance = Mathf.Max(9.65f, (1.1f - x + 1.4f) * 2.45f);
        float center = (x + 1.1f) * .5f - distance * .107f;
        lens.transform.position = new Vector3(center, 1.7f, -distance);
        lens.transform.LookAt(new Vector3(center, 1 - distance * .085f, 0));
    }
}
}
