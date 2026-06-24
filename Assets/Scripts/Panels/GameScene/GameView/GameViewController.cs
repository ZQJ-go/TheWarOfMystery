using CampSystem;
using System;
using System.Reflection;
using TurnSystem;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/*
 * 游戏主界面控制器
 */
public class GameViewController : MonoBehaviour
{
    private GameView _view;
    private GameViewModel _model;
    private Button _endTurnButton;
    public Button shopButton, techButton, buildingButton; // 商店按钮、科技按钮
    public Button settingsButton, tipButton; // 设置按钮

    private AIActionLogPanel _aiActionLogPanel;
    public Image raceIcon; // 玩家种族图标
    public GameObject tip; // 提示面板预制体

    [Header("科技提醒效果")]
    [SerializeField] private Color techButtonHighlightColor = new Color(1f, 0.92f, 0.45f, 1f);
    [SerializeField] private float techButtonPulseScale = 1.08f;
    [SerializeField] private float techButtonPulseSpeed = 2.2f;
    [SerializeField] private Vector2 techRedDotAnchoredPos = new Vector2(-12f, 0f); // 相对“圈圈左侧中点”的偏移
    [SerializeField] private Vector2 techRedDotSize = new Vector2(14f, 14f);
    [SerializeField] private int techRedDotSortOrder = 2;

    private Camp _playerCamp;
    private bool _campEventBound;
    private bool _techReminderActive;
    private GameObject _techPointRedDot;
    private RectTransform _techButtonRect;
    private RectTransform _techRedDotRect;
    private RectTransform _techRedDotParentRect;
    private Canvas _uiCanvas;
    private Graphic _techButtonGraphic;
    private Color _techButtonBaseColor = Color.white;
    private Vector3 _techButtonBaseScale = Vector3.one;
    private readonly Vector3[] _techButtonWorldCorners = new Vector3[4];

    private void Start()
    {
        if (UIManager.Instance.CurrentPanel is GameView view)
        {
            _view = view;
            _view._controller = this;
            _model = new GameViewModel();
            _model.AddListener(_view.UpdateView);
            _model.OnCampChanged();
            _aiActionLogPanel = AIActionLogPanel.CreateOrGet(_view.activeObj.transform);

            shopButton.onClick.AddListener(() =>
            {
                Debug.Log("打开商店面板");
                UIManager.Instance.Push(new ShopView(ShopView.uiType));
            });

            // 点击科技按钮打开科技树面板。
            if (techButton != null)
            {
                techButton.onClick.AddListener(() =>
                {
                    OpenTechView();
                });
            }
            else
            {
                Debug.LogWarning("techButton 未在 Inspector 中绑定，无法通过按钮打开科技树面板。");
            }

            if (buildingButton != null)
            {
                buildingButton.onClick.AddListener(() =>
                {
                    UIManager.Instance.Push(new BuildingView(BuildingView.uiType));
                });
            }
            raceIcon.sprite = Resources.Load<Sprite>($"Art/Races/{CampDb.Instance.playerCamp.type.ToString()}/Icon");

            if(settingsButton != null)
            {
                settingsButton.onClick.AddListener(() =>
                {
                    UIManager.Instance.Push(new SettingView(SettingView.uiType));
                });
            }
            settingsButton.transform.parent.gameObject.SetActive(false); // TODO: 设置界面尚未完成，先隐藏设置按钮

            if(tipButton != null)
            {
                tipButton.onClick.AddListener(() =>
                {
                    UIManager.Instance.Push(new TipView(TipView.uiType));
                });
            }
        }

        TryBindEndTurnButton();
        TryBindCampChangedEvent();
        EnsureTechReminderVisuals();
        RefreshTechReminder(force: true);
    }

    private void TryBindEndTurnButton()
    {
        if (_view == null || _view.activeObj == null)
        {
            return;
        }

        foreach (Button button in _view.activeObj.GetComponentsInChildren<Button>(true))
        {
            if (button.name != "EndTurnButton")
            {
                continue;
            }

            _endTurnButton = button;
            _endTurnButton.onClick.RemoveListener(OnEndTurnButtonClicked);
            _endTurnButton.onClick.AddListener(OnEndTurnButtonClicked);
            break;
        }

        if (_endTurnButton == null)
        {
            Debug.LogWarning("未找到 EndTurnButton，仍可使用 N 键结束回合。");
        }
    }

    private void TryBindCampChangedEvent()
    {
        if (_campEventBound)
        {
            return;
        }

        try
        {
            _playerCamp = CampDb.Instance.playerCamp;
            if (_playerCamp == null)
            {
                return;
            }

            _playerCamp.OnChanged -= OnPlayerCampChanged;
            _playerCamp.OnChanged += OnPlayerCampChanged;
            _campEventBound = true;
        }
        catch
        {
            // 某些初始化时机可能暂时拿不到 CampDb。
        }
    }

    private void OnPlayerCampChanged()
    {
        RefreshTechReminder(force: true);
        if (_view != null && _playerCamp != null)
        {
            _view.RefreshCampLevelProgress(_playerCamp);
        }
    }

    private int GetCurrentTechPoints()
    {
        if (!_campEventBound || _playerCamp == null)
        {
            TryBindCampChangedEvent();
        }

        return _playerCamp?.techPoints ?? 0;
    }

    private void EnsureTechReminderVisuals()
    {
        if (techButton == null)
        {
            return;
        }

        _techButtonRect = techButton.GetComponent<RectTransform>();
        _uiCanvas = techButton.GetComponentInParent<Canvas>();
        _techRedDotParentRect = _techButtonRect != null ? _techButtonRect.parent as RectTransform : null;
        if (_techRedDotParentRect == null)
        {
            _techRedDotParentRect = _techButtonRect;
        }

        _techButtonBaseScale = techButton.transform.localScale;
        if (techButton.targetGraphic != null)
        {
            _techButtonGraphic = techButton.targetGraphic;
            _techButtonBaseColor = _techButtonGraphic.color;
        }

        // 先找旧红点：优先找按钮下，其次找同级节点下。
        Transform redDotTransform = techButton.transform.Find("TechPointRedDot");
        if (redDotTransform == null && _techRedDotParentRect != null)
        {
            redDotTransform = _techRedDotParentRect.Find("TechPointRedDot");
        }

        if (redDotTransform != null)
        {
            _techPointRedDot = redDotTransform.gameObject;
        }
        else
        {
            _techPointRedDot = new GameObject("TechPointRedDot", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            _techPointRedDot.transform.SetParent(_techRedDotParentRect != null ? _techRedDotParentRect : techButton.transform, false);

            Image dotImage = _techPointRedDot.GetComponent<Image>();
            dotImage.color = new Color(0.95f, 0.2f, 0.2f, 1f);
            dotImage.raycastTarget = false;

            CanvasGroup dotCanvasGroup = _techPointRedDot.GetComponent<CanvasGroup>();
            dotCanvasGroup.interactable = false;
            dotCanvasGroup.blocksRaycasts = false;
        }

        Canvas dotCanvas = _techPointRedDot.GetComponent<Canvas>();
        if (dotCanvas == null)
        {
            dotCanvas = _techPointRedDot.AddComponent<Canvas>();
        }

        dotCanvas.overrideSorting = true;
        dotCanvas.sortingOrder = techRedDotSortOrder;

        GraphicRaycaster dotRaycaster = _techPointRedDot.GetComponent<GraphicRaycaster>();
        if (dotRaycaster == null)
        {
            dotRaycaster = _techPointRedDot.AddComponent<GraphicRaycaster>();
        }

        dotRaycaster.enabled = false;

        Image existingDotImage = _techPointRedDot.GetComponent<Image>();
        if (existingDotImage != null)
        {
            existingDotImage.raycastTarget = false;
        }

        CanvasGroup existingDotCanvasGroup = _techPointRedDot.GetComponent<CanvasGroup>();
        if (existingDotCanvasGroup != null)
        {
            existingDotCanvasGroup.interactable = false;
            existingDotCanvasGroup.blocksRaycasts = false;
        }

        _techRedDotRect = _techPointRedDot.GetComponent<RectTransform>();
        if (_techRedDotParentRect != null && _techPointRedDot.transform.parent != _techRedDotParentRect)
        {
            // 关键：红点挂到按钮父节点，避免按钮旋转导致位置偏移到顶部。
            _techPointRedDot.transform.SetParent(_techRedDotParentRect, false);
        }

        ApplyTechRedDotRect();
        _techPointRedDot.SetActive(false);
    }

    /// <summary>
    /// 设置红点基础参数（尺寸、锚点）。
    /// </summary>
    private void ApplyTechRedDotRect()
    {
        if (_techRedDotRect == null)
        {
            return;
        }

        _techRedDotRect.anchorMin = new Vector2(0.5f, 0.5f);
        _techRedDotRect.anchorMax = new Vector2(0.5f, 0.5f);
        _techRedDotRect.pivot = new Vector2(0.5f, 0.5f);
        _techRedDotRect.sizeDelta = techRedDotSize;
        UpdateTechRedDotPosition();
    }

    /// <summary>
    /// 让红点始终跟随“圈圈左侧中点”。
    /// </summary>
    private void UpdateTechRedDotPosition()
    {
        if (_techButtonRect == null || _techRedDotRect == null || _techRedDotParentRect == null)
        {
            return;
        }

        _techButtonRect.GetWorldCorners(_techButtonWorldCorners);
        Vector3 leftCenterWorld = (_techButtonWorldCorners[0] + _techButtonWorldCorners[1]) * 0.5f;

        Camera uiCamera = null;
        if (_uiCanvas != null && _uiCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = _uiCanvas.worldCamera;
        }

        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, leftCenterWorld);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_techRedDotParentRect, screenPoint, uiCamera, out Vector2 localPoint))
        {
            _techRedDotRect.anchoredPosition = localPoint + techRedDotAnchoredPos;
        }
    }

    private void RefreshTechReminder(bool force = false)
    {
        if (techButton == null)
        {
            return;
        }

        bool shouldShowReminder = GetCurrentTechPoints() > 0;
        if (!force && _techReminderActive == shouldShowReminder)
        {
            return;
        }

        _techReminderActive = shouldShowReminder;

        if (_techPointRedDot != null)
        {
            _techPointRedDot.SetActive(shouldShowReminder);
            if (shouldShowReminder)
            {
                UpdateTechRedDotPosition();
            }
        }

        if (_techButtonGraphic != null)
        {
            _techButtonGraphic.color = shouldShowReminder ? techButtonHighlightColor : _techButtonBaseColor;
        }

        if (!shouldShowReminder)
        {
            techButton.transform.localScale = _techButtonBaseScale;
        }
    }

    private void UpdateTechButtonPulse()
    {
        if (!_techReminderActive || techButton == null)
        {
            return;
        }

        float pulseT = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * techButtonPulseSpeed * Mathf.PI * 2f);
        float scaleMultiplier = Mathf.Lerp(1f, Mathf.Max(1f, techButtonPulseScale), pulseT);
        techButton.transform.localScale = _techButtonBaseScale * scaleMultiplier;
        UpdateTechRedDotPosition();
    }

    private void RestoreTechReminderVisuals()
    {
        _techReminderActive = false;

        if (_techPointRedDot != null)
        {
            _techPointRedDot.SetActive(false);
        }

        if (_techButtonGraphic != null)
        {
            _techButtonGraphic.color = _techButtonBaseColor;
        }

        if (techButton != null)
        {
            techButton.transform.localScale = _techButtonBaseScale;
        }
    }

    /// <summary>
    /// 打开科技树面板。
    /// 说明：这里用反射而不是直接引用 TechView，避免 pull 后 csproj 未及时刷新导致的编译依赖问题。
    /// </summary>
    private void OpenTechView()
    {
        Type techViewType = null;
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            techViewType = assemblies[i].GetType("TechView");
            if (techViewType != null)
            {
                break;
            }
        }

        if (techViewType == null)
        {
            Debug.LogError("未找到 TechView 类型，无法打开科技树面板。");
            return;
        }

        FieldInfo uiTypeField = techViewType.GetField("uiType", BindingFlags.Public | BindingFlags.Static);
        if (uiTypeField == null)
        {
            Debug.LogError("TechView 缺少静态字段 uiType，无法打开科技树面板。");
            return;
        }

        object uiTypeObject = uiTypeField.GetValue(null);
        if (uiTypeObject is not UIType techUiType)
        {
            Debug.LogError("TechView.uiType 类型不匹配，无法打开科技树面板。");
            return;
        }

        object panelObject = Activator.CreateInstance(techViewType, techUiType);
        if (panelObject is BasePanel techPanel)
        {
            UIManager.Instance.Push(techPanel);
            return;
        }

        Debug.LogError("创建 TechView 面板实例失败。");
    }

    public void OnEndTurnButtonClicked()
    {
        TurnController.Instance.RequestEndTurnFromPlayer();
    }

    private void OnDestroy()
    {
        _model?.Dispose();

        if (_playerCamp != null)
        {
            _playerCamp.OnChanged -= OnPlayerCampChanged;
        }

        RestoreTechReminderVisuals();
    }

    private void Update()
    {
        if (_view == null && UIManager.Instance.CurrentPanel is GameView delayedView)
        {
            _view = delayedView;
            if (_model == null)
            {
                _model = new GameViewModel();
                _model.AddListener(_view.UpdateView);
                _model.OnCampChanged();
            }
        }

        if (_view != null && _model?.camp != null)
        {
            // 再保险：每帧同步一次经验与等级，避免偶发事件漏刷导致 Lv 文本不更新。
            _view.RefreshCampLevelProgress(_model.camp);
        }

        if (Input.GetKeyDown(KeyCode.B))
        {
            UIManager.Instance.Push(new BuildingView(BuildingView.uiType));
        }

        if (Input.GetKeyDown(KeyCode.N))
        {
            OnEndTurnButtonClicked();
        }

        RefreshTechReminder();
        UpdateTechButtonPulse();
    }
}
