using CampSystem;
using MapSystem;

namespace PropertySystem
{
    /// <summary>
    /// 具有对阵营产生效果的道具接口
    /// </summary>
    public interface IEffectOnBlock
    {
        void ApplyEffectOnBlock(Camp camp, MapBlock block); // 对指定方块应用效果的方法
    }
}