using System;
using System.Collections.Generic;
using Game.Economy;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;

namespace DynamicProduction
{
    internal sealed class ProductionModifiers
    {
        private struct RecipeChange
        {
            public Resource Resource;
            public int Original;
            public int Applied;
        }

        private struct EfficiencyChange
        {
            public float Original;
            public float Applied;
        }

        private readonly Dictionary<Entity, RecipeChange> recipes = new Dictionary<Entity, RecipeChange>();
        private readonly Dictionary<Entity, EfficiencyChange> efficiencies = new Dictionary<Entity, EfficiencyChange>();
        private readonly HashSet<Entity> contested = new HashSet<Entity>();
        private readonly Dictionary<Resource, float?> effective = new Dictionary<Resource, float?>();
        private World world;

        public float? EffectiveMultiplier(Resource resource)
        {
            return effective.TryGetValue(resource, out var value) ? value : null;
        }

        public void Apply(EntityManager manager, IReadOnlyDictionary<Resource, float> extraction, float industry)
        {
            if (world != manager.World)
            {
                if (world != null && world.IsCreated)
                    Restore(world.EntityManager);
                Clear();
                world = manager.World;
            }

            effective.Clear();
            var prefabs = world.GetExistingSystemManaged<PrefabSystem>();
            if (prefabs == null)
                return;

            using (var query = manager.CreateEntityQuery(ComponentType.ReadOnly<PrefabData>(),
                       ComponentType.ReadOnly<ExtractorCompanyData>(), ComponentType.ReadWrite<IndustrialProcessData>()))
            using (var entities = query.ToEntityArray(Allocator.Temp))
            {
                foreach (var entity in entities)
                {
                    var data = manager.GetComponentData<IndustrialProcessData>(entity);
                    var resource = data.m_Output.m_Resource;
                    if (resource != Resource.NoResource)
                        RecordEffective(resource, ApplyRecipe(manager, prefabs, entity, data, extraction));
                }
            }

            using (var query = manager.CreateEntityQuery(ComponentType.ReadOnly<PrefabData>(),
                       ComponentType.ReadWrite<EconomyParameterData>()))
            using (var entities = query.ToEntityArray(Allocator.Temp))
            {
                foreach (var entity in entities)
                    RecordEffective(Resource.NoResource, ApplyIndustry(manager, prefabs, entity, industry));
            }
        }

        private float? ApplyRecipe(EntityManager manager, PrefabSystem prefabs, Entity entity,
            IndustrialProcessData data, IReadOnlyDictionary<Resource, float> extraction)
        {
            if (contested.Contains(entity) || !prefabs.TryGetPrefab(entity, out CompanyPrefab prefab) ||
                !prefab.TryGet(out ProcessingCompany processing))
                return null;

            var source = processing.process.m_Output;
            var resource = data.m_Output.m_Resource;
            if (source.m_Amount <= 0 || resource != EconomyUtils.GetResource(source.m_Resource))
                return null;

            bool owned = recipes.TryGetValue(entity, out var change);
            int expected = owned ? change.Applied : source.m_Amount;
            if (data.m_Output.m_Amount != expected ||
                (owned && (change.Resource != resource || change.Original != source.m_Amount)))
            {
                // Another writer owns this recipe. Leave it alone for the rest of the session.
                recipes.Remove(entity);
                contested.Add(entity);
                return null;
            }

            float factor = 1f;
            if (extraction != null && extraction.TryGetValue(resource, out float requested) && PositiveFinite(requested))
                factor = requested;
            double rounded = Math.Round((double)source.m_Amount * factor, MidpointRounding.AwayFromZero);
            int amount = (int)Math.Max(1d, Math.Min(int.MaxValue, rounded));
            if (data.m_Output.m_Amount != amount)
            {
                data.m_Output.m_Amount = amount;
                manager.SetComponentData(entity, data);
                if (amount == source.m_Amount)
                    recipes.Remove(entity);
                else
                    recipes[entity] = new RecipeChange { Resource = resource, Original = source.m_Amount, Applied = amount };
            }
            return (float)amount / source.m_Amount;
        }

        private float? ApplyIndustry(EntityManager manager, PrefabSystem prefabs, Entity entity, float factor)
        {
            if (contested.Contains(entity) || !prefabs.TryGetPrefab(entity, out EconomyPrefab prefab))
                return null;

            var data = manager.GetComponentData<EconomyParameterData>(entity);
            float original = prefab.m_IndustrialEfficiency;
            if (!PositiveFinite(original))
                return null;
            bool owned = efficiencies.TryGetValue(entity, out var change);
            if (data.m_IndustrialEfficiency != (owned ? change.Applied : original) ||
                (owned && change.Original != original))
            {
                efficiencies.Remove(entity);
                contested.Add(entity);
                return null;
            }

            float target = original * (PositiveFinite(factor) ? factor : 1f);
            if (PositiveFinite(target) && data.m_IndustrialEfficiency != target)
            {
                data.m_IndustrialEfficiency = target;
                manager.SetComponentData(entity, data);
                if (target == original)
                    efficiencies.Remove(entity);
                else
                    efficiencies[entity] = new EfficiencyChange { Original = original, Applied = target };
            }
            return data.m_IndustrialEfficiency / original;
        }

        private void RecordEffective(Resource resource, float? value)
        {
            if (effective.TryGetValue(resource, out var previous) && previous != value)
                value = null;
            effective[resource] = value;
        }

        public void Restore(EntityManager manager)
        {
            if (manager.World != world)
                return;

            foreach (var pair in recipes)
            {
                if (!manager.Exists(pair.Key) || !manager.HasComponent<IndustrialProcessData>(pair.Key))
                    continue;
                var data = manager.GetComponentData<IndustrialProcessData>(pair.Key);
                if (data.m_Output.m_Resource == pair.Value.Resource && data.m_Output.m_Amount == pair.Value.Applied)
                {
                    data.m_Output.m_Amount = pair.Value.Original;
                    manager.SetComponentData(pair.Key, data);
                }
            }
            foreach (var pair in efficiencies)
            {
                if (!manager.Exists(pair.Key) || !manager.HasComponent<EconomyParameterData>(pair.Key))
                    continue;
                var data = manager.GetComponentData<EconomyParameterData>(pair.Key);
                if (data.m_IndustrialEfficiency == pair.Value.Applied)
                {
                    data.m_IndustrialEfficiency = pair.Value.Original;
                    manager.SetComponentData(pair.Key, data);
                }
            }
            Clear();
        }

        private void Clear()
        {
            recipes.Clear();
            efficiencies.Clear();
            contested.Clear();
            effective.Clear();
            world = null;
        }

        private static bool PositiveFinite(float value) => value > 0f && !float.IsInfinity(value);
    }
}
