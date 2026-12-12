using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Paramon.Presentation
{
internal static class RubyText
{
    private static readonly Regex Marked = new Regex(@"([^{}]+)\{([ぁ-ゖァ-ヺー]+)\}");
    private static readonly Regex Kanji =
        new Regex(@"[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF\u3005\u3006\u3007]");
    private static readonly Dictionary<string, List<Part>> Cache = new Dictionary<string, List<Part>>();
    private static readonly Dictionary<int, GUIStyle> Styles = new Dictionary<int, GUIStyle>();

    private readonly struct Part
    {
        public readonly string Word;
        public readonly string Reading;

        public Part(string word, string reading = "")
        {
            Word = word;
            Reading = reading;
        }
    }

    public static Font Font { get; set; }
    public static Font Heavy { get; set; }

    // ［漢字{かんじ}］をひとかたまりにして、折り返しで読みと本文が離れないようにする。
    private static List<Part> Parse(string text)
    {
        if (Cache.TryGetValue(text, out var parts))
            return parts;

        parts = new List<Part>();
        int start = 0;
        while (start < text.Length)
        {
            if (text[start] == '［')
            {
                int end = text.IndexOf('］', start + 1);
                if (end < 0)
                    throw new FormatException(text);
                string markup = text.Substring(start + 1, end - start - 1);
                Match match = Marked.Match(markup);
                if (!match.Success || match.Length != markup.Length || !Kanji.IsMatch(match.Groups[1].Value))
                    throw new FormatException(text);
                parts.Add(new Part(match.Groups[1].Value, match.Groups[2].Value));
                start = end + 1;
                continue;
            }

            char character = text[start++];
            if (Kanji.IsMatch(character.ToString()))
                throw new FormatException("Missing ruby markup: " + text);
            if (character == '<' || character == '>' || character == '］')
                character = '・';
            if (character > 0x21 && character < 0x7f)
            {
                int end = start;
                while (end < text.Length && text[end] > 0x21 && text[end] < 0x7f)
                    end++;
                parts.Add(new Part(character + text.Substring(start, end - start)));
                start = end;
            }
            else
                parts.Add(new Part(character.ToString()));
        }

        if (Cache.Count >= 2048)
            Cache.Clear();
        Cache.Add(text, parts);
        return parts;
    }

    public static string ExternalName(string name, bool allowEmpty = false)
    {
        var safe = new StringBuilder();
        foreach (char character in name ?? "")
        {
            if (safe.Length >= 20)
                break;
            if (character >= '0' && character <= '9' || character >= 'A' && character <= 'Z' ||
                character >= 'a' && character <= 'z' || character >= 'ぁ' && character <= 'ヺ' ||
                character == ' ' || character == '-' || character == 'ー')
                safe.Append(character);
        }
        return safe.Length == 0 && !allowEmpty ? L.T("game.player") : safe.ToString();
    }

    private static GUIStyle Style(int size, bool bold)
    {
        int key = size * 2 + (bold ? 1 : 0);
        if (Styles.TryGetValue(key, out var style))
            return style;
        style = new GUIStyle { font = bold ? Heavy : Font,       fontSize = size,
                               fontStyle = FontStyle.Normal,     alignment = TextAnchor.MiddleCenter,
                               clipping = TextClipping.Overflow, richText = false };
        Styles.Add(key, style);
        return style;
    }

    private readonly struct Label
    {
        internal readonly Rect Area;
        internal readonly GUIContent Content;
        internal readonly GUIStyle Style;
        internal Label(Rect rect, string text, GUIStyle style)
        {
            Area = rect;
            Content = new GUIContent(text);
            Style = style;
        }
    }

    private static readonly Dictionary<(string, int, int, int, bool, bool), Label[]> Layouts = new();
    private static Label[] Layout(string text, int size, int width, int height, bool center, bool bold)
    {
        var key = (text, size, width, height, center, bold);
        if (Layouts.TryGetValue(key, out var existing))
            return existing;
        var parts = Parse(text);
        var widths = new float[parts.Count];
        var lines = new List<(int Start, int End, float Width, bool Ruby)>();
        var content = new GUIContent();
        GUIStyle body, reading;
        float lineHeight, total;
        int readingSize;
        int smallest = Mathf.CeilToInt(size * .68f);
        bool split = false;
        while (true)
        {
            body = Style(size, bold);
            readingSize = Mathf.Max(9, Mathf.RoundToInt(size * .49f));
            reading = Style(readingSize, false);
            lineHeight = size * 1.13f;
            lines.Clear();
            total = 0;
            int start = 0;
            float used = 0;
            bool ruby = false;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                content.text = part.Word;
                float w = body.CalcSize(content).x;
                if (part.Reading.Length > 0)
                {
                    content.text = part.Reading;
                    w = Mathf.Max(w, reading.CalcSize(content).x);
                }
                widths[i] = w;
                bool forced = part.Word == "\n";
                if (forced || i > start && used + w > width + .5f)
                {
                    lines.Add((start, i, used, ruby));
                    total += lineHeight + (ruby ? readingSize : 0);
                    used = 0;
                    ruby = false;
                    start = forced ? i + 1 : i;
                }
                if (forced)
                    continue;
                used += w;
                ruby |= part.Reading.Length > 0;
            }
            lines.Add((start, parts.Count, used, ruby));
            total += lineHeight + (ruby ? readingSize : 0);
            if (total <= height + 1 && lines.TrueForAll(line => line.Width <= width + .5f))
                break;
            if (size <= smallest && !split)
            {
                // 長い英数字の名前だけは、まとまりを分けて折り返す。
                var expanded = new List<Part>();
                foreach (var part in parts)
                {
                    if (part.Reading.Length == 0 && part.Word.Length > 1)
                    {
                        foreach (char character in part.Word)
                            expanded.Add(new Part(character.ToString()));
                    }
                    else
                        expanded.Add(part);
                }
                parts = expanded;
                widths = new float[parts.Count];
                split = true;
                continue;
            }
            if (size <= 1)
                break;
            size--;
        }
        var result = new List<Label>();
        float y = (height - total) * .5f;
        foreach (var line in lines)
        {
            float x = center ? (width - line.Width) * .5f : 0;
            float offset = line.Ruby ? readingSize : 0;
            for (int i = line.Start; i < line.End; i++)
            {
                var part = parts[i];
                float w = widths[i];
                if (part.Reading.Length > 0)
                    result.Add(new Label(new Rect(x, y, w, readingSize), part.Reading, reading));
                result.Add(new Label(new Rect(x, y + offset, w, lineHeight), part.Word, body));
                x += w;
            }
            y += lineHeight + offset;
        }
        if (Layouts.Count >= 1536)
            Layouts.Clear();
        return Layouts[key] = result.ToArray();
    }

    public static float TitleWidth(string title, int size)
    {
        var labels = Layout(title, size, 1200, 80, false, true);
        return labels[labels.Length - 1].Area.xMax;
    }

    public static void Draw(Rect area, string text, int size, Color color, bool center, bool bold)
    {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text))
            return;
        // iPadの画素数に合わせて字形をラスタライズしてから配置する。
        var transform = GUI.matrix;
        float scale = transform.m00;
        Vector2 origin = transform.MultiplyPoint3x4(area.position);
        var labels = Layout(text, Mathf.RoundToInt(size * scale), Mathf.RoundToInt(area.width * scale),
                            Mathf.RoundToInt(area.height * scale), center, bold);
        GUI.matrix = Matrix4x4.identity;
        foreach (var label in labels)
        {
            Rect rect = label.Area;
            rect.position += origin;
            label.Style.normal.textColor = color;
            GUI.Label(rect, label.Content, label.Style);
        }
        GUI.matrix = transform;
    }
}
}
