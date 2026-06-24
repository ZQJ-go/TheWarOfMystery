using BalanceSystem;
using CampSystem;
using MapSystem;

namespace UnitSystem
{
    /// <summary>
    /// 近战兵种：使用平衡表中的基础数值模板。
    /// </summary>
    public class CloseCombatUnit : UnitBase
    {
        private static readonly UnitBalanceData Data = BalanceTables.GetUnitBalanceData(UnitArchetype.CloseCombat);

        protected override int BaseHP => Data.baseHp;
        protected override int BaseAtk => Data.baseAtk;
        protected override int BaseMovementCost => Data.baseMovementCost;
        protected override int BaseAtkRange => Data.baseAtkRange;
        protected override int BaseVisionRange => Data.baseVisionRange;

        public CloseCombatUnit(MapBlock location, Camp camp) : base(location, camp)
        {
            type = UnitType.近战;
        }

        public override void OnCreate()
        {
            base.OnCreate();
        }
    }
}
