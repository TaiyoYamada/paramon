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
        private static readonly Regex Kanji = new Regex(@"[\u3400-\u4DBF\u4E00-\u9FFF\uF900-\uFAFF\u3005\u3006\u3007]");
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
                    if (!match.Success || match.Length != markup.Length ||
                        !Kanji.IsMatch(match.Groups[1].Value))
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
            return safe.Length == 0 && !allowEmpty ? "プレイヤー" : safe.ToString();
        }

        private static GUIStyle Style(int size, bool bold)
        {
            int key = size * 2 + (bold ? 1 : 0);
            if (Styles.TryGetValue(key, out var style))
                return style;
            style = new GUIStyle
            {
                font = Font,
                fontSize = size,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = TextAnchor.MiddleCenter,
                clipping = TextClipping.Overflow,
                richText = false
            };
            Styles.Add(key, style);
            return style;
        }

        public static void Draw(Rect area, string text, int size, Color color, bool center, bool bold)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            var parts = Parse(text);
            int readingSize = Mathf.Max(11, Mathf.RoundToInt(size * .46f));
            float lineHeight = size + 7;
            var body = Style(size, bold);
            var reading = Style(readingSize, false);
            body.normal.textColor = color;
            reading.normal.textColor = color;
            var widths = new float[parts.Count];
            for (int index = 0; index < parts.Count; index++)
            {
                var part = parts[index];
                widths[index] = Mathf.Max(body.CalcSize(new GUIContent(part.Word)).x,
                    part.Reading.Length == 0 ? 0 : reading.CalcSize(new GUIContent(part.Reading)).x);
            }

            var lines = new List<(int Start, int End, float Width, bool HasRuby)>();
            int start = 0;
            float width = 0;
            bool hasRuby = false;
            float height = 0;
            for (int index = 0; index < parts.Count; index++)
            {
                bool lineBreak = parts[index].Word == "\n";
                if (lineBreak || index > start && width + widths[index] > area.width)
                {
                    lines.Add((start, index, width, hasRuby));
                    height += lineHeight + (hasRuby ? readingSize : 0);
                    start = lineBreak ? index + 1 : index;
                    width = 0;
                    hasRuby = false;
                }
                if (lineBreak)
                    continue;
                width += widths[index];
                hasRuby |= parts[index].Reading.Length != 0;
            }
            lines.Add((start, parts.Count, width, hasRuby));
            height += lineHeight + (hasRuby ? readingSize : 0);

            float y = area.y + Mathf.Max(0, (area.height - height) * .5f);
            foreach (var line in lines)
            {
                float x = area.x + (center ? Mathf.Max(0, (area.width - line.Width) * .5f) : 0);
                float offset = line.HasRuby ? readingSize : 0;
                for (int index = line.Start; index < line.End; index++)
                {
                    var part = parts[index];
                    float wordWidth = widths[index];
                    if (part.Reading.Length > 0)
                        GUI.Label(new Rect(x, y, wordWidth, readingSize + 4), part.Reading, reading);
                    GUI.Label(new Rect(x, y + offset, wordWidth, size + 5), part.Word, body);
                    x += wordWidth;
                }
                y += lineHeight + offset;
            }
        }
    }
}
