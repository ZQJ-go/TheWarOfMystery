namespace BuffSystem
{
    public class 兽人效果: BuffBase, IEffectOnMove, IEffectOnAtk
    {
        public new string buffName = "兽人效果";
        public int OnCalcAtk(int basicAtk)
        {
            return basicAtk;
        }

        public int OnCalcAtk(int basicAtk, MapSystem.MapBlock block)
        {
            // 统一兵种参数：兽人取消地形攻击加成。
            return basicAtk;
        }

        public int OnCalcMovementCost(int basicMovementCost, MapSystem.MapBlock block)
        {
            // 统一兵种参数：兽人取消地形移动减免。
            return basicMovementCost;
        }
    }
}
