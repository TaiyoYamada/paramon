using System;
using System.Collections.Generic;

namespace Paramon.Battle
{
public enum AgentAction
{
    Approach,
    Retreat,
    Side,
    Attack,
    Power,
    Dodge,
    Guard,
    Refill
}

public enum RewardEvent
{
    Hit,
    Miss,
    Dodge,
    Block,
    DamageTaken,
    EnergyDepleted
}

[Serializable]
public sealed class Decision
{
    public int Tick, Mask;
    public AgentAction Action;
    public float[] Q;
}

public sealed class Dqn
{
    public const int InputCount = 20, ActionCount = 8, RewardCount = 6;
    private const int HiddenCount = 24, SecondCount = 16;
    private const int SecondStart = HiddenCount * (InputCount + 1);
    private const int OutputStart = SecondStart + SecondCount * (HiddenCount + 1);
    public const int WeightCount = OutputStart + ActionCount * (SecondCount + 1);
    private const int BatchSize = 12, ReplayCapacity = 2048, UpdateInterval = 8, TargetInterval = 32;
    private const float TickDiscount = 0.99f, LearningRate = 0.002f;

    private struct Transition
    {
        public float[] State;
        public int Action;
        public float Reward;
        public float[] NextState;
        public int NextMask;
        public float Discount;
    }

    private readonly Random random;
    private readonly int[] rewards;
    private readonly Transition[] replay = new Transition[ReplayCapacity];
    private readonly float[] target;
    private readonly float[] gradient = new float[WeightCount];
    private readonly float[] hidden = new float[HiddenCount];
    private readonly float[] second = new float[SecondCount];
    private readonly float[] hiddenGradient = new float[HiddenCount];
    private readonly float[] values = new float[ActionCount];
    private int replayIndex, replayCount, transitions, updates;
    private float[] previousState;
    private int previousTick, previousAction;
    private float previousReward;

    public float[] Weights { get; }
    public float Epsilon { get; private set; }
    public float Loss { get; private set; }
    public int[] Counts { get; } = new int[RewardCount];
    public float Score { get; private set; }
    private readonly List<(int Tick, RewardEvent Kind, int Count, int Points)> rewardEvents =
        new List<(int Tick, RewardEvent Kind, int Count, int Points)>();
    public IReadOnlyList<(int Tick, RewardEvent Kind, int Count, int Points)> RewardEvents => rewardEvents;

    public Dqn(int seed, int[] rewards, float[] prior = null)
    {
        if (rewards.Length != RewardCount)
            throw new ArgumentException(nameof(rewards));
        random = new Random(seed);
        this.rewards = (int[])rewards.Clone();
        if (prior == null)
        {
            Weights = new float[WeightCount];
            for (int offset = 0; offset < SecondStart; offset += InputCount + 1)
                InitializeRow(offset, InputCount);
            for (int offset = SecondStart; offset < OutputStart; offset += HiddenCount + 1)
                InitializeRow(offset, HiddenCount);
            for (int offset = OutputStart; offset < WeightCount; offset += SecondCount + 1)
                InitializeRow(offset, SecondCount);
        }
        else
        {
            if (!ValidWeights(prior))
                throw new ArgumentException(nameof(prior));
            Weights = (float[])prior.Clone();
        }
        target = (float[])Weights.Clone();
    }

    internal static bool ValidWeights(float[] weights) => weights?.Length == WeightCount
                                                          && Array.TrueForAll(weights,
                                                                              weight => weight >= -16f &&
                                                                                        weight <= 16f);

    private void InitializeRow(int offset, int fanIn)
    {
        double scale = Math.Sqrt(6.0 / fanIn);
        for (int input = 0; input < fanIn; input++)
            Weights[offset + input] = (float)((random.NextDouble() * 2.0 - 1.0) * scale);
    }

    public void Begin(int episode, int total)
    {
        Array.Clear(Counts, 0, Counts.Length);
        rewardEvents.Clear();
        Score = 0;
        previousState = null;
        float progress = episode / (float)Math.Max(1, total - 1);
        Epsilon = 0.8f - 0.7f * Math.Min(1f, progress);
    }

    public Decision Choose(int tick, float[] state, int mask)
    {
        SaveTransition(tick, state, mask);
        var decision = Evaluate(Weights, tick, state, mask);
        if (random.NextDouble() < Epsilon)
        {
            int legalCount = 0;
            for (int index = 0; index < ActionCount; index++)
                if ((mask & (1 << index)) != 0)
                    legalCount++;
            int choice = random.Next(legalCount);
            for (int index = 0; index < ActionCount; index++)
            {
                if ((mask & (1 << index)) == 0)
                    continue;
                if (choice-- == 0)
                {
                    decision.Action = (AgentAction)index;
                    break;
                }
            }
        }
        previousState = (float[])state.Clone();
        previousTick = tick;
        previousAction = (int)decision.Action;
        previousReward = 0;
        return decision;
    }

    public void Earn(int tick, RewardEvent reward, int count = 1)
    {
        int index = (int)reward;
        Counts[index] += count;
        float points = (float)rewards[index] * count;
        Score += points;
        if (points != 0)
            rewardEvents.Add((tick, reward, count, (int)points));
        if (previousState != null && points != 0)
            previousReward += points * Discount(tick - previousTick);
    }

    public void Finish(int tick)
    {
        SaveTransition(tick, null, 0);
        previousState = null;
    }

    private static float Discount(int ticks) => (float)Math.Pow(TickDiscount, ticks);

    private void SaveTransition(int tick, float[] state, int mask)
    {
        if (previousState == null)
            return;
        replay[replayIndex] = new Transition {
            State = previousState,   Action = previousAction,
            Reward = previousReward, NextState = state == null ? null : (float[])state.Clone(),
            NextMask = mask,         Discount = Discount(tick - previousTick)
        };
        replayIndex = (replayIndex + 1) % ReplayCapacity;
        replayCount = Math.Min(ReplayCapacity, replayCount + 1);
        transitions++;
        if (replayCount >= BatchSize && transitions % UpdateInterval == 0)
            Learn();
    }

    private void Learn()
    {
        Array.Clear(gradient, 0, gradient.Length);
        float loss = 0;
        for (int sample = 0; sample < BatchSize; sample++)
        {
            Transition item = replay[random.Next(replayCount)];
            float expected = item.Reward;
            if (item.NextState != null)
            {
                Predict(target, item.NextState, hidden, second, values);
                expected += item.Discount * values[Best(values, item.NextMask)];
            }
            Predict(Weights, item.State, hidden, second, values);
            float error = values[item.Action] - expected;
            float magnitude = Math.Abs(error);
            loss += magnitude <= 1 ? 0.5f * error * error : magnitude - 0.5f;
            float slope = Math.Max(-1, Math.Min(1, error));
            int output = OutputStart + item.Action * (SecondCount + 1);
            gradient[output + SecondCount] += slope;
            Array.Clear(hiddenGradient, 0, hiddenGradient.Length);
            for (int node = 0; node < SecondCount; node++)
            {
                gradient[output + node] += slope * second[node];
                if (second[node] <= 0)
                    continue;
                float secondSlope = slope * Weights[output + node];
                int offset = SecondStart + node * (HiddenCount + 1);
                for (int input = 0; input < HiddenCount; input++)
                {
                    gradient[offset + input] += secondSlope * hidden[input];
                    hiddenGradient[input] += secondSlope * Weights[offset + input];
                }
                gradient[offset + HiddenCount] += secondSlope;
            }
            for (int node = 0; node < HiddenCount; node++)
            {
                if (hidden[node] <= 0)
                    continue;
                float hiddenSlope = hiddenGradient[node];
                int offset = node * (InputCount + 1);
                for (int input = 0; input < InputCount; input++)
                    gradient[offset + input] += hiddenSlope * item.State[input];
                gradient[offset + InputCount] += hiddenSlope;
            }
        }
        Loss = loss / BatchSize;
        for (int index = 0; index < WeightCount; index++)
            Weights[index] =
                Math.Max(-16f, Math.Min(16f, Weights[index] - LearningRate * gradient[index] / BatchSize));
        if (++updates % TargetInterval == 0)
            Array.Copy(Weights, target, WeightCount);
    }

    private static void Predict(float[] weights, float[] state, float[] hidden, float[] second,
                                float[] values)
    {
        for (int node = 0; node < HiddenCount; node++)
        {
            int offset = node * (InputCount + 1);
            float sum = weights[offset + InputCount];
            for (int input = 0; input < InputCount; input++)
                sum += state[input] * weights[offset + input];
            hidden[node] = Math.Max(0, sum);
        }
        for (int node = 0; node < SecondCount; node++)
        {
            int offset = SecondStart + node * (HiddenCount + 1);
            float sum = weights[offset + HiddenCount];
            for (int input = 0; input < HiddenCount; input++)
                sum += hidden[input] * weights[offset + input];
            second[node] = Math.Max(0, sum);
        }
        for (int action = 0; action < ActionCount; action++)
        {
            int offset = OutputStart + action * (SecondCount + 1);
            float sum = weights[offset + SecondCount];
            for (int node = 0; node < SecondCount; node++)
                sum += second[node] * weights[offset + node];
            values[action] = sum;
        }
    }

    private static int Best(float[] values, int mask)
    {
        int best = -1;
        for (int action = 0; action < ActionCount; action++)
            if ((mask & (1 << action)) != 0 && (best < 0 || values[action] > values[best]))
                best = action;
        if (best < 0)
            throw new ArgumentOutOfRangeException(nameof(mask));
        return best;
    }

    public static Decision Evaluate(float[] weights, int tick, float[] state, int mask)
    {
        var q = new float[ActionCount];
        Predict(weights, state, new float[HiddenCount], new float[SecondCount], q);
        return new Decision { Tick = tick, Mask = mask, Action = (AgentAction)Best(q, mask), Q = q };
    }

    internal static int LegalMask(int ammo, int maxAmmo, bool canGuard, bool canDodge)
    {
        int mask =
            (1 << (int)AgentAction.Approach) | (1 << (int)AgentAction.Retreat) | (1 << (int)AgentAction.Side);
        if (ammo > 0)
            mask |= 1 << (int)AgentAction.Attack;
        if (ammo >= 2)
            mask |= 1 << (int)AgentAction.Power;
        if (ammo < maxAmmo)
            mask |= 1 << (int)AgentAction.Refill;
        if (canGuard)
            mask |= 1 << (int)AgentAction.Guard;
        if (canDodge)
            mask |= 1 << (int)AgentAction.Dodge;
        return mask;
    }

    public static int[] Personality(float[] weights)
    {
        var totals = new int[6];
        float[] distances = { 2f, 4f, 6f };
        int[] ammoLevels = { 1, 6, 9, BattleSimulation.MaxAmmo };
        int dodgeCost = BattleSimulation.DodgeCost(BattleSettings.Default());
        int situations = 0, threats = 0, opportunities = 0;
        foreach (float distance in distances)
            foreach (int ammo in ammoLevels)
                for (int context = 0; context < 3; context++)
                {
                    var state = new float[InputCount];
                    state[0] = 0.65f;
                    state[1] = 0.7f;
                    state[2] = ammo / (float)BattleSimulation.MaxAmmo;
                    state[3] = context == 2 ? 0 : 0.5f;
                    state[4] = distance / 12;
                    state[5] = context == 1 ? 1 : 0;
                    state[7] = context == 2 ? 1 : 0;
                    state[8] = -distance / 12;
                    state[10] = distance / 12;
                    state[12] = context == 1 ? 0.1f : 0;
                    state[14] = context == 1 ? -1 : 0;
                    state[18] = 0.65f;
                    bool canDodge = ammo >= dodgeCost;
                    state[19] = canDodge ? 1 : 0;
                    int mask = LegalMask(ammo, BattleSimulation.MaxAmmo, true, canDodge);
                    AgentAction action = Evaluate(weights, 0, state, mask).Action;
                    bool attacks = action == AgentAction.Attack || action == AgentAction.Power;
                    bool defends = action == AgentAction.Guard || action == AgentAction.Dodge;
                    if (attacks)
                        totals[0]++;
                    if (context == 1)
                    {
                        threats++;
                        if (defends)
                            totals[1]++;
                    }
                    if (action == AgentAction.Side || action == AgentAction.Dodge)
                        totals[2]++;
                    if (action == AgentAction.Approach || attacks)
                        totals[3]++;
                    if (action == AgentAction.Retreat || action == AgentAction.Guard)
                        totals[4]++;
                    if (context == 2 || (context == 0 && ammo == 1))
                    {
                        opportunities++;
                        if ((context == 2 && attacks) || (context == 0 && action == AgentAction.Refill))
                            totals[5]++;
                    }
                    situations++;
                }
        for (int axis = 0; axis < totals.Length; axis++)
        {
            int samples = axis == 1 ? threats : axis == 5 ? opportunities : situations;
            totals[axis] = (int)Math.Round(100.0 * totals[axis] / samples);
        }
        return totals;
    }
}
}
