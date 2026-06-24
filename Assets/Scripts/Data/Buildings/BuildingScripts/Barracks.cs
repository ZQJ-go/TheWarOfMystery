using CampSystem;
using MapSystem;
using UnityEngine;

namespace BuildingSystem
{
    public class Barracks : BuildingBase
    {
        public new static readonly BuildingTotalType totalType = BuildingTotalType.军事;
        public Barracks(Camp owner, MapBlock location, int level) : base(BuildingType.军营, location, owner, level, 2, 2)
        {
        }

        public override void OnBuilt()
        {
            base.OnBuilt();
            Debug.LogWarning("军营建成了，还没做");
        }

        public override void OnTurnStart()
        {
            base.OnTurnStart();
        }

        public override void OnUpgraded()
        {
            // 升级后的基础属性由 BuildingBase.TryUpgrade 统一处理。
        }
    }
}
