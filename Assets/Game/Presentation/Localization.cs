using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Paramon
{
internal static class L
{
    [Serializable]
    sealed class Entry
    {
        public string key;
        public string text;
    }
    [Serializable]
    sealed class Table
    {
        public Entry[] entries;
    }

    const string Preference = "Paramon.Language";
    static readonly Dictionary<string, string> Words = new();
    internal static bool English { get; private set; }

    internal static void Load(bool english)
    {
        English = english;
        var resource = Resources.Load<TextAsset>(english ? "Localization/en" : "Localization/ja");
        Words.Clear();
        foreach (var entry in JsonUtility.FromJson<Table>(resource.text).entries)
            Words.Add(entry.key, entry.text);
    }

    internal static void Initialize()
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-paramonLanguage");
        var preview = index >= 0 && index + 1 < args.Length
                          ? args[index + 1]
                          : Environment.GetEnvironmentVariable("PARAMON_CAPTURE_LANGUAGE");
        bool capture = Array.IndexOf(args, "-paramonPage") >= 0 ||
                       !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PARAMON_CAPTURE_PAGE"));
        Load((capture ? preview : PlayerPrefs.GetString(Preference, "ja")) == "en");
    }

    internal static void Save()
    {
        PlayerPrefs.SetString(Preference, English ? "en" : "ja");
        PlayerPrefs.Save();
    }

    internal static string T(string key) => Words[key];
    internal static string F(string key,
                             params object[] values) => string.Format(CultureInfo.InvariantCulture,
                                                                      Words[key], values);
}
}
