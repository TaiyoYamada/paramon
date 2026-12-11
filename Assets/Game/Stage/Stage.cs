using System.Collections.Generic;
using UnityEngine;

namespace Paramon
{
public sealed class Stage : MonoBehaviour
{
    static Stage instance;
    static readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
    static readonly Color White = new Color32(240, 249, 255, 255);
    static readonly Color Ink = new Color32(19, 33, 69, 255);
    static readonly Color Glow = new Color32(88, 252, 244, 255);
    static readonly Color Gold = new Color32(255, 201, 59, 255);
    static readonly Color[] dyes = { new Color32(35, 166, 249, 255), Gold, new Color32(170, 122, 251, 255),
                                     new Color32(79, 218, 164, 255), new Color32(255, 113, 151, 255) };
    readonly Transform[] bots = new Transform[2];
    readonly Vector3[] anchors = new Vector3[2];
    readonly float[] acted = new float[2];
    readonly string[] actions = new string[2];
    readonly Transform[] shields = new Transform[2];
    readonly List<Transform> shots = new List<Transform>();
    bool duel;
    Camera lens;
    public static void Show(int leftModel, int rightModel, int leftColor, int rightColor, int accessory,
                            int rightAccessory = 0)
    {
        if (!instance)
        {
            instance = new GameObject("Orbit dock").AddComponent<Stage>();
            instance.Dock();
        }
        instance.gameObject.SetActive(true);
        instance.Spawn(leftModel, rightModel, leftColor, rightColor, accessory, rightAccessory);
    }
    public static void Hide()
    {
        if (instance)
            instance.gameObject.SetActive(false);
    }
    public static void Act(int side, string action)
    {
        if (!instance || side < 0 || side > 1 || !instance.bots[side])
            return;
        instance.actions[side] = action;
        instance.acted[side] = Time.time;
        if (action == "attack" && instance.duel)
        {
            var shot = Shape(instance.transform, "Pulse", PrimitiveType.Sphere,
                             instance.bots[side].position + Vector3.up * 1.35f, new Vector3(.42f, .22f, .22f),
                             side == 0 ? Glow : Gold);
            shot.rotation = Quaternion.LookRotation(side == 0 ? Vector3.right : Vector3.left);
            instance.shots.Add(shot);
        }
    }
    static Transform Shape(Transform parent, string name, PrimitiveType kind, Vector3 position, Vector3 scale,
                           Color color)
    {
        var obj = GameObject.CreatePrimitive(kind);
        obj.name = name;
        Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        if (!materials.TryGetValue(color, out var material))
        {
            material = new Material(Shader.Find("Standard")) { color = color };
            material.SetFloat("_Glossiness", .38f);
            materials.Add(color, material);
        }
        obj.GetComponent<Renderer>().sharedMaterial = material;
        return obj.transform;
    }
    static Transform Ball(Transform p, string n, float x, float y, float z, float w, float h, float d,
                          Color c) => Shape(p, n, PrimitiveType.Sphere, new Vector3(x, y, z),
                                            new Vector3(w, h, d), c);
    static Transform Box(Transform p, string n, float x, float y, float z, float w, float h, float d,
                         Color c) => Shape(p, n, PrimitiveType.Cube, new Vector3(x, y, z),
                                           new Vector3(w, h, d), c);
    static Transform Disc(Transform p, string n, float y, float w, float h,
                          Color c) => Shape(p, n, PrimitiveType.Cylinder, new Vector3(0, y, 0),
                                            new Vector3(w, h / 2, w), c);
    void Dock()
    {
        lens = Camera.main;
        if (!lens)
            lens = new GameObject("Arena Camera").AddComponent<Camera>();
        lens.tag = "MainCamera";
        if (!lens.GetComponent<AudioListener>())
            lens.gameObject.AddComponent<AudioListener>();
        lens.transform.position = new Vector3(0, 3.9f, -10);
        lens.transform.LookAt(new Vector3(0, 1.25f, 0));
        lens.fieldOfView = 34;
        lens.clearFlags = CameraClearFlags.Skybox;
        RenderSettings.skybox = new Material(Resources.Load<Shader>("Backdrop"));
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.74f, .81f, .94f);
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.transform.rotation = Quaternion.Euler(42, 32, 0);
        Disc(transform, "Platform hull", -.51f, 10, .8f, Ink);
        Disc(transform, "Luminous belt", -.2f, 10.04f, .10f, Glow);
        Disc(transform, "Porcelain deck", -.09f, 10, .17f, White);
        Disc(transform, "Track", .006f, 8.9f, .016f, new Color32(88, 155, 202, 255));
        Disc(transform, "Field", .021f, 8.69f, .02f, new Color32(171, 211, 233, 255));
        for (int i = 0; i < 48; i++)
        {
            float a = i * Mathf.PI / 24;
            var mark = Box(transform, "Track marker", Mathf.Sin(a) * 4.64f, .012f, Mathf.Cos(a) * 4.64f,
                           .065f, .022f, i % 4 == 0 ? .37f : .17f, i % 4 == 0 ? Gold : Ink);
            mark.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
        }
        for (int i = 0; i < 30; i++)
        {
            float x = (i - 15) * 1.6f, h = 1.4f + Mathf.Abs(Mathf.Sin(i * 7.1f)) * 5;
            float z = 13 + Mathf.Cos(i * 9) * 2;
            var tint = Color.Lerp(new Color32(119, 192, 218, 255), new Color32(64, 135, 186, 255),
                                  .5f + .5f * Mathf.Cos(i));
            Box(transform, "Skyline", x, h / 2 - 2, z, 1.3f, h, 1, tint);
            Box(transform, "Roof", x, h - 1.99f, z, 1.42f, .12f, 1.1f, White);
            for (int k = 0; k < 3; k++)
                Box(transform, "Light strip", x, h - 2.35f - k * .4f, z - .51f, .86f, .065f, .02f, Glow);
        }
    }
    void Spawn(int left, int right, int a, int b, int accessory, int rightAccessory)
    {
        foreach (var s in shots)
            if (s)
                Destroy(s.gameObject);
        shots.Clear();
        duel = right >= 0;
        for (int i = 0; i < 2; i++)
        {
            if (bots[i])
                Destroy(bots[i].gameObject);
            if (i == 1 && !duel)
                continue;
            int model = i == 0 ? left : right;
            Color c = dyes[Mathf.Abs(i == 0 ? a : b) % dyes.Length];
            Transform root = new GameObject("Pilot " + model).transform;
            root.SetParent(transform, false);
            bots[i] = root;
            anchors[i] = new Vector3(duel ? (i == 0 ? -2 : 2) : 0, 0, 0);
            root.localPosition = anchors[i];
            root.localScale = Vector3.one * (duel ? 1.02f : 1.22f);
            root.localRotation = Quaternion.Euler(0, duel ? (i == 0 ? -38 : 38) : -12, 0);
            MakeBot(root, model, c, i == 0 ? accessory : rightAccessory);
            shields[i] = Ball(root, "Guard halo", 0, 1.12f, .36f, 2.25f, 2.4f, .13f, Glow);
            shields[i].gameObject.SetActive(false);
            acted[i] = -10;
        }
    }
    static void MakeBot(Transform p, int type, Color c, int accessory)
    {
        float width = type == 3 ? 1.65f : type == 4 ? .94f : 1.24f;
        Ball(p, "Soft contact shadow", 0, .045f, 0, 1.62f, .02f, .84f, new Color32(112, 157, 187, 255));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Ball(p, "Boot", sign * .39f, .24f, -.06f, .59f, .38f, .75f, Ink);
            Ball(p, "Boot cap", sign * .39f, .31f, -.17f, .54f, .31f, .58f, White);
        }
        Ball(p, "Reactor shell", 0, .87f, .02f, width, 1.23f, .98f, c);
        Ball(p, "Chest plate", 0, .88f, -.43f, .83f, .79f, .33f, White);
        Ball(p, "Core", 0, 1, -.6f, .31f, .32f, .10f, Ink);
        Ball(p, "Core diode", 0, 1, -.66f, .19f, .19f, .05f, Glow);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Ball(p, "Joint", sign * width * .51f, 1.1f, .01f, .37f, .44f, .41f, Ink);
            Ball(p, "Gauntlet", sign * width * .61f, .91f, -.11f, .50f, type == 3 ? .87f : .59f, .62f, c);
            Ball(p, "Emitter", sign * width * .61f, .92f, -.4f, .30f, .30f, .09f, White);
        }
        Ball(p, "Helmet", 0, 1.77f, 0, width + .27f, 1.20f, 1.17f, c);
        Ball(p, "Visor surround", 0, 1.71f, -.34f, width + .08f, .85f, .71f, White);
        Ball(p, "Glass", 0, 1.73f, -.45f, width, .69f, .59f, Ink);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var eye = Ball(p, "Optic", sign * .28f, 1.77f, -.735f, .13f, .22f, .05f, Glow);
            eye.localRotation = Quaternion.Euler(0, sign * -14, type == 3 ? sign * -22 : 0);
            if (type == 1 || type == 4)
            {
                var fin =
                    Ball(p, "Receiver fin", sign * .48f, 2.37f, .03f, .26f, type == 1 ? .83f : .55f, .32f, c);
                fin.localRotation = Quaternion.Euler(0, 0, -sign * (type == 1 ? 17 : 44));
            }
            if (type == 2 || type == 5)
            {
                var wing = Ball(p, "Stabilizer", sign * .89f, 1.67f, .22f, type == 2 ? .85f : .34f, .28f,
                                type == 5 ? .88f : .42f, Gold);
                wing.localRotation = Quaternion.Euler(0, 0, sign * 26);
            }
        }
        if (type == 0 || type == 5)
        {
            Box(p, "Antenna", .28f, 2.40f, .08f, .065f, .41f, .065f, Ink);
            Ball(p, "Beacon", .28f, 2.63f, .08f, .20f, .20f, .2f, Gold);
        }
        if (type == 3)
            Box(p, "Crest", 0, 2.29f, .03f, .27f, .27f, .82f, Gold);
        if (accessory == 1)
        {
            for (int ray = 0; ray < 5; ray++)
            {
                float angle = ray * 72 * Mathf.Deg2Rad;
                var facet = Ball(p, "Star ray", -.49f + Mathf.Sin(angle) * .09f,
                                 2.12f + Mathf.Cos(angle) * .09f, -.44f, .11f, .24f, .10f, Gold);
                facet.localRotation = Quaternion.Euler(0, 0, -ray * 72);
            }
        }
        if (accessory == 3)
        {
            Disc(p, "Crown band", 2.28f, .89f, .16f, Gold);
            for (int tooth = 0; tooth < 6; tooth++)
            {
                float a = tooth * Mathf.PI / 3;
                Ball(p, "Crown point", Mathf.Sin(a) * .38f, 2.43f, Mathf.Cos(a) * .38f, .16f, .32f, .16f,
                     Gold);
            }
        }
        if (accessory == 2)
        {
            Box(p, "Receiver", -.44f, 2.35f, .06f, .08f, .62f, .08f, Ink);
            Ball(p, "Receiver diode", -.44f, 2.68f, .06f, .27f, .27f, .27f, Glow);
        }
    }
    void Update()
    {
        for (int i = 0; i < 2; i++)
            if (bots[i])
            {
                float age = Time.time - acted[i], pulse = Mathf.Clamp01(1 - age * 3);
                Vector3 offset = Vector3.up * (.036f + .035f * Mathf.Sin(Time.time * 3 + i));
                if (actions[i] == "dodge")
                    offset += Vector3.up * pulse * .66f + Vector3.back * pulse * .38f;
                if (actions[i] == "attack")
                    offset.x += (i == 0 ? 1 : -1) * pulse * .25f;
                if (actions[i] == "hit")
                    offset.x += (i == 0 ? -1 : 1) * pulse * .18f;
                if (actions[i] == "refill" || actions[i] == "heal")
                    offset.y += .15f * pulse;
                float squash = actions[i] == "charge" ? pulse * .13f : 0;
                bots[i].localScale = new Vector3(1 + squash, 1 - squash, 1 + squash) * (duel ? 1.02f : 1.22f);
                bots[i].localPosition = anchors[i] + offset;
                shields[i].gameObject.SetActive(actions[i] == "guard" && age < .45f);
            }
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var shot = shots[i];
            shot.position += shot.forward * (10 * Time.deltaTime);
            if (Mathf.Abs(shot.position.x) > 2.2f)
            {
                Destroy(shot.gameObject);
                shots.RemoveAt(i);
            }
        }
    }
}
}
