using MapSystem;

namespace BuffSystem
{
    /* 
     * 描述：攻击时效果接口
     * 作者：sine5RAD
     */
    public interface IEffectOnAtk
    {
        public int OnCalcAtk(int basicAtk);
        public int OnCalcAtk(int basicAtk, MapBlock block);
    }

}