using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/*
 * 描述：科技树界面控制器
 * 作用：
 * 1. 绑定左侧分类按钮点击事件
 * 2. 驱动模型切换分类，从而刷新面板显示与高亮
 * 3. 绑定关闭按钮与 ESC 快捷关闭
 */
public class TechController : MonoBehaviour
{
    private TechView _view;
    private TechModel _model;
    public Button quit;

    private void Start()
    {
        if (UIManager.Instance.CurrentPanel is TechView techView)
        {
            _view = techView;
            _model = new TechModel();
            _model.AddListener(_view.UpdateView);
            BindCategoryButtons();
            BindQuitButton();

            // 默认显示“资源”分类，并触发首次刷新。
            _model.SelectCategory(TechModel.TechCategory.Res);
        }
        else
        {
            Debug.LogError("当前面板不是 TechView，无法初始化 TechController。");
        }
    }

    /// <summary>
    /// 绑定四个分类按钮点击事件。
    /// </summary>
    private void BindCategoryButtons()
    {
        BindSingleCategoryButton(TechModel.TechCategory.Res, OnResClicked);
        BindSingleCategoryButton(TechModel.TechCategory.Arm, OnArmClicked);
        BindSingleCategoryButton(TechModel.TechCategory.Arc, OnArcClicked);
    }

    /// <summary>
    /// 绑定单个分类按钮。
    /// </summary>
    private void BindSingleCategoryButton(TechModel.TechCategory category, UnityEngine.Events.UnityAction callback)
    {
        Button button = _view.GetCategoryButton(category);
        if (button == null)
        {
            Debug.LogWarning($"未找到分类按钮：{category}，请检查 TechView 预制体节点命名。");
            return;
        }

        button.onClick.RemoveListener(callback);
        button.onClick.AddListener(callback);
    }

    /// <summary>
    /// 绑定关闭按钮（支持 Inspector 直绑与按名字自动查找两种方式）。
    /// </summary>
    private void BindQuitButton()
    {
        // 优先使用 Inspector 绑定；若未绑定，则按名字在当前面板下自动查找 Quit 按钮。
        if (quit == null && _view.activeObj != null)
        {
            quit = UIMethods.Instance.GetComponentInChildren<Button>(_view.activeObj, "Quit");
        }

        if (quit != null)
        {
            quit.onClick.RemoveListener(OnQuitClicked);
            quit.onClick.AddListener(OnQuitClicked);
        }
        else
        {
            Debug.LogWarning("未找到科技树关闭按钮 Quit，请检查 TechView 预制体中的按钮命名或绑定。");
        }
    }

    private void OnDestroy()
    {
        if (_model != null && _view != null)
        {
            _model.RemoveListener(_view.UpdateView);
        }

        if (quit != null)
        {
            quit.onClick.RemoveListener(OnQuitClicked);
        }
    }

    private void Update()
    {
        // 支持按下 ESC 快速关闭科技树界面。
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            OnQuitClicked();
        }
    }

    private void OnQuitClicked()
    {
        UIManager.Instance.Pop();
    }

    // 以下四个回调用于处理左侧分类切换。
    private void OnResClicked()
    {
        _model?.SelectCategory(TechModel.TechCategory.Res);
    }

    private void OnArmClicked()
    {
        _model?.SelectCategory(TechModel.TechCategory.Arm);
    }

    private void OnArcClicked()
    {
        _model?.SelectCategory(TechModel.TechCategory.Arc);
    }
}
