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
    public static Font Display { get; set; }

    private enum Face
    {
        Text,
        Heavy,
        Display
    }

    private static Face Typeface(string text, int size, bool bold)
    {
        if (!bold)
            return Face.Text;
        bool number = char.IsDigit(text[0]) || text[0] == '+' || text[0] == '−' || text[0] == '-';
        return size >= (number ? 32 : 26) && text.IndexOf('▶') < 0 ? Face.Display : Face.Heavy;
    }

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

    private static GUIStyle Style(int size, Face face)
    {
        int key = size * 3 + (int)face;
        if (Styles.TryGetValue(key, out var style))
            return style;
        style = new GUIStyle { font = face == Face.Display ? Display
                                      : face == Face.Heavy ? Heavy
                                                           : Font,
                               fontSize = size,
                               fontStyle = FontStyle.Normal,
                               alignment = TextAnchor.MiddleCenter,
                               clipping = TextClipping.Overflow,
                               richText = false };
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

    private static readonly Dictionary<(string, int, int, int, bool, Face), Label[]> Layouts = new();
    private static Label[] Layout(string text, int size, int width, int height, bool center, Face face)
    {
        var key = (text, size, width, height, center, face);
        if (Layouts.TryGetValue(key, out var existing))
            return existing;
        var parts = Parse(text);
        var widths = new float[parts.Count];
        var widerReading = new bool[parts.Count];
        var lines = new List<(int Start, int End, float Width, bool Ruby)>();
        var content = new GUIContent();
        GUIStyle body, reading;
        float lineHeight, total;
        int readingSize;
        int smallest = Mathf.CeilToInt(size * .68f);
        bool split = false;
        while (true)
        {
            body = Style(size, face);
            readingSize = Mathf.Max(9, Mathf.RoundToInt(size * .49f));
            reading = Style(readingSize, Face.Text);
            lineHeight = size * 1.13f;
            lines.Clear();
            total = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                content.text = part.Word;
                float w = body.CalcSize(content).x;
                if (part.Reading.Length > 0)
                {
                    content.text = part.Reading;
                    float rubyWidth = reading.CalcSize(content).x;
                    widerReading[i] = rubyWidth > w;
                    w = Mathf.Max(w, rubyWidth);
                }
                widths[i] = w;
            }

            int start = 0;
            while (start < parts.Count)
            {
                int end = start;
                float used = 0;
                while (end < parts.Count && parts[end].Word != "\n")
                {
                    if (end > start && used + widths[end] > width + .5f)
                        break;
                    used += widths[end++];
                }
                bool forced = end < parts.Count && parts[end].Word == "\n";
                if (!forced && end < parts.Count)
                {
                    // 行頭の句読点と、最後の一文字だけが折り返すのを避ける。
                    float tail = 0;
                    for (int k = end; k < parts.Count && parts[k].Word != "\n" && tail < size * 4; k++)
                        tail += widths[k];
                    while (end > start + 1)
                    {
                        char next = parts[end].Word[0];
                        char last = parts[end - 1].Word[0];
                        bool forbidden = "、。！？!?.,:：」』）)]％%ーっゃゅょッャュョ".IndexOf(next) >= 0 ||
                                         "「『（([".IndexOf(last) >= 0;
                        if (!forbidden &&
                            (tail >= size * 3.5f || tail + widths[end - 1] > width || used <= width * .6f))
                            break;
                        tail += widths[--end];
                        used -= widths[end];
                    }
                }
                bool ruby = false;
                for (int k = start; k < end; k++)
                    ruby |= parts[k].Reading.Length > 0;
                lines.Add((start, end, used, ruby));
                total += lineHeight + (ruby ? readingSize : 0);
                start = forced ? end + 1 : end;
                if (!forced)
                    while (start < parts.Count && parts[start].Word == " ")
                        start++;
            }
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
                widerReading = new bool[parts.Count];
                split = true;
                continue;
            }
            if (size <= 1)
                break;
            size--;
        }
        var result = new List<Label>();
        StringBuilder run = null;
        float y = (height - total) * .5f;
        foreach (var line in lines)
        {
            float x = center ? (width - line.Width) * .5f : 0;
            float offset = line.Ruby ? readingSize : 0;
            for (int i = line.Start; i < line.End; i++)
            {
                var part = parts[i];
                float w = widths[i];
                string word = part.Word;
                int last = i;
                // 長い読みで字間を広げた語だけ独立させ、ほかの本文は続けて描く。
                if (!widerReading[i] && i + 1 < line.End && !widerReading[i + 1])
                {
                    run ??= new StringBuilder();
                    run.Clear().Append(part.Word);
                    int next = i + 1;
                    float span = w;
                    while (next < line.End && !widerReading[next])
                    {
                        run.Append(parts[next].Word);
                        span += widths[next++];
                    }
                    content.text = run.ToString();
                    float difference = body.CalcSize(content).x - span;
                    if (line.Ruby ? Mathf.Abs(difference) < .5f : difference <= 1)
                    {
                        word = content.text;
                        w = span;
                        last = next - 1;
                    }
                }
                float rubyX = x;
                for (int j = i; j <= last && line.Ruby; j++)
                {
                    if (parts[j].Reading.Length > 0)
                        result.Add(
                            new Label(new Rect(rubyX, y, widths[j], readingSize), parts[j].Reading, reading));
                    rubyX += widths[j];
                }
                i = last;
                result.Add(new Label(new Rect(x, y + offset, w, lineHeight), word, body));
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
        var labels = Layout(title, size, 1200, 80, false, Typeface(title, size, true));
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
        var face = Typeface(text, size, bold);
        var labels = Layout(text, Mathf.RoundToInt(size * scale), Mathf.RoundToInt(area.width * scale),
                            Mathf.RoundToInt(area.height * scale), center, face);
        GUI.matrix = Matrix4x4.identity;
        foreach (var label in labels)
        {
            Rect rect = label.Area;
            rect.position += origin;
            if (face == Face.Display && label.Style.font == Display)
            {
                // 文字の下端だけに厚みをつけ、真上の読みには影を重ねない。
                var edge = rect;
                edge.y += Mathf.Max(1, Mathf.Round(label.Style.fontSize * .056f));
                label.Style.normal.textColor = color.grayscale > .5f
                                                   ? new Color(.025f, .047f, .08f, color.a * .76f)
                                                   : new Color(1, .94f, .76f, color.a * .50f);
                label.Style.Draw(edge, label.Content, false, false, false, false);
            }
            label.Style.normal.textColor = color;
            label.Style.Draw(rect, label.Content, false, false, false, false);
        }
        GUI.matrix = transform;
    }
}
}
