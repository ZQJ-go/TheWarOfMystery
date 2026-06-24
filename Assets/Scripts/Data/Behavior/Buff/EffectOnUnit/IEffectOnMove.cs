namespace BuffSystem
{
    /* 
     * 描述：移动时效果接口
     * 作者：sine5RAD
     */
    public interface IEffectOnMove
    {
        public int OnCalcMovementCost(int basicMovementCost, MapSystem.MapBlock block);
    }

}