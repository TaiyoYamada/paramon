using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private Texture2D adjusters;
    private Texture2D cartridges;
    private Texture2D playback;
    private Texture2D statsIcons;

    private enum ButtonIcon
    {
        Style,
        Notebook,
        Settings,
        Players,
        Back,
        Home,
        PreviousPage,
        NextPage,
        // Playback の左上から右下の順。
        NormalSpeed,
        FastSpeed,
        Skip,
        PreviousEvent,
        Play,
        Pause,
        NextEvent,
        Restart
    }
    private readonly Texture2D[,] heads = new Texture2D[3, 3];
    private Texture2D navigation, companions, wordmark, hangar, shade, enamel, graphite, keys, cup,
        finishBoard, switches, panel, header, versus, lineup;
    private readonly Texture2D[] faces = new Texture2D[Paramon.Battle.BattleSimulation.Enemies.Count + 1];
    private Texture2D workshop;
    private Texture2D reflection;
    private GUIStyle nameFieldStyle;
    private Rect held;
    private Rect released;
    private Page releasedOn;
    private float tapTime = -1;
    private bool primaryTap;

    private void LoadArt()
    {
        navigation = Resources.Load<Texture2D>("Navigation");
        companions = Resources.Load<Texture2D>("Companions");
        wordmark = Resources.Load<Texture2D>("Mark");
        hangar = Resources.Load<Texture2D>("Hangar");
        enamel = Ramp(new Color32(255, 255, 255, 255), new Color32(255, 212, 142, 255));
        graphite = Ramp(new Color32(255, 255, 255, 255), new Color32(158, 172, 199, 255));
        keys = Resources.Load<Texture2D>("Keys");
        cup = Resources.Load<Texture2D>("Cup");
        finishBoard = Resources.Load<Texture2D>("Finish");
        versus = Resources.Load<Texture2D>("Versus");
        lineup = Resources.Load<Texture2D>("Lineup");
        shade = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var vignette = new Color32[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float v = y / 127f, u = x / 127f;
                float edge = Mathf.Pow(Mathf.Abs(2 * u - 1), 3);
                float opacity = edge * .25f + Mathf.Pow(1 - v, 5) * .62f + Mathf.Pow(v, 8) * .37f;
                vignette[y * 128 + x] = new Color(.012f, .047f, .105f, opacity);
            }
        shade.SetPixels32(vignette);
        shade.Apply(false, true);

        // 反射の細い筋と周囲のぼけをまとめ、ボタンの天面の中でUVだけを動かす。
        reflection =
            new Texture2D(256, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var light = new Color32[256 * 128];
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f;
            float edge = Mathf.SmoothStep(0, 1, Mathf.Min(v, 1 - v) * 9);
            for (int x = 0; x < 256; x++)
            {
                float d = x - 90 - 70 * v;
                float glow = .17f * Mathf.Exp(-d * d / 1480);
                float streak = .28f * Mathf.Exp(-d * d / 68);
                float line = .21f * Mathf.Exp(-(d - 19) * (d - 19) / 6);
                light[y * 256 + x] = new Color(1, 1, .93f, edge * (glow + streak + line));
            }
        }
        reflection.SetPixels32(light);
        reflection.Apply(false, true);

        panel = Resources.Load<Texture2D>("Panel");
        header = Resources.Load<Texture2D>("Header");
    }

    private void WorkshopIcon(Rect rect, int index)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        workshop ??= Resources.Load<Texture2D>("Workshop");
        GUI.DrawTextureWithTexCoords(rect, workshop, R(index % 2 * .5f, index < 2 ? .5f : 0, .5f, .5f));
    }

    private string NameField(Rect area, string control, string name, bool readOnly = false)
    {
        bool focused = !readOnly && GUI.GetNameOfFocusedControl() == control;
        Color rim = focused ? aqua : new Color32(102, 118, 132, 255);
        Plate(R(area.x, area.y + 3, area.width, area.height), new Color32(10, 15, 22, 209), 12);
        Plate(area, rim, 12, graphite);
        Plate(Inset(area, 2), ink, 10);
        Rect input = Inset(area, 4);
        Plate(input, new Color32(35, 45, 58, 255), 9, graphite);
        Plate(R(input.x + 4, input.y + 1, input.width - 8, 4), new Color32(8, 13, 22, 142), 2);
        WorkshopIcon(R(input.x + 7, input.center.y - 17, 34, 34), 3);
        Plate(R(input.x + 47, input.y + 8, 2, input.height - 16), rim, 1);
        if (readOnly)
        {
            input.xMin += 62;
            input.xMax -= 9;
            Text(input, name, 20, muted);
            return name;
        }
        if (nameFieldStyle == null)
        {
            nameFieldStyle = new GUIStyle(
                GUIStyle.none) { font = RubyText.Font, fontSize = 20, alignment = TextAnchor.MiddleLeft,
                                 clipping = TextClipping.Clip, padding = new RectOffset(62, 9, 0, 0) };
            nameFieldStyle.normal.textColor = white;
            nameFieldStyle.focused.textColor = white;
            nameFieldStyle.hover.textColor = white;
            nameFieldStyle.active.textColor = white;
        }
        GUI.SetNextControlName(control);
        return RubyText.ExternalName(GUI.TextField(input, name, 20, nameFieldStyle), true);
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

    private void Gauge(Rect area, float value, float maximum, Color color, Color? background = null)
    {
        Plate(area, background ?? slate, area.height / 2);
        if (value > 0 && maximum > 0)
            Plate(R(area.x, area.y, area.width * Mathf.Clamp01(value / maximum), area.height), color,
                  area.height / 2);
    }

    private static Rect Inset(Rect rect, float amount) => R(rect.x + amount, rect.y + amount,
                                                            rect.width - amount * 2,
                                                            rect.height - amount * 2);

    // 端と中央で同じ画素境界を使い、端数のある画面倍率でも隙間を作らない。
    private static Rect PixelBounds(Rect rect, Matrix4x4 matrix)
    {
        Vector2 min = matrix.MultiplyPoint3x4(rect.min);
        Vector2 max = matrix.MultiplyPoint3x4(rect.max);
        return Rect.MinMaxRect(Mathf.Round(min.x), Mathf.Round(min.y), Mathf.Round(max.x),
                               Mathf.Round(max.y));
    }

    private void Panel(Rect rect)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Plate(R(rect.x + 1, rect.y + 6, rect.width - 2, rect.height), new Color32(9, 12, 22, 104), 21);
        Matrix4x4 saved = GUI.matrix;
        var screen = PixelBounds(rect, saved);
        float cap = Mathf.Round(Mathf.Min(39, rect.height * .235f) * saved.m00);
        const float edge = 39f / 256;
        GUI.matrix = Matrix4x4.identity;
        var tint = GUI.color;
        GUI.color *= steelTint;
        for (int row = 0; row < 3; row++)
        {
            float y = row == 0 ? screen.y : row == 1 ? screen.y + cap : screen.yMax - cap;
            float height = row == 1 ? screen.height - 2 * cap : cap;
            float v = row == 0 ? 1 - edge : row == 1 ? edge : 0;
            float vHeight = row == 1 ? 1 - 2 * edge : edge;
            GUI.DrawTextureWithTexCoords(R(screen.x, y, cap, height), panel, R(0, v, edge, vHeight));
            GUI.DrawTextureWithTexCoords(R(screen.x + cap, y, screen.width - 2 * cap, height), panel,
                                         R(edge, v, 1 - 2 * edge, vHeight));
            GUI.DrawTextureWithTexCoords(R(screen.xMax - cap, y, cap, height), panel,
                                         R(1 - edge, v, edge, vHeight));
        }
        GUI.color = tint;
        GUI.matrix = saved;
    }

    private float Tile(Rect area, bool selected)
    {
        switches ??= Resources.Load<Texture2D>("Switches");
        return InstrumentKey(area, switches, selected, stretch: true);
    }

    private float InstrumentKey(Rect area, Texture2D sheet, bool selected, bool stretch = false)
    {
        bool pressed = Down(area);
        if (Event.current.type == EventType.Repaint)
        {
            int frame = (selected ? 1 : 0) + (pressed ? 2 : 0);
            Rect uv = R(0, .75f - .25f * frame, 1, .25f);
            var tint = GUI.color;
            if (!selected)
                GUI.color *= steelTint;
            if (stretch)
                Strip(area, sheet, uv, .05f, .05f);
            else
                GUI.DrawTextureWithTexCoords(area, sheet, uv);
            GUI.color = tint;
        }
        return pressed ? 3 : 0;
    }

    private bool Press(Rect rect, bool primary = false, bool playSound = true)
    {
        Event e = Event.current;
        if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition) && GUIUtility.hotControl == 0)
        {
            held = rect;
            if (playSound && !meter.mute)
                meter.PlayOneShot(depression, primary ? .57f : .34f);
        }
        bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        if (!pressed)
            return false;
        released = rect;
        releasedOn = page;
        tapTime = Time.unscaledTime;
        primaryTap = primary;
        if (playSound)
            PlayTap(primary);
        return true;
    }

    private bool Down(Rect rect) => GUIUtility.hotControl != 0 && held == rect
                                    && rect.Contains(Event.current.mousePosition);

    private void Strip(Rect rect, Texture2D texture, Rect uv, float left, float right)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var matrix = GUI.matrix;
        var screen = PixelBounds(rect, matrix);
        float aspect = texture.width / (float)texture.height;
        float unit = Mathf.Min(screen.height * aspect / uv.height, screen.width * .92f / (left + right));
        float start = Mathf.Round(unit * left);
        float end = Mathf.Round(unit * right);
        GUI.matrix = Matrix4x4.identity;
        GUI.DrawTextureWithTexCoords(R(screen.x, screen.y, start, screen.height), texture,
                                     R(uv.x, uv.y, left, uv.height));
        float middle = screen.width - start - end;
        float source = uv.width - left - right;
        // 小さなキーでは中央だけ粗いミップが選ばれる。平らな部分を両端と同じ密度で切り出す。
        float span = texture == keys ? Mathf.Min(source, middle / unit) : source;
        // 見出しは斜線のない中央部分だけを文字の背景に使う。
        if (texture == header)
            span = .4f;
        GUI.DrawTextureWithTexCoords(R(screen.x + start, screen.y, middle, screen.height), texture,
                                     R(uv.x + left + (source - span) / 2, uv.y, span, uv.height));
        GUI.DrawTextureWithTexCoords(R(screen.xMax - end, screen.y, end, screen.height), texture,
                                     R(uv.xMax - right, uv.y, right, uv.height));
        GUI.matrix = matrix;
    }

    private Rect Rebound(Rect rect)
    {
        // タッチ領域は動かさず、押したキーだけがバネで元の高さに戻る。
        if (releasedOn == page && released == rect)
        {
            float phase = (Time.unscaledTime - tapTime) / .19f;
            if (phase < 1)
                rect.y -= rect.height * .072f * Mathf.Sin(phase * 2 * Mathf.PI) * (1 - phase);
        }
        return rect;
    }

    private Rect Key(Rect rect, Color face, bool down, bool enabled = true)
    {
        int row = !enabled        ? 6
                  : face == slate ? 0
                  : face == white ? 2
                  : face == aqua  ? 3
                  : face == gold  ? 4
                  : face == coral ? 5
                                  : 1;
        if (enabled && !down)
            rect = Rebound(rect);
        var tint = GUI.color;
        if (row == 0)
            GUI.color *= steelTint;
        Strip(rect, keys, R(down ? .5f : 0, (6 - row) / 7f, .5f, 1f / 7), .15f, .15f);
        GUI.color = tint;
        float margin = Mathf.Min(10, rect.height * .085f);
        return R(rect.x + margin, rect.y + rect.height * (down ? .08f : .01f), rect.width - margin * 2,
                 rect.height * .79f);
    }

    private bool Button(Rect rect, string label, Color? color = null, int size = 26, bool enabled = true,
                        ButtonIcon? symbol = null, bool playSound = true)
    {
        bool clicked = enabled && Press(rect, color.HasValue, playSound);
        Color face = enabled ? color ?? slate : new Color32(46, 54, 68, 255);
        Rect content = Key(rect, face, enabled && Down(rect), enabled);
        Color foreground = !enabled ? new Color32(171, 181, 195, 255) : face == slate ? white : ink;
        ButtonTitle(content, label, size, foreground, symbol);
        return clicked;
    }

    private void ButtonTitle(Rect content, string label, int size, Color foreground, ButtonIcon? symbol)
    {
        if (symbol.HasValue && Event.current.type == EventType.Repaint)
        {
            float side = content.height * .91f;
            if (symbol == ButtonIcon.PreviousPage || symbol == ButtonIcon.NextPage)
                side *= .79f;
            var tint = GUI.color;
            if (symbol == ButtonIcon.Back || symbol == ButtonIcon.PreviousPage ||
                symbol == ButtonIcon.NextPage)
                GUI.color *= foreground;
            if (label.Length == 0)
            {
                if (symbol is ButtonIcon.Back or ButtonIcon.Home)
                    side = Mathf.Min(side, content.width * .8f);
                Badge(R(content.center.x - side / 2, content.center.y - side / 2, side, side), symbol.Value);
                GUI.color = tint;
                return;
            }
            float width = Mathf.Min(content.width, RubyText.TitleWidth(label, size) + side + 26);
            content.x = content.center.x - width * .5f;
            content.width = width;
            bool trailing = symbol == ButtonIcon.NextPage;
            if (symbol == ButtonIcon.Play && foreground == ink)
                GUI.color *= new Color32(28, 64, 78, 255);
            Badge(R(trailing ? content.xMax - side - 6 : content.x + 6, content.center.y - side / 2, side,
                    side),
                  symbol.Value);
            GUI.color = tint;
            if (trailing)
                content.xMax -= side + 8;
            else
                content.xMin += side + 8;
        }
        content.xMin += 4;
        content.xMax -= 4;
        if (label.Length > 0)
            Text(content, label, size, foreground, true, true);
    }

    private void NavigationIcon(Rect area, int tile, bool mirror = false)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        GUI.DrawTextureWithTexCoords(area, navigation,
                                     R((tile + (mirror ? 1 : 0)) * .2f, 0, mirror ? -.2f : .2f, 1));
    }

    private void StatIcon(Rect area, int metric)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        statsIcons ??= Resources.Load<Texture2D>("Stats");
        GUI.DrawTextureWithTexCoords(area, statsIcons, R(metric % 4 * .25f, metric < 4 ? .5f : 0, .25f, .5f));
    }

    private void Badge(Rect rect, ButtonIcon icon)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (icon == ButtonIcon.Home)
        {
            Vector2 center = rect.center;
            float unit = rect.width / 10;
            Vector2 peak = center + Vector2.down * 3.8f * unit;
            for (int side = -1; side <= 1; side += 2)
            {
                Beam(peak, center + new Vector2(4.5f * side, 0) * unit, 1.4f * unit, white);
                Fill(R(center.x + (side < 0 ? -3.3f : 1) * unit, center.y - 1.5f * unit, 2.3f * unit,
                       5.1f * unit),
                     white);
            }
            Fill(R(center.x - 2.2f * unit, center.y - 2.6f * unit, 4.4f * unit, 3.6f * unit), white);
            Fill(R(center.x - unit, center.y - 3.6f * unit, 2 * unit, 1.5f * unit), white);
            return;
        }
        if (icon == ButtonIcon.Back || icon == ButtonIcon.PreviousPage || icon == ButtonIcon.NextPage)
        {
            NavigationIcon(rect, icon == ButtonIcon.Back ? 2 : 4, icon == ButtonIcon.PreviousPage);
            return;
        }
        if ((int)icon >= (int)ButtonIcon.NormalSpeed)
        {
            playback ??= Resources.Load<Texture2D>("Playback");
            int tile = (int)icon - (int)ButtonIcon.NormalSpeed;
            GUI.DrawTextureWithTexCoords(rect, playback, R(tile % 4 * .25f, tile < 4 ? .5f : 0, .25f, .5f));
            return;
        }
        if (icon == ButtonIcon.Style || icon == ButtonIcon.Notebook)
        {
            instruments ??= Resources.Load<Texture2D>("Instruments");
            GUI.DrawTextureWithTexCoords(rect, instruments, R(icon == ButtonIcon.Style ? 0 : .5f, 0, .5f, 1));
            return;
        }
        GUI.DrawTextureWithTexCoords(rect, companions, R(icon == ButtonIcon.Settings ? .5f : 0, 0, .5f, 1));
    }

    private void Head(Rect rect, int[] outfit)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        int hat = outfit?[0] ?? 0, face = outfit?[1] ?? 0;
        var image = heads[hat, face] ??= Resources.Load<Texture2D>($"Portraits/Head{hat}{face}");
        GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit);
    }

    private void Portrait(Rect rect, int model, bool crop = false)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var image = faces[model] ??= Resources.Load<Texture2D>($"Portraits/{model}");
        if (!image)
            return;
        if (crop)
        {
            float visible = 2 * rect.height / rect.width;
            GUI.DrawTextureWithTexCoords(rect, image, R(0, (1 - visible) * .50f, 1, visible));
        }
        else
        {
            float side = Mathf.Min(rect.width, rect.height);
            GUI.DrawTexture(R(rect.center.x - side / 2, rect.center.y - side / 2, side, side), image,
                            ScaleMode.ScaleAndCrop, true, 2, Color.white, 0, side * .14f);
        }
    }

    private bool PictureKey(Rect area, Texture2D landscape, int model, Color tint, string name, bool selected,
                            int size)
    {
        bool pressed = Press(area);
        if (Event.current.type != EventType.Repaint)
            return pressed;

        if (Down(area))
        {
            area = Inset(area, 3);
            area.y += 3;
        }
        else
            area = Rebound(area);
        cartridges ??= Resources.Load<Texture2D>("Cartridges");
        Rect window = R(area.x + area.width * .05f, area.y + area.height * .079f, area.width * .90f,
                        area.height * .536f);
        if (landscape)
            GUI.DrawTexture(window, landscape, ScaleMode.ScaleAndCrop);
        else
        {
            var previous = GUI.color;
            GUI.color = tint * previous;
            GUI.DrawTextureWithTexCoords(area, cartridges, R(0, 0, 1, 1f / 3));
            GUI.color = previous;
            Portrait(window, model, crop: true);
        }
        var frameTint = GUI.color;
        if (!selected)
            GUI.color *= steelTint;
        GUI.DrawTextureWithTexCoords(area, cartridges, R(0, selected ? 2f / 3 : 1f / 3, 1, 1f / 3));
        GUI.color = frameTint;
        Text(R(window.x, area.y + area.height * .572f, window.width, area.height * .338f), name, size,
             selected ? ink : white, true, true);
        if (selected)
            SelectionTick(new Vector2(window.xMax - 10, window.y + 10));
        return pressed;
    }
}
}
