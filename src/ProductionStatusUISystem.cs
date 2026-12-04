using Colossal.UI.Binding;
using Game;
using Game.UI;
using Unity.Entities;

namespace DynamicProduction
{
    public sealed class ProductionStatusUISystem : UISystemBase
    {
        private RawValueBinding status;
        private float nextRefresh;

        public override GameMode gameMode => GameMode.Game;

        protected override void OnCreate()
        {
            base.OnCreate();
            var production = World.GetOrCreateSystemManaged<DynamicProductionSystem>();
            AddBinding(status = new RawValueBinding("DynamicProduction", "status", production.WriteStatus));
            AddBinding(new TriggerBinding<string, float>("DynamicProduction", "setManual", (id, value) =>
            {
                production.SetManual(id, value);
                status.Update();
            }));
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            float now = UnityEngine.Time.unscaledTime;
            if (!status.active || now < nextRefresh) return;
            nextRefresh = now + 1f;
            status.Update();
        }
    }
}
