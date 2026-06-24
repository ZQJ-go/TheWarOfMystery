using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/*
 * 描述：科技树界面视图
 * 作用：
 * 1. 定义科技树面板的资源路径
 * 2. 缓存分类按钮与分类面板引用
 * 3. 根据模型状态切换面板显示与按钮高亮
 */
public class TechView : BasePanel
{
    private static readonly string _name = "TechView";
    private static readonly string _path = "Prefabs/Panels/GameScene/TechView/TechView";
    public static new UIType uiType = new(_name, _path);

    public TechView(UIType uiType) : base(uiType)
    {
    }

    private readonly Dictionary<TechModel.TechCategory, Button> _categoryButtons = new();
    private readonly Dictionary<TechModel.TechCategory, GameObject> _categoryPanels = new();

    // 普通/高亮状态颜色，可按你的美术方案继续调整。
    private readonly Color _normalButtonColor = Color.white;
    private readonly Color _selectedButtonColor = new Color(1f, 0.93f, 0.6f, 1f);
    private readonly Color _normalTextColor = new Color(0.35f, 0.35f, 0.35f, 1f);
    private readonly Color _selectedTextColor = new Color(0.1f, 0.1f, 0.1f, 1f);

    public override void OnStart()
    {
        base.OnStart();

        // 缓存四个分类按钮 + 四个分类面板的引用。
        CacheCategoryReferences();
    }

    /// <summary>
    /// 读取并缓存分类相关节点引用。
    /// 这里的命名与 TechView.prefab 保持一致：
    /// 按钮：Res/Arm/Arc
    /// 面板：ResPanel/ArmPanel/ArcPanel
    /// </summary>
    private void CacheCategoryReferences()
    {
        _categoryButtons.Clear();
        _categoryPanels.Clear();

        AddCategoryReference(TechModel.TechCategory.Res, "Res", "ResPanel");
        AddCategoryReference(TechModel.TechCategory.Arm, "Arm", "ArmPanel");
        AddCategoryReference(TechModel.TechCategory.Arc, "Arc", "ArcPanel");
    }

    /// <summary>
    /// 添加单个分类的按钮与面板引用。
    /// </summary>
    private void AddCategoryReference(TechModel.TechCategory category, string buttonName, string panelName)
    {
        // 这里使用“包含未激活物体”的查找方式。
        // 原有 UIMethods.Get/FindObjectInChildren 默认只查激活节点，
        // 但分类面板通常会预先设为非激活，导致查找失败。
        Button button = GetComponentInChildrenIncludeInactive<Button>(activeObj, buttonName);
        GameObject panel = FindObjectInChildrenIncludeInactive(activeObj, panelName);

        if (button != null)
        {
            _categoryButtons[category] = button;
        }

        if (panel != null)
        {
            _categoryPanels[category] = panel;
        }
    }

    /// <summary>
    /// 在子节点中查找指定名称的 GameObject（包含未激活节点）。
    /// </summary>
    private GameObject FindObjectInChildrenIncludeInactive(GameObject parent, string name)
    {
        if (parent == null)
        {
            return null;
        }

        Transform[] transforms = parent.GetComponentsInChildren<Transform>(true);
        foreach (Transform transform in transforms)
        {
            if (transform.gameObject.name == name)
            {
                return transform.gameObject;
            }
        }

        Debug.LogError($"Panel \"{parent.name}\" 不包含 \"{name}\"（已尝试包含未激活节点进行查找）");
        return null;
    }

    /// <summary>
    /// 在子节点中查找指定名称的组件（包含未激活节点）。
    /// </summary>
    private T GetComponentInChildrenIncludeInactive<T>(GameObject parent, string name) where T : Component
    {
        GameObject target = FindObjectInChildrenIncludeInactive(parent, name);
        if (target == null)
        {
            return null;
        }

        T component = target.GetComponent<T>();
        if (component == null)
        {
            Debug.LogError($"{target.name} 不包含 {typeof(T)}");
            return null;
        }

        return component;
    }

    /// <summary>
    /// 提供给控制器获取分类按钮引用，用于绑定点击事件。
    /// </summary>
    public Button GetCategoryButton(TechModel.TechCategory category)
    {
        if (_categoryButtons.TryGetValue(category, out Button button))
        {
            return button;
        }

        return null;
    }

    /// <summary>
    /// 刷新科技树界面。
    /// 按当前分类显示对应面板，并同步按钮高亮状态。
    /// </summary>
    public void UpdateView(TechModel model)
    {
        if (model == null || activeObj == null)
        {
            return;
        }

        ApplyCategory(model.selectedCategory);
    }

    /// <summary>
    /// 应用当前分类：只显示目标面板，并高亮当前按钮。
    /// </summary>
    private void ApplyCategory(TechModel.TechCategory category)
    {
        foreach (var pair in _categoryPanels)
        {
            bool isCurrent = pair.Key == category;
            pair.Value.SetActive(isCurrent);
        }

        foreach (var pair in _categoryButtons)
        {
            bool isCurrent = pair.Key == category;
            SetCategoryButtonHighlight(pair.Value, isCurrent);
        }
    }

    /// <summary>
    /// 设置分类按钮高亮样式（按钮底色 + 文本颜色）。
    /// </summary>
    private void SetCategoryButtonHighlight(Button button, bool isSelected)
    {
        if (button == null)
        {
            return;
        }

        Color targetButtonColor = isSelected ? _selectedButtonColor : _normalButtonColor;
        Color targetTextColor = isSelected ? _selectedTextColor : _normalTextColor;

        // 保证未按下时也持续显示高亮颜色。
        ColorBlock colors = button.colors;
        colors.normalColor = targetButtonColor;
        colors.highlightedColor = targetButtonColor;
        colors.selectedColor = targetButtonColor;
        button.colors = colors;

        if (button.targetGraphic != null)
        {
            button.targetGraphic.color = targetButtonColor;
        }

        TextMeshProUGUI text = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (text != null)
        {
            text.color = targetTextColor;
        }
        else
        {
            // 兼容旧版 UGUI Text 文本组件。
            Text legacyText = button.GetComponentInChildren<Text>(true);
            if (legacyText != null)
            {
                legacyText.color = targetTextColor;
            }
        }
    }
}
