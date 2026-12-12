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
        bool garage = page is Page.Options or Page.Terms or Page.Privacy || page == Page.Presets ||
                      page == Page.History || page == Page.Multiplayer || page == Page.Batch ||
                      page == Page.BatchResult || page == Page.Conditions;
        if (Event.current.type == EventType.Repaint)
        {
            if (garage)
                GUI.DrawTexture(full, hangar, ScaleMode.ScaleAndCrop);
            GUI.DrawTexture(full, shade);
        }
        var resting = GUI.matrix;
        float slide = 0;
        if (page == Page.Home)
            Home();
        else
        {
            float t = Mathf.Clamp01((Time.unscaledTime - entered) / .24f);
            slide = (1 - t) * (1 - t) * (1 - t);
            GUI.matrix *= Matrix4x4.Translate(Vector3.down * (-slide * 28));
            if (page != Page.Battle && page != Page.Result && page != Page.Replay)
                Header();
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
            case Page.Conditions:
                Conditions();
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
            float reach = touch * (2 - touch);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4 + .2f;
                var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                bool longRay = i % 2 == 0;
                var point = tapPoint + dir * (11 + (longRay ? 36 : 25) * reach);
                Color spark = longRay ? gold : white;
                spark.a = 1 - touch;
                Beam(point, point + dir * ((longRay ? 14 : 8) * (1 - touch)), 4 - 3 * touch, spark);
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
        case Page.Settings:
            title = L.T("batch.tune");
            break;
        case Page.Enemies:
            title = L.T("screen.pick_a_rival");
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
        case Page.Conditions:
            title = L.T("batch.battle_setup");
            break;
        case Page.BatchResult:
            title = L.T("screen.batch_results");
            break;
        default:
            title = L.T("homeart.local_play");
            break;
        }

        float width = 202 + RubyText.TitleWidth(title, 35);
        Strip(R(23, 18, width, 88), header, R(0, 0, 1, 1), .30f, .10f);
        Text(R(181, 26, width - 184, 71), title, 35, white, false, true);
        var back = R(25, 26, 102, 81);
        if (Button(back, "", null, 24))
        {
            if (page == Page.Multiplayer)
                LeaveMultiplayer();
            else if (page is Page.Terms or Page.Privacy)
                Go(Page.Options);
            else if (page == Page.History)
                Go(returnFromHistory);
            else if (page == Page.Conditions)
                Go(returnFromConditions);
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
        NavigationIcon(R(50, 37 + (Down(back) ? 5 : 0), 51, 51), 2);
    }
}
}
