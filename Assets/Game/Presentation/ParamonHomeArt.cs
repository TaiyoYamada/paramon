using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private enum HomeIcon
    {
        Style,
        Notebook,
        Settings,
        Players
    }

    private readonly Texture2D[,] wardrobe = new Texture2D[6, 3];
    private Texture2D moves;

    private void WearPreview(Rect rect, int slot, int option)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        var texture = wardrobe[slot, option] ??= Resources.Load<Texture2D>($"Portraits/Wear{slot}{option}");
        if (texture)
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit);
    }

    private void MoveIcon(Rect rect, int tile)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        moves ??= Resources.Load<Texture2D>("Moves");
        GUI.DrawTextureWithTexCoords(rect, moves, R(tile % 3 / 3f, (2 - tile / 3) / 3f, 1f / 3, 1f / 3));
    }

    private void Home()
    {
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(R(28, 1, 423, 141), wordmark, ScaleMode.ScaleToFit);
        if (Press(R(412, 125, 370, 556)))
            Stage.React();

        if (HomeTool(R(44, 203, 174, 173), HomeIcon.Style, "きせかえ"))
            Go(Page.Dress);
        if (HomeTool(R(44, 410, 174, 173), HomeIcon.Notebook, "［対戦成績{たいせんせいせき}］"))
            Go(Page.History);

        Rect sound = R(1086, 28, 84, 76);
        if (Press(sound, playSound: false))
        {
            meter.mute = !meter.mute;
            if (!meter.mute)
                PlayTap(false);
            if (!capture)
                PlayerPrefs.SetInt("Paramon.Muted", meter.mute ? 1 : 0);
        }
        var speaker = Key(sound, slate, Down(sound)).center;
        NavigationIcon(R(speaker.x - 26, speaker.y - 26, 52, 52), meter.mute ? 1 : 0, white);

        if (Button(R(28, 714, 329, 102), "みんなでバトル", null, 25, symbol: HomeIcon.Players))
            OpenMultiplayer();
        if (Button(R(372, 714, 338, 102), "パラメータ［調整{ちょうせい}］", white, 26,
                   symbol: HomeIcon.Settings))
            Go(Page.Settings);
        var start = R(725, 690, 447, 126);
        bool clicked = Press(start, true);
        var inside = Key(start, orange, Down(start));
        float shine = Mathf.Repeat(Time.unscaledTime, 4.4f);
        if (shine < 1 && !Down(start))
        {
            var streak = new Color(1, 1, .91f, .23f * Mathf.Sin(Mathf.PI * shine));
            var x = inside.x + 34 + shine * (inside.width - 128);
            Beam(new Vector2(x, inside.yMax - 5), new Vector2(x + 56, inside.y + 5), 25, streak);
            Beam(new Vector2(x + 22, inside.yMax - 5), new Vector2(x + 78, inside.y + 5), 7, streak);
        }
        var pivot = inside.center;
        float pulse = Mathf.Sin(Time.unscaledTime * 3f) * 3;
        Text(R(inside.x + 4, pivot.y - 36, 355, 72), "ひとりでバトル", 40, ink, true, true);
        NavigationIcon(R(inside.xMax - 82 + pulse, pivot.y - 30, 60, 60), 3, ink);
        if (clicked)
            Go(Page.Enemies);
    }

    private bool HomeTool(Rect rect, HomeIcon icon, string label)
    {
        bool click = Press(rect);
        bool down = Down(rect);
        float drop = down ? 7 : 0;
        bool style = icon == HomeIcon.Style;
        int medallion = (style ? 4 : 5) + (down ? 2 : 0);
        NavigationIcon(R(rect.center.x - 85, rect.y - 10, 170, 170), medallion, Color.white);
        Badge(R(rect.center.x - 63, rect.y + 1 + drop, 126, 126), icon);
        var tab = R(rect.x, rect.y + 109 + drop, rect.width, 64);
        Plate(R(tab.x,tab.y+4,tab.width,tab.height), new Color32(4,7,13,165), 17);
        Plate(tab, ink, 17);
        Plate(Inset(tab, 3), style ? orange : aqua, 14, graphite);
        var face = Inset(tab, 5);
        Plate(face, down ? ink : new Color32(39,48,63,255), 12, graphite);
        Text(face, label, 25, white, true, true);
        return click;
    }

    private static void Beam(Vector2 from, Vector2 to, float thickness, Color color)
    {
        Matrix4x4 previous = GUI.matrix;
        Vector2 direction = to - from;
        GUI.matrix =
            previous *
            Matrix4x4.TRS(from, Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg),
                          Vector3.one);
        Fill(R(0, -thickness / 2, direction.magnitude, thickness), color);
        GUI.matrix = previous;
    }
}
}
