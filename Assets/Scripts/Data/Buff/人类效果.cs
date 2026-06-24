namespace BuffSystem
{
    /*
     * 描述：人类效果接口
     * 作者：sine5RAD
     */
    public class 人类效果: BuffBase, IEffectOnMaxHp, IEffectOnBuild
    {
        public new string buffName = "人类效果";
        public int OnCalcMaxHp(int basicMaxHp)
        {
            // 统一兵种参数：人类不再额外修改单位生命。
            return basicMaxHp;
        }

        public int OnCalcOriginUnitNum(int basicOriginUnitNum)
        {
            return basicOriginUnitNum + 1;
        }
    }
}
