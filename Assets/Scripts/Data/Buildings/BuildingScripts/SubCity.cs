using UnityEngine;
using CampSystem;
using MapSystem;

namespace BuildingSystem
{
    public class SubCity : BuildingBase
    {
        public new static readonly BuildingTotalType totalType = BuildingTotalType.城市;
        public SubCity(Camp owner, MapBlock location, int level) : base(BuildingType.副城, location, owner, level, 2, 2)
        {
        }

        public override void OnBuilt()
        {
            base.OnBuilt();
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
