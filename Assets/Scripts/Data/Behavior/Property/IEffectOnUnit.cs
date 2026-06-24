using CampSystem;
using UnitSystem;

namespace PropertySystem
{
    /// <summary>
    /// 具有对阵营产生效果的道具接口
    /// </summary>
    public interface IEffectOnUnit
    {
        void ApplyEffectOnUnit(Camp camp, UnitBase unit); // 对指定单位应用效果的方法
    }
}