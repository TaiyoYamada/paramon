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

    private void Options()
    {
        Panel(R(118, 143, 964, 299));
        Text(R(175, 174, 320, 82), L.T("options.language"), 32, white, false, true);
        Text(R(175, 314, 320, 82), L.T("options.sound"), 32, white, false, true);
        for (int i = 0; i < 2; i++)
        {
            bool second = i == 1;
            float x = 486 + 277 * i;
            bool selected = L.English == second;
            if (Button(R(x, 177, 254, 88), L.T(second ? "options.en" : "options.ja"), selected ? gold : slate,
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
            if (Button(R(x, 314, 254, 88), L.T(second ? "options.off" : "options.on"),
                       meter.mute == second ? aqua : slate, 28) &&
                meter.mute != second)
            {
                meter.mute = second;
                if (!second)
                    PlayTap(false);
                if (!capture)
                {
                    PlayerPrefs.SetInt("Paramon.Muted", second ? 1 : 0);
                    PlayerPrefs.Save();
                }
            }
        }
        Panel(R(118, 469, 964, 302));
        Text(R(175, 488, 807, 71), L.T("options.details"), 29, white, false, true);
        if (Button(R(169, 579, 410, 83), L.T("options.terms"), null, 26))
            Go(Page.Terms);
        if (Button(R(615, 579, 410, 83), L.T("options.privacy"), null, 26))
            Go(Page.Privacy);
        Text(R(152, 684, 895, 54), L.T("options.tip"), 22, muted, true);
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
