using CampSystem;
using MapSystem;
using UnityEngine;
using UnitSystem;
using System.Collections.Generic;

namespace BuildingSystem
{
    public class MainCity : BuildingBase
    {
        public new static readonly BuildingTotalType totalType = BuildingTotalType.城市;
        public MainCity(Camp owner,MapBlock location, int level) : base(BuildingType.主城, location, owner, level, 2, 2)
        {
            
        }

        public override void OnBuilt()
        {
            base.OnBuilt();
        }
        public override void OnTurnEnd()
        {
            base.OnTurnEnd();
        }

        public override void OnTurnStart()
        {
            base.OnTurnStart();
        }

        public override void OnUpgraded()
        {
        }
    }
}
