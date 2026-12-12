using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private static void RefreshLanguage()
    {
        GameCopy.Refresh();
        RefreshClothes();
        RefreshHistory();
    }

    private Texture2D optionIcons;

    private void OptionTitle(int index, float y, string title)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        optionIcons ??= Resources.Load<Texture2D>("Options");
        GUI.DrawTextureWithTexCoords(R(137, y - 10, 116, 116), optionIcons,
                                     R(index % 2 * .5f, index < 2 ? .5f : 0, .5f, .5f));
        Text(R(270, y, 201, 92), title, 28, white, false, true);
    }

    private void SetLevels(int effects, int music)
    {
        // ホームで音を戻したときは消音直前の組み合わせに戻す。
        meter.mute = effects == 0 && music == 0;
        if (!meter.mute)
        {
            effectLevel = effects;
            musicLevel = music;
            meter.volume = Gains[effects];
            PlayTap(false);
        }
        if (capture)
            return;
        PlayerPrefs.SetInt("Paramon.Muted", meter.mute ? 1 : 0);
        PlayerPrefs.SetInt("Paramon.Effects", effectLevel);
        PlayerPrefs.SetInt("Paramon.Music", musicLevel);
        PlayerPrefs.Save();
    }

    private void Options()
    {
        Panel(R(103, 127, 994, 389));
        OptionTitle(0, 149, L.T("options.language"));
        OptionTitle(1, 275, L.T("options.effects"));
        OptionTitle(2, 399, L.T("options.music"));
        for (int i = 0; i < 2; i++)
        {
            bool second = i == 1;
            float x = 487 + 288 * i;
            bool selected = L.English == second;
            if (Button(R(x, 156, 278, 86), L.T(second ? "options.en" : "options.ja"), selected ? gold : slate,
                       28) &&
                !selected)
            {
                bool defaultName = playerName == L.T("game.player");
                bool automaticRoom = lobbyNameSuggested && roomName == L.F("lobby.room", suggestedNumber);
                L.Load(second);
                RefreshLanguage();
                if (defaultName)
                    player.Name = playerName = L.T("game.player");
                if (automaticRoom)
                    roomName = L.F("lobby.room", suggestedNumber);
                if (!capture)
                {
                    L.Save();
                    PersistPlayer();
                }
            }
        }

        int effects = meter.mute ? 0 : effectLevel;
        int music = meter.mute ? 0 : musicLevel;
        for (int level = 0; level < Gains.Length; level++)
        {
            string label = level switch {
                0 => L.T("options.off"),
                1 => L.T("options.low"),
                2 => L.T("options.mid"),
                _ => L.T("options.high")
            };
            float x = 487 + 144 * level;
            if (Button(R(x, 282, 134, 84), label, effects == level ? aqua : slate, 26, playSound: false))
                SetLevels(level, music);
            if (Button(R(x, 404, 134, 84), label, music == level ? aqua : slate, 26, playSound: false))
                SetLevels(effects, level);
        }

        Panel(R(103, 538, 994, 237));
        OptionTitle(3, 575, L.T("options.details"));
        if (Button(R(487, 579, 249, 86), L.T("options.terms"), null, 24))
            Go(Page.Terms);
        if (Button(R(745, 579, 308, 86), L.T("options.privacy"), null, 23))
            Go(Page.Privacy);
        Text(R(158, 690, 884, 54), L.T("options.tip"), 22, muted, true);
    }

    private void Policy()
    {
        string section = page == Page.Terms ? "terms." : "privacy.";
        Panel(R(58, 127, 1084, 683));
        for (int index = 1; index <= 5; index++)
        {
            float top = 151 + (index - 1) * 128;
            Plate(R(87, top, 1025, 119), ink, 10);
            string key = section + index;
            Text(R(111, top + 5, 265, 108), L.T(key + ".heading"), 23, aqua, false, true);
            Text(R(395, top + 2, 695, 114), L.T(key + ".body"), 21, white);
        }
    }
}
}
