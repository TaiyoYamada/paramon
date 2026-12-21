using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const float Width = 1200;
    private const float Height = 850;

    private void OnGUI()
    {
        // 開発用の撮影で見本のルームを押しても実際の接続を始めない。
        if (capture && Event.current.type != EventType.Repaint)
            return;
        Rect safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width / Width, safe.height / Height);
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix =
            Matrix4x4.TRS(new Vector3(safe.x + (safe.width - Width * scale) / 2,
                                      Screen.height - safe.yMax + (safe.height - Height * scale) / 2, 0),
                          Quaternion.identity, new Vector3(scale, scale, 1));

        var full = R(-safe.x / scale - (safe.width / scale - Width) * .5f,
                     -(Screen.height - safe.yMax) / scale - (safe.height / scale - Height) * .5f,
                     Screen.width / scale, Screen.height / scale);
        bool garage = page == Page.Learning && trainer == null ||
                      page is Page.Options or Page.Terms or Page.Privacy || page == Page.Presets ||
                      page is Page.History or Page.Timeline || (page == Page.Multiplayer && !inRoom) ||
                      page == Page.Batch || page == Page.BatchResult || page == Page.BattleMode;
        if (Event.current.type == EventType.Repaint)
        {
            if (garage)
                GUI.DrawTexture(full, hangar, ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(full, shade);
        }
        var resting = GUI.matrix;
        float slide = 0;
        if (captureKeys)
            Keycaps();
        else if (page == Page.Home)
            Home();
        else
        {
            float t = capture ? 1 : Mathf.Clamp01((Time.unscaledTime - entered) / .23f);
            slide = (1 - t) * (1 - t) * (1 - t);
            if (slide > 0)
            {
                Vector3 origin =
                    page switch { Page.Presets => Vector3.right * 32,
                                  Page.History or Page.Dress or Page.Timeline => Vector3.left * 30,
                                  Page.Battle or Page.Replay or Page.Settings => Vector3.zero,
                                  _ => Vector3.down * 24 };
                GUI.matrix *= Matrix4x4.Translate(origin * slide);
            }
            if (Navigation())
            {
                GUI.matrix = previous;
                return;
            }
            switch (page)
            {
            case Page.Options:
                Options();
                break;
            case Page.Terms:
            case Page.Privacy:
                Policy();
                break;
            case Page.Dress:
                Dress();
                break;
            case Page.Learning:
                Learning();
                break;
            case Page.Settings:
                Settings();
                break;
            case Page.Showcase:
                Showcase();
                break;
            case Page.BattleMode:
                BattleMode();
                break;
            case Page.Enemies:
                Enemies();
                break;
            case Page.Battle:
                Battle();
                if (!finishing && !battlePlayback.SkipPending && elapsed > 0)
                    DecisionView(false);
                break;
            case Page.Replay:
                Replay();
                break;
            case Page.Result:
                Result();
                break;
            case Page.Timeline:
                Timeline();
                break;
            case Page.History:
                History();
                break;
            case Page.Multiplayer:
                Multiplayer();
                break;
            case Page.Presets:
                Presets();
                break;
            case Page.Batch:
                Batch();
                break;
            case Page.BatchResult:
                BatchResult();
                break;
            }
        }

        GUI.matrix = resting;
        float touch = (Time.unscaledTime - tapTime) / .21f;
        if (primaryTap && releasedOn == page && touch < 1 && Event.current.type == EventType.Repaint)
        {
            // 指を離したときの反射は押したキーの縁だけに残す。
            var glint = R(released.x + .17f * released.width, released.y + .08f * released.height,
                          released.width * .66f, released.height * .24f);
            var tint = GUI.color;
            GUI.color = new Color(1, 1, 1, 1 - touch);
            GUI.DrawTextureWithTexCoords(glint, reflection, R(.5f - touch, 0, 1, 1));
            GUI.color = tint;
        }
        float fade = page == Page.Battle || page == Page.Replay ? 0 : slide;
        if (fade > 0)
            Fill(full, new Color(ink.r, ink.g, ink.b, .39f * fade));
        GUI.matrix = previous;
    }

    private static Rect R(float x, float y, float w, float h) => new Rect(x, y, w, h);

    private static void Fill(Rect rect, Color color)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void Text(Rect rect, string value, int size = 28, Color? color = null, bool center = false,
                      bool bold = false) => RubyText.Draw(rect, value, size, color ?? white, center, bold);

    private bool Navigation()
    {
        string title;
        switch (page)
        {
        case Page.Options:
            title = L.T("options.title");
            break;
        case Page.Terms:
            title = L.T("terms.title");
            break;
        case Page.Privacy:
            title = L.T("privacy.title");
            break;
        case Page.Dress:
            title = L.T("homeart.outfit");
            break;
        case Page.Learning:
            title = trainer != null             ? L.T("grow.training")
                    : viewedGeneration.HasValue ? L.T("dqn.generations")
                    : editTrainingRoster        ? L.T("dqn.rival")
                                                : L.T("dqn.design");
            break;
        case Page.Settings:
            title = L.T("batch.tune");
            break;
        case Page.Showcase:
            title = GameCopy.EnemyName(enemy);
            break;
        case Page.BattleMode:
            title = L.T("dqn.fight");
            break;
        case Page.Enemies:
            title = L.T("screen.pick_a_rival");
            break;

        case Page.Battle:
            title = L.T("rl.last");
            break;
        case Page.Result:
            title = L.T("match.battle_results");
            break;
        case Page.Replay:
            title = L.T("replay.replay");
            break;
        case Page.Timeline:
            title = L.T("timeline.title");
            break;
        case Page.History:
            title = L.T("batch.battle_log");
            break;
        case Page.Presets:
            title = L.T("lab.save_preset");
            break;
        case Page.Batch:
            title = L.T("match.batch");
            break;
        case Page.BatchResult:
            title = L.T("screen.batch_results");
            break;
        default:
            title = L.T("homeart.local_play");
            break;
        }

        bool compact = page is Page.Battle or Page.Replay;
        float y = compact ? 5 : 21;
        float height = compact ? 67 : 84;
        float side = compact ? 68 : 82;
        float available = page == Page.History ? 348 : page == Page.Enemies ? 378 : compact ? 452 : 480;
        int size = compact ? 25 : 31;
        float space = available - 2 * side;
        while (size > 18 && RubyText.TitleWidth(title, size) + 24 > space)
            size--;
        float titleWidth = Mathf.Clamp(RubyText.TitleWidth(title, size) + 36, 134, space);
        float homeX = 28 + side + titleWidth;
        // 端の飾りを切り、左右のキーの下まで無地の部分を伸ばす。
        Strip(R(28 + side - 24, y + 3, titleWidth + 48, height - 9), header, R(.33f, 0, .45f, 1), .04f, .04f);
        Text(R(28 + side, y, titleWidth, height - 14), title, size, white, true, true);
        if (page == Page.BattleMode)
        {
            Plate(R(767, 28, 405, 68), ink, 16);
            Text(R(777, 28, 385, 66), L.T("rl.frozen"), 22, aqua, true, true);
        }
        if (Button(R(28, y, side, height), "", symbol: ButtonIcon.Back))
        {
            Back();
            return true;
        }
        if (Button(R(homeX, y, side, height), "", symbol: ButtonIcon.Home))
        {
            Go(Page.Home);
            return true;
        }
        return false;
    }
}
}
