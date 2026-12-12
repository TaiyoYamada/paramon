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
    private Texture2D moves, balloon, battleBadges, crest, dock;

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
        if (tile == 4 || tile == 9)
        {
            battleBadges ??= Resources.Load<Texture2D>("BattleBadges");
            GUI.DrawTextureWithTexCoords(rect, battleBadges, R(tile == 4 ? 0 : .5f, 0, .5f, 1));
            return;
        }
        moves ??= Resources.Load<Texture2D>("Moves");
        GUI.DrawTextureWithTexCoords(rect, moves, R(tile % 3 / 3f, (2 - tile / 3) / 3f, 1f / 3, 1f / 3));
    }

    private void Home()
    {
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(R(28, 1, 423, 141), wordmark, ScaleMode.ScaleToFit);
        if (Press(R(393, 102, 312, 579)))
            Stage.React();

        Rect prompt = R(705, 127, 360, 120);
        if (Press(prompt))
            Go(Page.Settings);
        if (Event.current.type == EventType.Repaint)
        {
            balloon ??= Resources.Load<Texture2D>("Balloon");
            bool editing = Down(prompt);
            float press = editing ? 5 : 0;
            prompt.y += press;
            GUI.DrawTexture(prompt, balloon);
            Text(R(754, 137 + press, 291, 43), GameCopy.Questions[setting], 22, ink, true, true);
            MoveIcon(R(772, 182 + press, 43, 43), SettingIcons[setting]);
            string value = GameCopy.Settings[setting].Format(player.Settings.GetValue(setting));
            if (setting == 3 || setting == 4)
                value += "［以上{いじょう}］";
            Text(R(816, 177 + press, 99, 53), value, 27, ink, true, true);
            Rect edit = Key(R(924, 181 + press, 107, 48), gold, editing);
            Text(edit, "かえる", 20, ink, true, true);
        }

        if (HomeTool(R(38, 184, 186, 190), HomeIcon.Style, "きせかえ"))
            Go(Page.Dress);
        if (HomeTool(R(38, 394, 186, 190), HomeIcon.Notebook, "［対戦成績{たいせんせいせき}］"))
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
        NavigationIcon(R(speaker.x - 26, speaker.y - 26, 52, 52), meter.mute ? 1 : 0);

        if (Button(R(28, 714, 329, 102), "みんなでバトル", null, 25, symbol: HomeIcon.Players))
            OpenMultiplayer();
        if (Button(R(372, 714, 338, 102), "パラメータ［調整{ちょうせい}］", white, 26,
                   symbol: HomeIcon.Settings))
            Go(Page.Settings);
        var start = R(725, 690, 447, 126);
        bool clicked = Press(start, true);
        bool pushed = Down(start);
        var inside = Key(start, orange, pushed);
        float age = Capture.MotionTime >= 0 ? Capture.MotionTime : Time.unscaledTime - entered;
        float shine = Mathf.Repeat(age - .48f, 4.4f);
        if (Event.current.type == EventType.Repaint && shine < 1 && !pushed)
        {
            var tint = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Sin(Mathf.PI * shine));
            GUI.DrawTextureWithTexCoords(Inset(inside, 9), reflection, R(.75f - 2.5f * shine, 0, 2, 1));
            GUI.color = tint;
        }
        var pivot = inside.center;
        float pulse = pushed ? 3 : Mathf.Sin(age * 3f) * 3;
        Text(R(inside.x + 4, pivot.y - 36, 355, 72), "ひとりでバトル", 40, ink, true, true);
        NavigationIcon(R(inside.xMax - 82 + pulse, pivot.y - 30, 60, 60), 3);
        if (clicked)
            Go(Page.Enemies);
    }

    private bool HomeTool(Rect rect, HomeIcon icon, string label)
    {
        bool click = Press(rect);
        if (Event.current.type != EventType.Repaint)
            return click;
        dock ??= Resources.Load<Texture2D>("Dock");
        bool down = Down(rect);
        bool style = icon == HomeIcon.Style;
        var tile = R(rect.center.x - 108, rect.y - 11, 216, 216);
        GUI.DrawTextureWithTexCoords(tile, dock, R(style ? 0 : .5f, down ? 0 : .5f, .5f, .5f));
        float y = tile.y + (down ? 7 : 0);
        float side = style ? 126 : 106;
        Badge(R(tile.center.x - side * .5f, y + 85 - side * .5f, side, side), icon);
        Text(R(tile.x + 28, y + 138, 160, 50), label, 25, white, true, true);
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
