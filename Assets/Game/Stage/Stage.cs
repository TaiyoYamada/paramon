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
    readonly Transform[] healing = new Transform[2];
    readonly Transform[] refilling = new Transform[2];
    Transform shuttle;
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
            material = new Material(Resources.Load<Shader>("Enamel")) { color = color };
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
        var steel = new Color32(70, 100, 125, 255);
        var slate = new Color32(29, 63, 89, 255);
        var ceramic = new Color32(186, 212, 223, 255);
        Disc(transform, "Platform hull", -.51f, 10, .8f, slate);
        Disc(transform, "Luminous belt", -.2f, 10.04f, .10f, Glow);
        Disc(transform, "Porcelain deck", -.09f, 10, .17f, White);
        Disc(transform, "Track", .006f, 9.25f, .016f, steel);
        var deck = Disc(transform, "Landing deck", .021f, 8.99f, .02f, ceramic);
        deck.GetComponent<Renderer>().sharedMaterial =
            new Material(deck.GetComponent<Renderer>().sharedMaterial);
        deck.GetComponent<Renderer>().sharedMaterial.SetFloat("_Deck", 1);

        for (int i = 0; i < 48; i++)
        {
            float angle = i * Mathf.PI / 24;
            bool major = i % 4 == 0;
            var mark =
                Box(transform, "Track marker", Mathf.Sin(angle) * 4.73f, .012f, Mathf.Cos(angle) * 4.73f,
                    major ? .095f : .055f, .022f, major ? .30f : .14f, major ? Gold : steel);
            mark.localRotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0);
        }

        Box(transform, "Harbor foundation", 0, -2.95f, 19, 75, 2.5f, 21, slate);
        Box(transform, "Harbor seawall", 0, -1.7f, 9, 75, .24f, .5f, steel);
        Box(transform, "Service causeway", 0, -1.05f, 8, 3.8f, .28f, 9.5f, ceramic);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(transform, "Causeway rail", side * 1.84f, -.81f, 8, .11f, .11f, 9.5f, Glow);
            Box(transform, "Hangar", side * 7.8f, -.72f, 13, 6.2f, 2.2f, 3.8f, steel);
            Box(transform, "Hangar roof", side * 7.8f, .44f, 13, 6.55f, .22f, 4.05f, ceramic);
            Box(transform, "Hangar door", side * 7.8f, -.87f, 11.08f, 5.4f, 1.62f, .09f, slate);
            Box(transform, "Door header", side * 7.8f, -.05f, 11.02f, 5.5f, .065f, .09f, Glow);
            for (int rib = -2; rib <= 2; rib++)
                Box(transform, "Door seam", side * 7.8f + rib * .96f, -.9f, 11.02f, .035f, 1.5f, .04f, steel);

            float towerX = side * (side < 0 ? 8.8f : 11.6f);
            float towerZ = side < 0 ? 17 : 22;
            Box(transform, "Tower column", towerX, .47f, towerZ, 1.2f, 4.35f, 1.4f, slate);
            Box(transform, "Tower overlook", towerX, 2.84f, towerZ, 2.3f, .7f, 1.93f, steel);
            Box(transform, "Tower windows", towerX, 2.91f, towerZ - .97f, 2.02f, .26f, .06f, Glow);
            Box(transform, "Tower roof", towerX, 3.26f, towerZ, 2.47f, .15f, 2.12f, ceramic);
            Box(transform, "Tower mast", towerX, 3.69f, towerZ, .06f, .8f, .06f, slate);
            Ball(transform, "Navigation light", towerX, 4.11f, towerZ, .16f, .16f, .16f, Gold);
        }

        Box(transform, "Outer harbor", 0, -2.65f, 29, 100, 2, 12, steel);
        for (int i = 0; i < 15; i++)
        {
            float x = (i - 7) * 3.15f;
            float height = .8f + Mathf.Abs(Mathf.Sin(i * 7.1f)) * 3.9f;
            float z = 26 + Mathf.Cos(i * 9) * 2;
            var tint = Color.Lerp(steel, ceramic, .12f + .3f * Mathf.Cos(i));
            Box(transform, "Outer port module", x, height / 2 - 1.7f, z, 2.6f, height, 2, tint);
            Box(transform, "Outer port roof", x, height - 1.7f, z, 2.72f, .1f, 2.13f, ceramic);
            Box(transform, "Outer port windows", x, height - 2.0f, z - 1.02f, 1.98f, .09f, .04f, Glow);
        }

        shuttle = new GameObject("Harbor shuttle").transform;
        shuttle.SetParent(transform, false);
        Ball(shuttle, "Shuttle hull", 0, 0, 0, 1.45f, .27f, .48f, ceramic);
        Ball(shuttle, "Shuttle canopy", .28f, .12f, -.03f, .49f, .21f, .38f, slate);
        Box(shuttle, "Shuttle wing", -.27f, -.03f, 0, .57f, .07f, 1.16f, steel).localRotation =
            Quaternion.Euler(0, 24, 0);
        Ball(shuttle, "Shuttle engine", -.53f, -.065f, -.18f, .26f, .15f, .17f, Glow);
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
            healing[i] = new GameObject("Healing effect").transform;
            healing[i].SetParent(root, false);
            var mint = new Color32(112, 255, 169, 255);
            for (int plus = 0; plus < 3; plus++)
            {
                float x = (plus - 1) * .91f, y = 1.25f + (plus % 2) * .48f;
                Box(healing[i], "Heal cross", x, y, -.78f, .10f, .37f, .05f, mint);
                Box(healing[i], "Heal cross", x, y, -.78f, .37f, .10f, .05f, mint);
            }
            healing[i].gameObject.SetActive(false);
            refilling[i] = new GameObject("Refill effect").transform;
            refilling[i].SetParent(root, false);
            for (int spark = 0; spark < 8; spark++)
            {
                float angle = spark * Mathf.PI / 4;
                var cell = Box(refilling[i], "Energy cell", Mathf.Sin(angle), .26f, Mathf.Cos(angle) * .72f,
                               .13f, .22f, .13f, Gold);
                cell.localRotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 45);
            }
            refilling[i].gameObject.SetActive(false);
            acted[i] = -10;
        }
    }
    static void MakeBot(Transform p, int type, Color c, int accessory)
    {
        float width = type == 3 ? 1.65f : type == 4 ? .94f : 1.24f;
        float headY = type == 3 ? 1.54f : type == 1 ? 1.87f : 1.77f;
        float headHeight = type == 3 ? .91f : 1.13f;
        Color shell = Color.Lerp(c, Ink, .20f);
        Ball(p, "Soft contact shadow", 0, .045f, 0, width + .49f, .02f, .89f,
             new Color32(112, 157, 187, 255));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float x = sign * (type == 3 ? .63f : .39f);
            if (type == 3)
            {
                Ball(p, "Armored tread", x, .31f, 0, .66f, .53f, 1.09f, Ink);
                Box(p, "Tread fairing", x, .43f, .06f, .57f, .23f, .8f, shell);
                for (int stripe = 0; stripe < 3; stripe++)
                    Box(p, "Tread grip", x, .22f + stripe * .09f, -.49f, .38f, .035f, .045f, White);
            }
            else if (type == 2)
            {
                Ball(p, "Lift thruster", x, .49f, .11f, .42f, .62f, .52f, Ink);
                Ball(p, "Exhaust", x, .26f, .11f, .28f, .18f, .35f, Glow);
            }
            else if (type != 4)
            {
                if (type == 1)
                    Ball(p, "Suspension", x, .49f, .04f, .19f, .63f, .26f, Ink);
                Ball(p, "Boot", x, .24f, -.06f, .59f, .38f, .75f, Ink);
                Ball(p, "Boot cap", x, .31f, -.17f, .54f, .31f, .58f, White);
            }
        }
        if (type == 4)
        {
            Ball(p, "Gyro wheel", 0, .36f, .08f, .55f, .64f, .78f, Ink);
            Ball(p, "Wheel rim", 0, .39f, -.28f, .37f, .36f, .08f, White);
            Ball(p, "Wheel hub", 0, .39f, -.33f, .19f, .19f, .06f, Glow);
        }

        float bodyY = type == 2 ? 1.03f : .87f;
        Ball(p, "Reactor shell", 0, bodyY, .02f, width, type == 3 ? .98f : 1.18f, .98f, shell);
        Ball(p, "Chest plate", 0, bodyY, -.43f, .83f, type == 3 ? .60f : .74f, .33f, White);
        Ball(p, "Core", 0, bodyY + .12f, -.60f, .31f, .32f, .10f, Ink);
        Ball(p, "Core diode", 0, bodyY + .12f, -.66f, .19f, .19f, .05f, Glow);

        Ball(p, "Helmet", 0, headY, 0, width + .27f, headHeight, 1.17f, c);
        Ball(p, "Visor surround", 0, headY - .06f, -.34f, width + .08f, headHeight * .71f, .71f, White);
        Ball(p, "Glass", 0, headY - .04f, -.45f, width, headHeight * .59f, .59f, Ink);
        if (type == 4)
        {
            Ball(p, "Optical housing", 0, headY, -.71f, .39f, .39f, .15f, shell);
            Ball(p, "Optical lens", 0, headY, -.79f, .25f, .25f, .11f, Glow);
        }

        for (int sign = -1; sign <= 1; sign += 2)
        {
            float shoulder = sign * width * .51f;
            float arm = sign * width * .64f;
            Ball(p, "Joint", shoulder, 1.1f, .01f, .37f, .44f, .41f, Ink);
            if (type == 2)
            {
                var wing = Ball(p, "Swept wing", sign * .91f, 1.26f, .16f, 1.17f, .20f, .74f, c);
                wing.localRotation = Quaternion.Euler(0, -sign * 23, sign * 21);
                Ball(p, "Wingtip light", sign * 1.43f, 1.44f, .33f, .21f, .12f, .29f, Gold);
            }
            else if (type == 5)
            {
                Ball(p, "Pincer casing", arm, 1, -.11f, .44f, .50f, .57f, c);
                Ball(p, "Upper pincer", arm, 1.12f, -.43f, .23f, .18f, .62f, White).localRotation =
                    Quaternion.Euler(-19, sign * 10, 0);
                Ball(p, "Lower pincer", arm, .84f, -.43f, .23f, .18f, .56f, shell).localRotation =
                    Quaternion.Euler(19, sign * 10, 0);
            }
            else
            {
                Ball(p, "Gauntlet", arm, .91f, -.11f, .50f, type == 3 ? .87f : .59f, .62f, c);
                Ball(p, "Emitter", arm, .92f, -.4f, .30f, .30f, .09f, White);
            }

            if (type != 4)
            {
                var eye = Ball(p, "Optic", sign * .28f, headY, -.735f, type == 3 ? .23f : .13f,
                               type == 3 ? .079f : .22f, .05f, Glow);
                eye.localRotation = Quaternion.Euler(0, sign * -14, type == 3 ? sign * 16 : 0);
            }

            if (type == 1)
            {
                var fin = Ball(p, "Receiver fin", sign * .48f, 2.44f, .03f, .22f, .86f, .30f, c);
                fin.localRotation = Quaternion.Euler(0, 0, -sign * 19);
                Ball(p, "Receiver stripe", sign * .56f, 2.55f, -.085f, .13f, .36f, .075f, White)
                    .localRotation = fin.localRotation;
            }
        }

        if (type == 0)
        {
            Box(p, "Antenna", .28f, 2.4f, .08f, .065f, .41f, .065f, Ink);
            Ball(p, "Beacon", .28f, 2.63f, .08f, .20f, .20f, .2f, Gold);
        }
        if (type == 3)
            Box(p, "Armored brow", 0, 1.92f, -.42f, 1.36f, .10f, .41f, shell);
        if (type == 5)
        {
            Box(p, "Survey mast", 0, 2.38f, .13f, .14f, .40f, .13f, Ink);
            Ball(p, "Survey dish", 0, 2.60f, .09f, .76f, .19f, .56f, White).localRotation =
                Quaternion.Euler(25, 0, -15);
            Ball(p, "Survey receiver", 0, 2.68f, -.12f, .16f, .19f, .15f, Gold);
        }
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
        float flight = Mathf.Repeat(Time.time * .063f + .18f, 1);
        shuttle.localPosition =
            new Vector3(Mathf.Lerp(-18, 18, flight), 3.65f + .32f * Mathf.Sin(flight * 12), 23);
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
                healing[i].gameObject.SetActive(actions[i] == "heal" && age < .6f);
                healing[i].localPosition = Vector3.up * Mathf.Clamp01(age / .6f) * .5f;
                refilling[i].gameObject.SetActive(actions[i] == "refill" && age < .6f);
                refilling[i].localPosition = Vector3.up * Mathf.Clamp01(age / .6f) * 1.4f;
                refilling[i].localRotation = Quaternion.Euler(0, age * 250, 0);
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
