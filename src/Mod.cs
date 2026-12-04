using System.Reflection;
using Game;
using Game.Modding;
using Unity.Entities;
using UnityEngine;

[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace DynamicProduction
{
    public sealed class Mod : IMod
    {
        public void OnLoad(UpdateSystem updates)
        {
            updates.UpdateAt<DynamicProductionSystem>(SystemUpdatePhase.GameSimulation);
            updates.UpdateAt<ProductionStatusUISystem>(SystemUpdatePhase.UIUpdate);
            Debug.Log("[DynamicProduction] Loaded v1.2.0.");
        }

        public void OnDispose()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world != null && world.IsCreated)
                world.GetExistingSystemManaged<DynamicProductionSystem>()?.StopAdjusting();
        }
    }
}
