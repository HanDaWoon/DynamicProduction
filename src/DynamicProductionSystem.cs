using System;
using System.Collections.Generic;
using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using Game;
using Game.Economy;
using Game.SceneFlow;
using Game.Simulation;
using UnityEngine;

namespace DynamicProduction
{
    public sealed partial class DynamicProductionSystem : GameSystemBase, IDefaultSerializable
    {
        private readonly ProductionPolicy policy = new ProductionPolicy();
        private readonly ProductionModifiers modifiers = new ProductionModifiers();
        private readonly Dictionary<Resource, (long Production, long Consumption)> rates =
            new Dictionary<Resource, (long, long)>();
        private readonly Dictionary<Resource, float> extraction = new Dictionary<Resource, float>();
        private readonly long[] lastProduction = new long[ProductionPolicy.Extracted.Length + 1];
        private readonly long[] lastConsumption = new long[ProductionPolicy.Extracted.Length + 1];
        private CitySupply supply;
        private SimulationSystem simulation;
        private bool cityLoaded, conflict, ready, hasSample;
        private uint lastSampleFrame;

        // The native production statistics system publishes 32 snapshots per simulation day.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => TimeSystem.kTicksPerDay / 32;
        public override int GetUpdateOffset(SystemUpdatePhase phase) => 16;

        protected override void OnCreate()
        {
            base.OnCreate();
            supply = new CitySupply(World);
            simulation = World.GetOrCreateSystemManaged<SimulationSystem>();
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            StopAdjusting();
            SetDefaults(default);
            base.OnGamePreload(purpose, mode);
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            cityLoaded = mode == GameMode.Game;
            if (!cityLoaded) return;
            foreach (var mod in GameManager.instance.modManager)
            {
                if (mod.isLoaded && mod.assemblyFullName != null &&
                    mod.assemblyFullName.StartsWith("产能大师,", StringComparison.Ordinal))
                {
                    conflict = true;
                    Debug.LogWarning("[DynamicProduction] Production Master is loaded; automatic adjustments are suspended.");
                    return;
                }
            }
            ApplyMultipliers();
            if (supply.TryRead(rates))
            {
                ProductionPolicy.ReadRates(rates, lastProduction, lastConsumption);
                ready = true;
            }
            int recipes = 0;
            foreach (var resource in ProductionPolicy.Extracted)
                if (modifiers.EffectiveMultiplier(resource).HasValue) ++recipes;
            Debug.Log($"[DynamicProduction] City ready. Resolved {recipes} extraction resources; " +
                $"industry efficiency {modifiers.EffectiveMultiplier(Resource.NoResource)}x; " +
                $"city statistics available: {ready}.");
        }

        protected override void OnUpdate()
        {
            if (!cityLoaded || conflict) return;
            uint frame = simulation.frameIndex;
            if ((hasSample && frame == lastSampleFrame) || !supply.TryRead(rates)) return;
            hasSample = true;
            lastSampleFrame = frame;
            policy.Observe(rates, lastProduction, lastConsumption);
            if (policy.Samples == 0)
            {
                Debug.Log($"[DynamicProduction] Evaluated {ProductionPolicy.SamplesPerDecision} city production samples at frame {frame}.");
                for (int i = 0; i < ProductionPolicy.Extracted.Length; ++i)
                {
                    var resource = ProductionPolicy.Extracted[i];
                    float target = policy.GetTarget(i);
                    if (extraction.TryGetValue(resource, out float previous) && previous != target)
                        Debug.Log($"[DynamicProduction] {resource}: {previous}x -> {target}x.");
                }
                var industry = modifiers.EffectiveMultiplier(Resource.NoResource);
                float industryTarget = policy.GetTarget(ProductionPolicy.Extracted.Length);
                if (industry.HasValue && industry.Value != industryTarget)
                    Debug.Log($"[DynamicProduction] Industry target: {industryTarget}x.");
            }
            ApplyMultipliers();
            if (!ready)
                Debug.Log("[DynamicProduction] Received city production and consumption statistics.");
            ready = true;
        }

        private void ApplyMultipliers()
        {
            for (int i = 0; i < ProductionPolicy.Extracted.Length; ++i)
                extraction[ProductionPolicy.Extracted[i]] = policy.GetTarget(i);
            modifiers.Apply(EntityManager, extraction, policy.GetTarget(ProductionPolicy.Extracted.Length));
        }

        internal void SetManual(string id, float value)
        {
            if (!cityLoaded || conflict) return;
            int index = id == "Industry" ? ProductionPolicy.Extracted.Length :
                Array.FindIndex(ProductionPolicy.Extracted, resource => resource.ToString() == id);
            if (index < 0 || !policy.SetManual(index, value)) return;

            ApplyMultipliers();
            var resourceId = index == ProductionPolicy.Extracted.Length ? Resource.NoResource : ProductionPolicy.Extracted[index];
            string mode = policy.ManualMultipliers[index] == 0f ? "automatic" : "manual";
            Debug.Log($"[DynamicProduction] {id} {mode}; target {policy.GetTarget(index)}x, effective {modifiers.EffectiveMultiplier(resourceId)}x.");
        }

        internal void StopAdjusting()
        {
            cityLoaded = ready = conflict = false;
            if (World != null && World.IsCreated) modifiers.Restore(EntityManager);
        }

        protected override void OnDestroy()
        {
            StopAdjusting();
            base.OnDestroy();
        }

        public void SetDefaults(Context context)
        {
            policy.Reset();
            hasSample = ready = false;
            lastSampleFrame = 0;
            Array.Clear(lastProduction, 0, lastProduction.Length);
            Array.Clear(lastConsumption, 0, lastConsumption.Length);
        }

        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            writer.Write(2);
            writer.Write(hasSample);
            writer.Write(lastSampleFrame);
            writer.Write(policy.Samples);
            for (int i = 0; i < policy.Multipliers.Length; ++i)
            {
                writer.Write(policy.Multipliers[i]);
                writer.Write(policy.Production[i]);
                writer.Write(policy.Consumption[i]);
            }
            foreach (float manual in policy.ManualMultipliers) writer.Write(manual);
        }

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            SetDefaults(default);
            reader.Read(out int version);
            if (version != 1 && version != 2) throw new NotSupportedException("Unknown DynamicProduction save version " + version);
            reader.Read(out hasSample);
            reader.Read(out lastSampleFrame);
            reader.Read(out policy.Samples);
            for (int i = 0; i < policy.Multipliers.Length; ++i)
            {
                reader.Read(out policy.Multipliers[i]);
                reader.Read(out policy.Production[i]);
                reader.Read(out policy.Consumption[i]);
            }
            if (version == 2)
                for (int i = 0; i < policy.ManualMultipliers.Length; ++i)
                    reader.Read(out policy.ManualMultipliers[i]);
        }

        internal void WriteStatus(IJsonWriter writer)
        {
            writer.TypeBegin("DynamicProduction.Status");
            writer.PropertyName("ready"); writer.Write(ready);
            writer.PropertyName("conflict"); writer.Write(conflict);
            writer.PropertyName("rows"); writer.ArrayBegin((uint)policy.Multipliers.Length);
            for (int i = 0; i < policy.Multipliers.Length; ++i)
            {
                bool industry = i == ProductionPolicy.Extracted.Length;
                var resource = industry ? Resource.NoResource : ProductionPolicy.Extracted[i];
                writer.TypeBegin("DynamicProduction.Row");
                writer.PropertyName("id"); writer.Write(industry ? "Industry" : resource.ToString());
                writer.PropertyName("manual"); writer.Write(policy.ManualMultipliers[i] > 0f);
                writer.PropertyName("multiplier"); writer.Write(policy.GetTarget(i));
                writer.PropertyName("effective");
                float? effective = modifiers.EffectiveMultiplier(resource);
                if (effective.HasValue) writer.Write(effective.Value); else writer.WriteNull();
                writer.PropertyName("production"); writer.Write((double)lastProduction[i]);
                writer.PropertyName("consumption"); writer.Write((double)lastConsumption[i]);
                writer.TypeEnd();
            }
            writer.ArrayEnd();
            writer.TypeEnd();
        }
    }
}
