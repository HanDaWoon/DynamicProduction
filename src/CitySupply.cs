using System;
using System.Collections.Generic;
using Game.Economy;
using Game.Prefabs;
using Game.Simulation;
using Unity.Entities;
using Consumer = Game.Simulation.CityProductionStatisticSystem.CityResourceUsage.Consumer;

namespace DynamicProduction
{
    internal sealed class CitySupply
    {
        private readonly CityProductionStatisticSystem statistics;
        private readonly ResourceSystem resources;
        private readonly PrefabSystem prefabs;

        public CitySupply(World world)
        {
            statistics = world.GetOrCreateSystemManaged<CityProductionStatisticSystem>();
            resources = world.GetOrCreateSystemManaged<ResourceSystem>();
            prefabs = world.GetOrCreateSystemManaged<PrefabSystem>();
        }

        public bool TryRead(Dictionary<Resource, (long Production, long Consumption)> output)
        {
            output.Clear();
            // The simulation publishes these snapshots on the main thread before scheduling
            // its next statistics jobs. Read synchronously without retaining the native arrays.
            var chains = statistics.GetConsumptionProductions();
            var usages = statistics.GetCityResourceUsages();
            if (!chains.IsCreated || !usages.IsCreated ||
                chains.Length != EconomyUtils.ResourceCount || usages.Length != chains.Length)
                return false;

            var resourcePrefabs = resources.GetPrefabs();
            for (int index = 0; index < chains.Length; index++)
            {
                var resource = EconomyUtils.GetResource(index);
                var entity = resourcePrefabs[resource];
                if (entity == Entity.Null || !prefabs.TryGetPrefab(entity, out ResourcePrefab prefab))
                    continue;

                var chain = chains[index];
                var usage = usages[index];
                long consumption = Math.Abs((long)chain.x) + Math.Abs((long)usage.m_ServiceUpkeep);
                if (prefab.TryGet(out UIProductionLinks links) && links.m_FinalConsumers != null)
                {
                    foreach (var link in links.m_FinalConsumers)
                    {
                        if (link != null)
                            consumption += Math.Abs((long)usage[GetFinalConsumer(link.m_Type)]);
                    }
                }
                output[resource] = (chain.y, consumption);
            }
            return output.Count != 0;
        }

        // Match the game's production panel mapping from resource prefab links to usage buckets.
        private static Consumer GetFinalConsumer(ProductionChainActorType type)
        {
            switch (type)
            {
                case ProductionChainActorType.Upkeep: return Consumer.LevelUp;
                case ProductionChainActorType.Industry: return Consumer.Industrial;
                case ProductionChainActorType.Offices: return Consumer.Office;
                case ProductionChainActorType.Commerce: return Consumer.Commercial;
                case ProductionChainActorType.Heating: return Consumer.Heating;
                case ProductionChainActorType.Consumers: return Consumer.Citizens;
                default: return Consumer.Retail;
            }
        }
    }
}
