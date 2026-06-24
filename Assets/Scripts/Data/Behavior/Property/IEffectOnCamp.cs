namespace PropertySystem
{
    /// <summary>
    /// 具有对阵营产生效果的道具接口
    /// </summary>
    public interface IEffectOnCamp
    {
        void ApplyEffectOnCamp(CampSystem.Camp camp = null); // 对指定阵营应用效果的方法
    }
}