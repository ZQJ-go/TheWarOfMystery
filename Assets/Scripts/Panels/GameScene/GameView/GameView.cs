using System.Collections.Generic;
using CampSystem;
using PropertySystem;
using TMPro;
using TurnSystem;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

public class GameView : BasePanel
{
    public GameViewController _controller;
    private static readonly string _path = "Prefabs/Panels/GameScene/GameView/GameView";
    private static readonly string _name = "GameView";
    public static new UIType uiType = new UIType(_name, _path);

    private static readonly string _propertyBtnPath = "Prefabs/Panels/GameScene/GameView/PropertyBtn";
    private static readonly GameObject _propertyBtnPrefab = Resources.Load<GameObject>(_propertyBtnPath);

    private GameObject _propertyListContent;
    private readonly List<GameObject> _propertyButtons = new();

    private TextMeshProUGUI _scoreText;
    private TextMeshProUGUI _curText;
    private TextMeshProUGUI _foodText;
    private TextMeshProUGUI _woodText;
    private TextMeshProUGUI _oreText;
    private TextMeshProUGUI _turnText;
    private TextMeshProUGUI _movementText;
    private Slider _scoreBar;
    private RadicalSlider _xpSlider;
    private TextMeshProUGUI _lvText;
    private bool _levelUiMissingWarned;

    public GameView(UIType uIType) : base(uIType)
    {
    }

    public override void OnStart()
    {
        base.OnStart();
        _scoreText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "ScoreText");
        _curText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "CurText");
        _foodText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "CornText");
        _woodText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "WoodText");
        _oreText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "OreText");
        _scoreBar = UIMethods.Instance.GetComponentInChildren<Slider>(activeObj, "ScoreBar");
        _propertyListContent = UIMethods.Instance.FindObjectInChildren(activeObj, "PropertyListContent");
        _turnText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "TurnText");
        _movementText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "Movement");

        // 经验/等级区域优先走专用绑定，避免同名节点或初始化时序导致 Lv 文本不刷新。
        EnsureLevelWidgetsBound();
        // 初始即刷一帧，保证红圈在平时（未打开科技树）也可见。
        try
        {
            RefreshCampLevelProgress(CampDb.Instance.playerCamp);
        }
        catch
        {
            RefreshCampLevelProgress(null);
        }
    }

    public void UpdateView(GameViewModel model)
    {
        if (model == null || model.camp == null)
        {
            return;
        }

        _scoreText.text = $"{model.camp.score}/{TurnController.Instance.scoreLine}";
        _scoreBar.value = Mathf.Clamp01((float)model.camp.score / TurnController.Instance.scoreLine);
        _curText.text = $"货币: {model.camp.currency}";
        _woodText.text = $"木材: {model.camp.resources.wood}";
        _foodText.text = $"食物: {model.camp.resources.food}";
        _oreText.text = $"矿石: {model.camp.resources.ore}";
        _turnText.text = $"回合{TurnController.Instance.currentTurn}";
        _movementText.text = $"{model.camp.currentMovement}/{model.camp.maxMovement}";


        RefreshCampLevelProgress(model.camp);

        foreach (var button in _propertyButtons)
        {
            GameObject.Destroy(button);
        }

        _propertyButtons.Clear();
        foreach (var property in model.camp.properties)
        {
            GameObject buttonObj = GameObject.Instantiate(_propertyBtnPrefab, _propertyListContent.transform);
            var propertyType = property.type;
            switch(propertyType)
            {
                case PropertyType.侦查卷轴:
                case PropertyType.传送卷轴:
                case PropertyType.撤退卷轴:
                    UIMethods.Instance.GetComponentInChildren<Image>(buttonObj, "Img").sprite = Resources.Load<Sprite>("Art/UI/ShopView/卷轴道具");
                    break;
                case PropertyType.增援号角:
                case PropertyType.治疗药剂:
                case PropertyType.蓝图碎片:
                case PropertyType.行动力恢复:
                    UIMethods.Instance.GetComponentInChildren<Image>(buttonObj, "Img").sprite = Resources.Load<Sprite>("Art/UI/ShopView/其他道具");
                    break;
                case PropertyType.经验书:
                    UIMethods.Instance.GetComponentInChildren<Image>(buttonObj, "Img").sprite = Resources.Load<Sprite>("Art/UI/ShopView/加速卡道具");
                    break;
                default:
                    throw new System.Exception($"未定义的道具类型：{propertyType}");
            }
            buttonObj.GetComponent<PropertyInfoView>().infoText = $"{propertyType.ToString()}\n{PropertyDataBase.Instance.descriptions[propertyType]}";
            buttonObj.GetComponent<PropertyInfoView>().infoView = _controller.tip;
            buttonObj.GetComponent<Button>().onClick.AddListener(() =>
            {
                MapBlockController.propertyToUse = property;
                Debug.Log($"点击了道具 {property.type}");
            });
            _propertyButtons.Add(buttonObj);
        }
    }

    /// <summary>
    /// 只刷新经验与等级显示，解决左上角 Lv 文本偶发不更新的问题。
    /// </summary>
    public void RefreshCampLevelProgress(Camp camp)
    {
        EnsureLevelWidgetsBound();

        if (_xpSlider != null)
        {
            // 经验环常驻显示：不依赖是否打开其他面板。
            if (!_xpSlider.gameObject.activeSelf)
            {
                _xpSlider.gameObject.SetActive(true);
            }

            if (_xpSlider.fillImage != null)
            {
                _xpSlider.fillImage.enabled = true;
                Color fillColor = _xpSlider.fillImage.color;
                fillColor.r = 1f;
                fillColor.g = 0.22f;
                fillColor.b = 0.22f;
                if (fillColor.a < 1f)
                {
                    fillColor.a = 1f;
                }
                _xpSlider.fillImage.color = fillColor;
            }

            if (_xpSlider.backgroundImage != null)
            {
                _xpSlider.backgroundImage.enabled = true;
                Color bgColor = _xpSlider.backgroundImage.color;
                bgColor.a = 0.5f;
                _xpSlider.backgroundImage.color = bgColor;
            }

            // 经验环作为“当前经验 / 升级所需经验”的可视化展示。
            _xpSlider.minValue = 0f;
            int maxXp = camp != null ? camp.maxXp : 1;
            int currentXp = camp != null ? camp.xp : 0;
            _xpSlider.maxValue = Mathf.Max(1f, maxXp);
            _xpSlider.value = Mathf.Clamp(currentXp, 0, maxXp);
            _xpSlider.ForceRefreshVisuals();
        }

        if (camp == null)
        {
            if (_lvText != null)
            {
                _lvText.text = "Lv.1\n<size=16>0/1</size>";
            }

            return;
        }

        if (_lvText != null)
        {
            // 中心文案增加经验数字，玩家可直观看到“还差多少升级”。
            _lvText.text = $"Lv.{camp.level}\n<size=16>{camp.xp}/{camp.maxXp}</size>";
            return;
        }

        if (!_levelUiMissingWarned)
        {
            _levelUiMissingWarned = true;
            Debug.LogWarning("GameView 未找到 Lv 文本组件，无法刷新左上角等级显示。");
        }
    }

    private void EnsureLevelWidgetsBound()
    {
        if (activeObj == null)
        {
            return;
        }

        // 先绑定 Lv 文本，再反向定位其父级经验环，确保一定绑定到左上角正在显示的那一套 UI。
        if (_lvText == null)
        {
            _lvText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "Lv");
        }

        if (_xpSlider == null && _lvText != null)
        {
            _xpSlider = _lvText.GetComponentInParent<RadicalSlider>(true);
        }

        if (_xpSlider == null)
        {
            _xpSlider = UIMethods.Instance.GetComponentInChildren<RadicalSlider>(activeObj, "XpSlider");
            if (_xpSlider == null)
            {
                _xpSlider = activeObj.GetComponentInChildren<RadicalSlider>(true);
            }
        }

        if (_xpSlider != null)
        {
            // 该环形控件在战斗 HUD 中只用于展示经验，不允许玩家拖拽修改。
            _xpSlider.interactable = false;
            // 关键：经验环常驻显示但不拦截点击，避免挡住下层按钮射线。
            CanvasGroup xpCanvasGroup = _xpSlider.GetComponent<CanvasGroup>();
            if (xpCanvasGroup == null)
            {
                xpCanvasGroup = _xpSlider.gameObject.AddComponent<CanvasGroup>();
            }

            xpCanvasGroup.interactable = false;
            xpCanvasGroup.blocksRaycasts = false;

            RectTransform xpRect = _xpSlider.GetComponent<RectTransform>();
            if (xpRect != null)
            {
                // 保证经验环在同层级里显示在最上方，避免被同区域白色底图遮住。
                xpRect.SetAsLastSibling();
            }
        }

        if (_lvText == null && _xpSlider != null)
        {
            TextMeshProUGUI[] texts = _xpSlider.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI text in texts)
            {
                if (text != null && text.name == "Lv")
                {
                    _lvText = text;
                    break;
                }
            }
        }

        if (_lvText != null)
        {
            _lvText.raycastTarget = false;
        }

    }
}
