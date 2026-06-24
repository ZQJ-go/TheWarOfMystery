using CampSystem;
using MapSystem;
using PropertySystem;

namespace BuffSystem
{
    public class 半神效果 : BuffBase, IEffectOnAtk, IEffectOnStartGame
    {
        public new string buffName = "半神效果";
        public int OnCalcAtk(int basicAtk)
        {
            return basicAtk;
        }

        public int OnCalcAtk(int basicAtk, MapBlock block)
        {
            // 统一兵种参数：半神取消地形攻击加成。
            return basicAtk;
        }

        public void OnStartGame(Camp camp)
        {
            camp.AddProperties(PropertyFactory.Instance.CreateRandomProperty());
        }
    }
}
