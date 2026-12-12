using System;
using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private const float Width = 1200;
    private const float Height = 850;

    private void OnGUI()
    {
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
        bool garage = page == Page.Presets || page == Page.History || page == Page.Multiplayer ||
                      page == Page.Batch || page == Page.BatchResult;
        if (Event.current.type == EventType.Repaint)
        {
            if (garage)
                GUI.DrawTexture(full, hangar, ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(full, shade);
        }
        float t = Mathf.Clamp01((Time.unscaledTime - entered) / .24f);
        float slide = (1 - t) * (1 - t) * (1 - t);
        var resting = GUI.matrix;
        GUI.matrix *= Matrix4x4.Translate(Vector3.down * (-slide * 28));
        if (page == Page.Home)
            Home();
        else
        {
            if (page != Page.Battle && page != Page.Result && page != Page.Replay)
                Header();
            switch (page)
            {
            case Page.Dress:
                Dress();
                break;
            case Page.Settings:
                Settings();
                break;
            case Page.Enemies:
                Enemies();
                break;
            case Page.Battle:
                Battle();
                break;
            case Page.Replay:
                Replay();
                break;
            case Page.Result:
                Result();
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
        float touch = (Time.unscaledTime - tapTime) / .24f;
        if (touch < 1 && Event.current.type == EventType.Repaint)
        {
            Color spark = new Color(1, .90f, .58f, 1 - touch);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                var point = tapPoint + dir * (13 + 31 * touch);
                Beam(point, point + dir * (12 - 9 * touch), 4 - 3 * touch, spark);
            }
        }
        float fade = slide;
        if (fade > 0)
            Fill(full, new Color(ink.r, ink.g, ink.b, .60f * fade));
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

    private void Header()
    {
        string title;
        switch (page)
        {
        case Page.Dress:
            title = "きせかえ";
            break;
        case Page.Settings:
            title = "パラメータ［調整{ちょうせい}］";
            break;
        case Page.Enemies:
            title = "［相手{あいて}］を［選{えら}］ぶ";
            break;

        case Page.History:
            title = "［対戦成績{たいせんせいせき}］";
            break;
        case Page.Presets:
            title = "［設定{せってい}］を［保存{ほぞん}］";
            break;
        case Page.Batch:
            title = "まとめて［対戦{たいせん}］";
            break;
        case Page.BatchResult:
            title = "まとめて［対戦{たいせん}］した［成績{せいせき}］";
            break;
        default:
            title = "みんなでバトル";
            break;
        }

        float width = 202 + RubyText.TitleWidth(title, 35);
        Plate(R(27, 34, width, 70), new Color32(4, 8, 16, 165), 22);
        Plate(R(27, 30, width, 69), new Color32(12, 18, 28, 248), 22, graphite);
        for (int i = 0; i < 2; i++)
        {
            float x = 135 + i * 12;
            Beam(new Vector2(x, 84), new Vector2(x + 13, 44), 8, i == 0 ? orange : gold);
        }
        Text(R(181, 26, width - 184, 71), title, 35, white, false, true);
        if (Button(R(25, 24, 99, 78), "", null, 24))
        {
            if (page == Page.Multiplayer)
                LeaveMultiplayer();
            else if (page == Page.History)
                Go(returnFromHistory);
            else if (page == Page.Enemies)
                Go(returnFromEnemies);
            else if (page == Page.Presets)
                Go(Page.Settings);
            else if (page == Page.BatchResult)
                Go(Page.Batch);
            else if (page == Page.Batch)
                Go(returnFromBatch);
            else
                Go(Page.Home);
        }
        Beam(new Vector2(56, 60), new Vector2(93, 60), 7, white);
        Beam(new Vector2(55, 62), new Vector2(72, 45), 7, white);
        Beam(new Vector2(55, 58), new Vector2(72, 75), 7, white);
    }
}
}
