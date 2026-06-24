/*
 * 描述：科技树界面模型
 * 作用：承载科技树当前分类状态，并通过 ModelBase 通知视图刷新
 */
public class TechModel : ModelBase<TechModel>
{
    /// <summary>
    /// 科技树分类。
    /// 枚举值与预制体中的按钮/面板命名一一对应：
    /// Res、Arm、Arc。
    /// </summary>
    public enum TechCategory
    {
        Res, // 资源
        Arm, // 军事
        Arc  // 建筑
    }

    /// <summary>
    /// 当前选中的分类，默认显示资源页签。
    /// </summary>
    public TechCategory selectedCategory = TechCategory.Res;

    /// <summary>
    /// 切换当前分类，并通知视图刷新。
    /// </summary>
    public void SelectCategory(TechCategory category)
    {
        selectedCategory = category;
        Update();
    }

    /// <summary>
    /// 主动触发一次界面刷新。
    /// 常用于面板首次打开时，按默认分类刷新 UI。
    /// </summary>
    public void Refresh()
    {
        Update();
    }
}
