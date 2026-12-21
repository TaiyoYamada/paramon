using Paramon.Battle;
using UnityEngine;

namespace Paramon.Presentation
{
internal static class GameCopy
{
    internal sealed class Setting
    {
        public readonly string Name;
        public readonly string Unit;
        public readonly int Digits;
        public readonly string[] Effects;
        public readonly string[] Values = new string[BattleSettings.StepCount];
        public string Lower;
        public string Higher;

        public Setting(string name, string unit, int digits, params string[] effects)
        {
            Name = name;
            Unit = unit;
            Digits = digits;
            Effects = effects;
        }

        // 旧データには目盛りの間の値も残る。上書きや比較で異なる値が同じ表示にならないようにする。
        public string Format(float value) => Mathf.Approximately(value,
                                                                 (float)System.Math.Round(value, Digits))
                                                 ? value.ToString(Digits == 0 ? "0" : "0.0") + Unit
                                                 : value.ToString("R") + Unit;
    }

    internal static Setting[] Settings { get; private set; }

    internal static string[] Questions { get; private set; }

    internal static string SettingConnection(int index, BattleSettings settings)
    {
        string At(int other) => Settings[other].Format(settings.GetValue(other));
        switch (index)
        {
        case 0:
            return L.T("combat.move_to_this_range_strike");
        case 1:
            return L.F("combat.charge_before_attacking_your_shot", Element(settings.PlayerElement()));
        case 2:
            return L.F("combat.after_charging_for_keep_attacking", At(1));
        case 3:
            return L.F("combat.stop_to_defend_if_a", At(4));
        case 4:
            return L.F("combat.guard_or_dodge_hits_at", At(3));
        case 5:
            int cost = BattleSimulation.DodgeCost(settings);
            var first = BattleSimulation.Defense(settings, BattleAction.Wait, settings.GuardThreshold, 0,
                                                 BattleSimulation.MaxAmmo, 0, 0);
            string action =
                first == BattleAction.Dodge ? L.T("combat.dodge_first") : L.T("combat.guard_first");
            return L.F("combat.dodging_costs_energy_if_both", cost, action);
        case 6:
            return L.T("combat.guard_to_take_less_damage");
        case 7:
            return L.T("combat.heal_at_or_below_this");
        case 8:
            return L.F("combat.heal_at_hp_or_less", At(7));
        case 9:
            return L.T("combat.refill_at_energy_or_less");
        default:
            throw new System.ArgumentOutOfRangeException(nameof(index));
        }
    }

    internal static string[] Models { get; private set; }

    internal static (string Name, string Attack, string Hint)[] EnemyMoves { get; private set; }

    internal static string[] Arenas { get; private set; }
    internal static string[] Slots { get; private set; }
    internal static string[,] Clothes { get; private set; }

    internal static string[] Metrics { get; private set; }

    internal static string MetricValue(int metric, float value)
    {
        switch (metric)
        {
        case 0:
        case 4:
        case 5:
            return value.ToString("0%");
        case 2:
            return value.ToString("0.0") + L.T("combat.s");
        default:
            return value.ToString("0.#");
        }
    }

    internal static string DodgeRateHelp => L.T("combat.share_of_incoming_attacks_avoided");

    internal static string Element(BattleElement element)
    {
        switch (element)
        {
        case BattleElement.Fire:
            return L.T("combat.fire");
        case BattleElement.Ice:
            return L.T("combat.ice");
        case BattleElement.Lightning:
            return L.T("combat.spark");
        default:
            throw new System.ArgumentOutOfRangeException(nameof(element));
        }
    }

    internal static (int Count, string Name, string Before, string After)
        FirstChange(BattleSettings before, BattleSettings after)
    {
        int count = 0;
        int first = -1;
        for (int i = 0; i < Settings.Length; i++)
        {
            if (Mathf.Approximately(before.GetValue(i), after.GetValue(i)))
                continue;
            if (count == 0)
                first = i;
            count++;
        }
        if (!before.SamePolicy(after))
        {
            if (before.HasBrain || after.HasBrain)
                return (count + 1, L.T("dqn.brain"),
                        before.HasBrain ? L.T("dqn.weights_a") : L.T("dqn.weights_none"),
                        after.HasBrain ? L.T("dqn.weights_b") : L.T("dqn.weights_none"));
            if (!before.Trained || !after.Trained)
                return (count + 1, L.T("rl.policy"), before.Trained ? L.T("rl.ready") : L.T("rl.initial"),
                        after.Trained ? L.T("rl.ready") : L.T("rl.initial"));
            int state = 0;
            while (before.Policy[state] == after.Policy[state])
                state++;
            return (count + 1, L.T("rl.policy"), Plan(before, state), Plan(after, state));
        }
        if (count == 0)
            return (0, "", "", "");
        var item = Settings[first];
        return (count, item.Name, item.Format(before.GetValue(first)), item.Format(after.GetValue(first)));
    }

    internal static string Plan(BattleSettings setup, int state)
    {
        if (!setup.Trained)
            return "-";
        return setup.Policy[state] switch {
            1 => L.T("rl.burst"),
            2 => L.T("rl.evade"),
            3 => L.T("rl.guard"),
            _ => L.T("rl.basic")
        };
    }

    internal static string EnemyName(int enemy) => Models[enemy];

    internal static string Action(BattleAction action)
    {
        switch (action)
        {
        case BattleAction.Attack:
            return L.T("combat.shot");
        case BattleAction.Melee:
            return L.T("combat.melee");
        case BattleAction.Charge:
            return L.T("combat.charge");
        case BattleAction.Guard:
            return L.T("combat.guard");
        case BattleAction.Dodge:
            return L.T("combat.dodge");
        case BattleAction.Heal:
            return L.T("combat.heal");
        case BattleAction.Refill:
            return L.T("combat.refill");
        case BattleAction.Move:
            return L.T("combat.move");
        case BattleAction.Ability:
            return L.T("combat.special");
        default:
            return L.T("combat.wait");
        }
    }
    internal static void Refresh()
    {
        Settings = new Setting[] {
            new Setting(L.T("combat.keep_distance"), " m", 1, L.T("combat.your_melee_hits_reach_them"),
                        L.T("combat.their_melee_hits_reach_you"), L.T("combat.stay_out_of_melee_range"),
                        L.T("combat.your_own_melee_hits_may")),
            new Setting(L.T("combat.charge_time"), L.T("combat.s"), 1, L.T("combat.fire_sooner"),
                        L.T("combat.each_hit_is_weaker"), L.T("combat.hit_harder_with_faster_shots"),
                        L.T("combat.wait_longer_to_fire")),
            new Setting(L.T("combat.hits_per_burst"), L.T("combat.x"), 0, L.T("combat.save_energy"),
                        L.T("combat.charge_more_often"), L.T("combat.land_more_hits_per_charge"),
                        L.T("combat.spend_more_energy")),
            new Setting(L.T("combat.stop_attacking_at"), "", 0, L.T("combat.switch_to_guard_or_dodge"),
                        L.T("combat.cut_more_bursts_short"), L.T("combat.finish_more_bursts"),
                        L.T("combat.take_more_hits_while_attacking")),
            new Setting(L.T("combat.guard_at"), "", 0, L.T("combat.block_even_light_hits"),
                        L.T("combat.pause_for_weaker_hits_too"), L.T("combat.keep_going_through_light_hits"),
                        L.T("combat.guard_or_dodge_less_often")),
            new Setting(L.T("combat.dodge_distance"), " m", 1, L.T("combat.use_less_energy_to_dodge"),
                        L.T("combat.guard_first_when_possible"), L.T("combat.dodge_before_guarding"),
                        L.T("combat.spend_more_energy")),
            new Setting(L.T("combat.guard_time"), L.T("combat.s"), 1, L.T("combat.act_again_sooner"),
                        L.T("combat.late_shots_can_sneak_through"), L.T("combat.block_a_string_of_hits"),
                        L.T("combat.stay_still_for_longer")),
            new Setting(L.T("combat.heal_at_hp"), "", 0, L.T("combat.stay_in_the_fight_longer"),
                        L.T("combat.you_could_fall_before_healing"), L.T("combat.heal_while_hp_is_still"),
                        L.T("combat.use_up_both_heals_early")),
            new Setting(L.T("combat.heal_time"), L.T("combat.s"), 1, L.T("combat.act_again_sooner"),
                        L.T("combat.get_less_hp_back"), L.T("combat.get_more_hp_back"),
                        L.T("combat.no_defense_while_healing")),
            new Setting(L.T("combat.refill_time"), L.T("combat.s"), 1, L.T("combat.act_again_sooner"),
                        L.T("combat.get_less_energy_back"), L.T("combat.get_more_energy_at_once"),
                        L.T("combat.no_defense_while_refilling"))
        };
        var sample = BattleSettings.Default();
        for (int i = 0; i < Settings.Length; i++)
        {
            var item = Settings[i];
            for (int step = 0; step < item.Values.Length; step++)
            {
                sample.SetStep(i, step);
                item.Values[step] = item.Format(sample.GetValue(i));
            }
            item.Lower = L.T("lab.lower") + item.Values[0];
            item.Higher = L.T("lab.higher") + item.Values[item.Values.Length - 1];
        }
        Questions = new string[] { L.T("combat.how_far_from_your_rival"),
                                   L.T("combat.how_long_to_charge"),
                                   L.T("combat.how_many_hits_in_a"),
                                   L.T("combat.how_much_damage_stops_a"),
                                   L.T("combat.how_much_damage_triggers_guard"),
                                   L.T("combat.how_far_to_dodge"),
                                   L.T("combat.how_long_to_guard"),
                                   L.T("combat.at_what_hp_should_you"),
                                   L.T("combat.how_long_to_heal"),
                                   L.T("combat.how_long_to_refill") };
        Models = new string[] { L.T("enemy.golem"),   L.T("enemy.volt_wolf"), L.T("enemy.dragon"),
                                L.T("enemy.flytrap"), L.T("enemy.android"),   L.T("enemy.hornet"),
                                L.T("enemy.abyss"),   L.T("enemy.falcon"),    L.T("enemy.rex"),
                                L.T("enemy.alien"),   L.T("enemy.crab"),      L.T("enemy.jelly"),
                                L.T("enemy.manta"),   L.T("enemy.scorpion"),  L.T("enemy.shroom"),
                                L.T("enemy.cobra"),   L.T("enemy.turtle"),    L.T("enemy.bat"),
                                L.T("enemy.squid"),   L.T("enemy.shark"),     L.T("enemy.lantern"),
                                L.T("enemy.drill"),   L.T("enemy.magnet"),    L.T("enemy.spinner"),
                                L.T("enemy.cactus"),  L.T("enemy.unicorn"),   L.T("enemy.ghost"),
                                L.T("enemy.slime"),   L.T("enemy.twister"),   L.T("enemy.clock_owl") };
        EnemyMoves = new(string Name, string Attack, string Hint)[] {
            (L.T("enemy.golem.move"), L.T("enemy.golem.attack"), L.T("enemy.golem.hint")),
            (L.T("enemy.volt_wolf.move"), L.T("enemy.volt_wolf.attack"), L.T("enemy.volt_wolf.hint")),
            (L.T("enemy.dragon.move"), L.T("enemy.dragon.attack"), L.T("enemy.dragon.hint")),
            (L.T("enemy.flytrap.move"), L.T("enemy.flytrap.attack"), L.T("enemy.flytrap.hint")),
            (L.T("enemy.android.move"), L.T("enemy.android.attack"), L.T("enemy.android.hint")),
            (L.T("enemy.hornet.move"), L.T("enemy.hornet.attack"), L.T("enemy.hornet.hint")),
            (L.T("enemy.abyss.move"), L.T("enemy.abyss.attack"), L.T("enemy.abyss.hint")),
            (L.T("enemy.falcon.move"), L.T("enemy.falcon.attack"), L.T("enemy.falcon.hint")),
            (L.T("enemy.rex.move"), L.T("enemy.rex.attack"), L.T("enemy.rex.hint")),
            (L.T("enemy.alien.move"), L.T("enemy.alien.attack"), L.T("enemy.alien.hint")),
            (L.T("enemy.crab.move"), L.T("enemy.crab.attack"), L.T("enemy.crab.hint")),
            (L.T("enemy.jelly.move"), L.T("enemy.jelly.attack"), L.T("enemy.jelly.hint")),
            (L.T("enemy.manta.move"), L.T("enemy.manta.attack"), L.T("enemy.manta.hint")),
            (L.T("enemy.scorpion.move"), L.T("enemy.scorpion.attack"), L.T("enemy.scorpion.hint")),
            (L.T("enemy.shroom.move"), L.T("enemy.shroom.attack"), L.T("enemy.shroom.hint")),
            (L.T("enemy.cobra.move"), L.T("enemy.cobra.attack"), L.T("enemy.cobra.hint")),
            (L.T("enemy.turtle.move"), L.T("enemy.turtle.attack"), L.T("enemy.turtle.hint")),
            (L.T("enemy.bat.move"), L.T("enemy.bat.attack"), L.T("enemy.bat.hint")),
            (L.T("enemy.squid.move"), L.T("enemy.squid.attack"), L.T("enemy.squid.hint")),
            (L.T("enemy.shark.move"), L.T("enemy.shark.attack"), L.T("enemy.shark.hint")),
            (L.T("enemy.lantern.move"), L.T("enemy.lantern.attack"), L.T("enemy.lantern.hint")),
            (L.T("enemy.drill.move"), L.T("enemy.drill.attack"), L.T("enemy.drill.hint")),
            (L.T("enemy.magnet.move"), L.T("enemy.magnet.attack"), L.T("enemy.magnet.hint")),
            (L.T("enemy.spinner.move"), L.T("enemy.spinner.attack"), L.T("enemy.spinner.hint")),
            (L.T("enemy.cactus.move"), L.T("enemy.cactus.attack"), L.T("enemy.cactus.hint")),
            (L.T("enemy.unicorn.move"), L.T("enemy.unicorn.attack"), L.T("enemy.unicorn.hint")),
            (L.T("enemy.ghost.move"), L.T("enemy.ghost.attack"), L.T("enemy.ghost.hint")),
            (L.T("enemy.slime.move"), L.T("enemy.slime.attack"), L.T("enemy.slime.hint")),
            (L.T("enemy.twister.move"), L.T("enemy.twister.attack"), L.T("enemy.twister.hint")),
            (L.T("enemy.clock_owl.move"), L.T("enemy.clock_owl.attack"), L.T("enemy.clock_owl.hint"))
        };
        Arenas = new string[] { L.T("combat.sky_city"), L.T("combat.orbit_lab"), L.T("combat.light_falls") };
        Slots = new string[] { L.T("combat.head"), L.T("combat.face"), L.T("combat.top"),
                               L.T("combat.legs"), L.T("combat.feet"), L.T("combat.back") };
        Clothes = new string[,] { { L.T("combat.none"), L.T("combat.cap"), L.T("combat.helmet") },
                                  { L.T("combat.none"), L.T("combat.goggles"), L.T("combat.mask") },
                                  { L.T("combat.none"), L.T("combat.jacket"), L.T("combat.armor") },
                                  { L.T("combat.none"), L.T("combat.shorts"), L.T("combat.cargo") },
                                  { L.T("combat.none"), L.T("combat.sneakers"), L.T("combat.boots") },
                                  { L.T("combat.none"), L.T("combat.pack"), L.T("combat.boosters") } };
        Metrics =
            new string[] { L.T("combat.win_rate"),  L.T("combat.hp_left"),      L.T("combat.time"),
                           L.T("combat.attacks"),   L.T("combat.hit_rate"),     L.T("combat.dodge_rate"),
                           L.T("combat.hp_healed"), L.T("combat.out_of_energy") };
    }
}
}
