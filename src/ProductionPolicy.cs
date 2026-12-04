using System;
using System.Collections.Generic;
using Game.Economy;

namespace DynamicProduction
{
    internal sealed class ProductionPolicy
    {
        // The order of the ten recipes and the final industry slot is also the v1 save layout.
        internal static readonly Resource[] Extracted = {
            Resource.Ore, Resource.Coal, Resource.Stone, Resource.Oil, Resource.Grain,
            Resource.Vegetables, Resource.Livestock, Resource.Cotton, Resource.Fish, Resource.Wood
        };
        private static readonly Resource[] Manufactured = {
            Resource.ConvenienceFood, Resource.Food, Resource.Timber, Resource.Paper, Resource.Furniture,
            Resource.Vehicles, Resource.Petrochemicals, Resource.Plastics, Resource.Metals, Resource.Electronics,
            Resource.Software, Resource.Steel, Resource.Minerals, Resource.Concrete, Resource.Machinery,
            Resource.Chemicals, Resource.Pharmaceuticals, Resource.Beverages, Resource.Textiles,
            Resource.Telecom, Resource.Financial, Resource.Media
        };
        internal const int SamplesPerDecision = 8;
        internal readonly float[] Multipliers = new float[Extracted.Length + 1];
        internal readonly float[] ManualMultipliers = new float[Extracted.Length + 1];
        internal readonly long[] Production = new long[Extracted.Length + 1];
        internal readonly long[] Consumption = new long[Extracted.Length + 1];
        internal int Samples;

        internal ProductionPolicy() { Reset(); }

        internal void Reset()
        {
            for (int i = 0; i < Multipliers.Length; ++i) Multipliers[i] = 1f;
            Array.Clear(ManualMultipliers, 0, ManualMultipliers.Length);
            ClearWindow();
        }

        internal float GetTarget(int slot)
        {
            return ManualMultipliers[slot] == 0f ? Multipliers[slot] : ManualMultipliers[slot];
        }

        // Zero selects automatic control. Return true only when the stored selection changes.
        internal bool SetManual(int slot, float value)
        {
            if (slot < 0 || slot >= ManualMultipliers.Length || float.IsNaN(value) || float.IsInfinity(value))
                return false;

            if (value != 0f)
            {
                float clamped = Math.Max(1f, Math.Min(5f, value));
                value = (float)Math.Round(clamped * 4f, MidpointRounding.AwayFromZero) * 0.25f;
            }
            float previous = ManualMultipliers[slot];
            if (previous == value) return false;
            if (value == 0f) Multipliers[slot] = previous;
            ManualMultipliers[slot] = value;
            return true;
        }

        private void ClearWindow()
        {
            Array.Clear(Production, 0, Production.Length);
            Array.Clear(Consumption, 0, Consumption.Length);
            Samples = 0;
        }

        // Zero local output cannot be fixed by raising a recipe multiplier. As demand or
        // local producers disappear, unwind any old boost gradually.
        internal static float NextMultiplier(float current, long production, long consumption)
        {
            if (production <= 0 || consumption <= 0 || production >= consumption * 1.2d)
                return Math.Max(1f, current - 0.25f);
            if (production < consumption * 0.9d)
                return Math.Min(5f, current + 0.25f);
            return current;
        }

        internal static void ReadRates(Dictionary<Resource, (long Production, long Consumption)> rates,
            long[] lastProduction, long[] lastConsumption)
        {
            for (int i = 0; i < Extracted.Length; ++i)
            {
                rates.TryGetValue(Extracted[i], out var rate);
                lastProduction[i] = rate.Production;
                lastConsumption[i] = rate.Consumption;
            }
            int industry = Extracted.Length;
            lastProduction[industry] = 0;
            lastConsumption[industry] = 0;
            foreach (var resource in Manufactured)
            {
                if (!rates.TryGetValue(resource, out var rate) || rate.Production <= 0) continue;
                // One efficiency setting controls the whole sector. Compare goods made
                // locally that have a domestic market; imports-only goods cannot respond.
                if (rate.Consumption <= 0) continue;
                lastProduction[industry] += rate.Production;
                lastConsumption[industry] += rate.Consumption;
            }
        }

        internal void Observe(Dictionary<Resource, (long Production, long Consumption)> rates,
            long[] lastProduction, long[] lastConsumption)
        {
            ReadRates(rates, lastProduction, lastConsumption);
            for (int i = 0; i < Multipliers.Length; ++i)
            {
                Production[i] += lastProduction[i];
                Consumption[i] += lastConsumption[i];
            }
            if (++Samples < SamplesPerDecision) return;
            // All slots observe the same six hours. A released slot resumes at the next
            // shared decision, using its last manual target and the complete sample window.
            for (int i = 0; i < Multipliers.Length; ++i)
            {
                if (ManualMultipliers[i] == 0f)
                    Multipliers[i] = NextMultiplier(Multipliers[i], Production[i], Consumption[i]);
            }
            ClearWindow();
        }
    }
}
