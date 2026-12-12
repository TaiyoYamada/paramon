using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private readonly Texture2D[,] heads = new Texture2D[3, 3];
    private Texture2D navigation, badges, wordmark, hangar, shade, enamel, graphite, keys, cup, racing, shell;
    private readonly Texture2D[] faces = new Texture2D[11];
    private Rect held;
    private float tapTime = -1;
    private Vector2 tapPoint;

    private void LoadArt()
    {
        navigation = Resources.Load<Texture2D>("Navigation");
        badges = Resources.Load<Texture2D>("Badges");
        wordmark = Resources.Load<Texture2D>("Mark");
        hangar = Resources.Load<Texture2D>("Hangar");
        enamel = Ramp(new Color32(255, 255, 255, 255), new Color32(255, 212, 142, 255));
        graphite = Ramp(new Color32(255, 255, 255, 255), new Color32(158, 172, 199, 255));
        keys = Resources.Load<Texture2D>("Keys");
        cup = Resources.Load<Texture2D>("Cup");
        racing = new Texture2D(512, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var stripes = new Color32[512 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 512; x++)
            {
                float u = (x - .55f * y) / 512;
                float gleam = Mathf.Clamp01((y - 79) / 48f);
                bool atEdge = u < .03f || u > .72f;
                float stripe = atEdge && Mathf.Repeat(u * 17, 1) < .63f ? .11f : 0;
                var tint = Color.Lerp(new Color(1, .42f, .04f), new Color(1, .81f, .21f), y / 127f);
                tint = Color.Lerp(tint, new Color(1, .97f, .73f), gleam * .43f + stripe);
                stripes[y * 512 + x] = tint;
            }
        racing.SetPixels32(stripes);
        racing.Apply(false, true);
        shade = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var vignette = new Color32[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float v = y / 127f, u = x / 127f;
                float edge = Mathf.Pow(Mathf.Abs(2 * u - 1), 3);
                float opacity = edge * .16f + Mathf.Pow(1 - v, 5) * .59f + Mathf.Pow(v, 8) * .39f;
                vignette[y * 128 + x] = new Color(.045f, .047f, .083f, opacity);
            }
        shade.SetPixels32(vignette);
        shade.Apply(false, true);

        shell = new Texture2D(512, 512, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var surface = new Color32[512 * 512];
        for (int y = 0; y < 512; y++)
        {
            float v = y / 511f;
            Color row = Color.Lerp(new Color32(21, 26, 39, 255), new Color32(53, 62, 78, 255), v * v);
            for (int x = 0; x < 512; x++)
            {
                float u = x / 511f;
                float line = Mathf.Repeat((x - y) * .07f, 1) < .39f ? 1 : 0;
                float corner = Mathf.Clamp01((u - v - .25f) * 1.6f);
                float sheen = Mathf.Clamp01((v - u - .52f) * 2);
                float light = (line * .032f + .008f) * corner + .038f * sheen;
                surface[y * 512 + x] = Color.Lerp(row, Color.white, light);
            }
        }
        shell.SetPixels32(surface);
        shell.Apply(true, true);
    }

    private static Texture2D Ramp(Color top, Color bottom)
    {
        var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++)
            tex.SetPixel(0, y, Color.Lerp(bottom, top, y / 63f));
        tex.Apply(false, true);
        return tex;
    }

    private static void Plate(Rect rect, Color color, float radius = 18, Texture2D gradient = null)
    {
        if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0)
            return;
        radius = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * .5f);
        GUI.DrawTexture(rect, gradient ? gradient : Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                        color, 0, radius);
    }

    private static Rect Inset(Rect rect, float amount) => R(rect.x + amount, rect.y + amount,
                                                            rect.width - amount * 2,
                                                            rect.height - amount * 2);

    private void Panel(Rect rect)
    {
        float radius = Mathf.Min(24, rect.height * .28f);
        Plate(R(rect.x - 1, rect.y + 6, rect.width + 2, rect.height + 1), new Color32(9, 12, 22, 105),
              radius + 1);
        Plate(rect, new Color32(9, 13, 22, 240), radius);
        Plate(Inset(rect, 2), new Color32(143, 157, 171, 255), radius - 2, graphite);
        Rect interior = Inset(rect, 4);
        interior.yMin += 1;
        Plate(interior, Color.white, radius - 4, shell);
        if (rect.height > 245)
        {
            float x = rect.xMax - 103;
            Plate(R(x - 7, rect.y, 87, 12), ink, 6);
            for (int i = 0; i < 3; i++)
                Beam(new Vector2(x + 8 + i * 21, rect.y + 8), new Vector2(x + 12 + i * 21, rect.y + 3), 6,
                     i == 0 ? orange : new Color32(138, 149, 162, 255));
        }
    }

    private void Tile(Rect area, bool selected)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        bool down = Down(area);
        Plate(area, ink, 14);
        var edge = Inset(area, 1.5f);
        edge.yMin += 1;
        Plate(edge, selected ? new Color32(255, 233, 154, 255) : new Color32(80, 91, 108, 255), 13, graphite);
        var face = Inset(edge, 1.5f);
        face.yMin += down ? 2 : 0;
        if (selected)
            Plate(face, down ? new Color(.9f, .89f, .82f) : Color.white, 12, racing);
        else
            Plate(face, down ? slate : new Color32(30, 38, 51, 255), 12, graphite);
    }

    private bool Press(Rect rect, bool primary = false)
    {
        Event e = Event.current;
        if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            held = rect;
        bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        if (!pressed)
            return false;
        tapTime = Time.unscaledTime;
        tapPoint = e.mousePosition;
        meter.PlayOneShot(primary ? confirm : click);
        return true;
    }

    private bool Down(Rect rect) => GUIUtility.hotControl != 0 && held == rect
                                    && rect.Contains(Event.current.mousePosition);

    private Rect Key(Rect rect, Color face, bool down, bool enabled = true)
    {
        int row = !enabled ? 6 : face == slate ? 0 : face == white ? 2 : face == aqua ? 3 :
                  face == gold ? 4 : face == coral ? 5 : 1;
        if(Event.current.type==EventType.Repaint)
        {
            // 端と中央で同じ画素境界を使い、端数のある画面倍率でも隙間を作らない。
            const float slice=.15f;
            var matrix = GUI.matrix;
            Vector2 min = matrix.MultiplyPoint3x4(rect.min);
            Vector2 max = matrix.MultiplyPoint3x4(rect.max);
            float x = Mathf.Round(min.x);
            float y = Mathf.Round(min.y);
            float width = Mathf.Round(max.x) - x;
            float height = Mathf.Round(max.y) - y;
            float cap=Mathf.Round(Mathf.Min(height*.75f,width*.46f));
            float u=down?.5f:0;
            float v=(6-row)/7f;
            GUI.matrix = Matrix4x4.identity;
            GUI.DrawTextureWithTexCoords(R(x,y,cap,height),keys,R(u,v,slice,1f/7));
            GUI.DrawTextureWithTexCoords(R(x+cap,y,width-2*cap,height),
                                         keys,R(u+slice,v,.5f-2*slice,1f/7));
            GUI.DrawTextureWithTexCoords(R(x+width-cap,y,cap,height),
                                         keys,R(u+.5f-slice,v,slice,1f/7));
            GUI.matrix = matrix;
        }
        float margin=Mathf.Min(10,rect.height*.085f);
        return R(rect.x+margin,rect.y+rect.height*(down?.12f:.05f),
                 rect.width-margin*2,rect.height*.79f);
    }

    private bool Button(Rect rect, string label, Color? color = null, int size = 26, bool enabled = true,
                        HomeIcon? symbol = null)
    {
        bool clicked = enabled && Press(rect, color.HasValue);
        Color face = enabled ? color ?? slate : new Color32(46, 54, 68, 255);
        Rect content = Key(rect, face, enabled && Down(rect), enabled);
        Color foreground = !enabled ? new Color32(145, 154, 165, 255) : color.HasValue ? ink : white;
        if (symbol.HasValue)
        {
            float side = content.height * .97f;
            Badge(R(content.x + 6, content.center.y - side / 2, side, side), symbol.Value);
            content.xMin += side + 7;
        }
        content.xMin += 4;
        content.xMax -= 4;
        if (label.Length > 0)
            Text(content, label, size, foreground, true, true);
        return clicked;
    }

    private void NavigationIcon(Rect area, int tile, Color tint)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var saved = GUI.color;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(area, navigation, R(tile % 4 * .25f, tile < 4 ? .5f : 0, .25f, .5f));
        GUI.color = saved;
    }

    private void Badge(Rect rect, HomeIcon icon)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Rect uv =
            icon switch { HomeIcon.Style => R(0, .5f, .50f, .5f), HomeIcon.Notebook => R(.5f, .5f, .5f, .5f),
                          HomeIcon.Settings => R(0, 0, .485f, .49f),
                          _ => R(.49f, 0, .51f, .5f) };
        GUI.DrawTextureWithTexCoords(rect, badges, uv);
    }

    private void Head(Rect rect, int[] outfit)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        int hat = outfit[0], face = outfit[1];
        var image = heads[hat, face] ??= Resources.Load<Texture2D>($"Portraits/Head{hat}{face}");
        GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit);
    }

    private void Portrait(Rect rect, int model)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var image = faces[model] ??= Resources.Load<Texture2D>("Portraits/" + model);
        if (image)
            GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit);
    }
}
}
