using System;
using UnityEngine;

namespace Paramon.Presentation
{
public sealed partial class ParamonGame
{
    private void PrepareCapture()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-paramonPage");
        string requestedPage = index >= 0 && index + 1 < args.Length
                                   ? args[index + 1]
                                   : Environment.GetEnvironmentVariable("PARAMON_CAPTURE_PAGE");
        if (string.IsNullOrEmpty(requestedPage))
            return;

        capture = true;
        player = new Player { Color = 0, Accessory = 1 };
        notebook = new Notebook();
        playerName = player.Name;
        enemy = 1;
        switch (requestedPage)
        {
        case "Home":
            Go(Page.Home);
            break;
        case "Dress":
            player.Color = 2;
            player.Accessory = 3;
            Go(Page.Dress);
            break;
        case "Settings":
            expanded = true;
            Go(Page.Settings);
            break;
        case "Enemies":
            Go(Page.Enemies);
            break;
        case "Battle":
            StartSolo(23088);
            elapsed = Mathf.Min(2.5f, result.Duration);
            while (frameIndex + 1 < result.Frames.Count && result.Frames[frameIndex + 1].Time <= elapsed)
                frameIndex++;
            Stage.Act(0, result.Frames[frameIndex].PlayerAction.ToString().ToLowerInvariant());
            Stage.Act(1, result.Frames[frameIndex].EnemyAction.ToString().ToLowerInvariant());
            break;
        case "Result":
            StartSolo(23088);
            Go(Page.Result);
            break;
        case "Analysis":
        case "History":
            StartSolo(23088);
            SaveResult();
            player.Settings.BurstShots = 5;
            player.Settings.ChargeTime = 0.4f;
            StartSolo(23088);
            SaveResult();
            Go(Page.History);
            break;
        case "Multiplayer":
            OpenMultiplayer();
            break;
        }
    }
}
}
