using BalanceSystem;
using CampSystem;
using MapSystem;

namespace UnitSystem
{
    /// <summary>
    /// 远程兵种：使用平衡表中的基础数值模板。
    /// </summary>
    public class FarCombatUnit : UnitBase
    {
        private static readonly UnitBalanceData Data = BalanceTables.GetUnitBalanceData(UnitArchetype.FarCombat);

        protected override int BaseHP => Data.baseHp;
        protected override int BaseAtk => Data.baseAtk;
        protected override int BaseMovementCost => Data.baseMovementCost;
        protected override int BaseAtkRange => Data.baseAtkRange;
        protected override int BaseVisionRange => Data.baseVisionRange;

        public FarCombatUnit(MapBlock location, Camp camp) : base(location, camp)
        {
            type = UnitType.远程;
        }

        public override void OnCreate()
        {
            base.OnCreate();
        }
    }
}
