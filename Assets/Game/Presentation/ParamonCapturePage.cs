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
        player = new Player();
        notebook = new Notebook();
        playerName = player.Name;
        enemy = 1;
        if (requestedPage.StartsWith("Model") && int.TryParse(requestedPage.Substring(5), out int model) &&
            model >= 1 && model <= GameCopy.Models.Length)
        {
            enemy = (model - 1) * GameCopy.Styles.Length;
            Go(Page.Enemies);
            return;
        }
        if (requestedPage == "Near" || requestedPage == "Far" || requestedPage == "Dodge")
        {
            setting = requestedPage == "Dodge" ? 5 : 0;
            player.Settings.SetStep(setting, requestedPage == "Near" ? 0 : 9);
            Go(Page.Settings);
            return;
        }
        if (requestedPage.StartsWith("Setting") && int.TryParse(requestedPage.Substring(7), out int row) &&
            row >= 1 && row <= GameCopy.Settings.Length)
        {
            setting = row - 1;
            Go(Page.Settings);
            return;
        }
        switch (requestedPage)
        {
        case "Home":
            Go(Page.Home);
            break;
        case "Dress":
            player.Outfit = new[] { 1, 1, 1, 1, 1, 1 };
            Go(Page.Dress);
            break;
        case "Settings":
            Go(Page.Settings);
            break;
        case "Enemies":
            Go(Page.Enemies);
            break;
        case "Battle":
        case "Ruins":
        case "Falls":
            if (requestedPage == "Ruins")
            {
                arena = 1;
                enemy = 15;
            }
            else if (requestedPage == "Falls")
            {
                arena = 2;
                enemy = 30;
            }
            StartSolo(SoloSeed(enemy));
            elapsed = Mathf.Min(2.5f, result.Duration);
            while (frameIndex + 1 < result.Frames.Count && result.Frames[frameIndex + 1].Time <= elapsed)
                frameIndex++;
            Stage.Play(result.Frames[frameIndex], false);
            break;
        case "Replay":
            StartSolo(23088);
            Go(Page.Result);
            Go(Page.Replay);
            SeekReplay(result.Frames.Count / 2);
            JumpReplay(1);
            break;
        case "Win":
            enemy = 0;
            StartSolo(SoloSeed(enemy));
            Go(Page.Result);
            break;
        case "Result":
            StartSolo(23088);
            Go(Page.Result);
            break;
        case "Analysis":
        case "History":
            StartSolo(23088);
            SaveResult();
            player.Settings.SetStep(1, 1);
            player.Settings.SetStep(2, 4);
            StartSolo(23088);
            SaveResult();
            Go(Page.History);
            break;
        case "Presets":
            player.Presets.Add(new Preset { Name = "はやめにガード", Settings = player.Settings.Clone() });
            presetName = player.Presets[0].Name;
            presetIndex = 0;
            Go(Page.Presets);
            break;
        case "Batch":
        case "BatchResult":
            batchEnemies[0] = true;
            batchEnemies[1] = true;
            batchEnemies[17] = true;
            batchEnemies[38] = true;
            if (requestedPage == "Batch")
                Go(Page.Batch);
            else
            {
                RunBatch();
                player.Settings.SetStep(1, 2);
                RunBatch();
            }
            break;
        case "Multiplayer":
            OpenMultiplayer();
            break;
        }
    }
}
}
