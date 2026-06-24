using System.Collections.Generic;
using AISystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// AI 行动日志面板：动态创建日志UI并订阅日志服务实时刷新。
/// </summary>
public class AIActionLogPanel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _content; // 日志文本主体
    [SerializeField] private ScrollRect _scrollRect; // 滚动容器
    [SerializeField] private RectTransform _contentRect; // 文本内容节点
    [SerializeField] private int _maxLines = 400; // 最多显示行数
    private readonly Queue<string> _lines = new Queue<string>(); // 面板内部行缓存

    /// <summary>
    /// 创建或获取日志面板（同一root下复用已有实例）。
    /// </summary>
    public static AIActionLogPanel CreateOrGet(Transform root)
    {
        if (root == null)
        {
            return null;
        }

        AIActionLogPanel existing = root.GetComponentInChildren<AIActionLogPanel>(true);
        if (existing != null)
        {
            return existing;
        }

        // 关键步骤：纯代码构建面板与滚动视图，避免依赖预制体缺失。
        GameObject panelObject = new GameObject("ActionLogPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(AIActionLogPanel));
        panelObject.transform.SetParent(root, false);

        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.sizeDelta = new Vector2(560f, 360f);
        panelRect.anchoredPosition = new Vector2(-16f, -120f);

        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.65f);
        panelImage.raycastTarget = false;

        GameObject titleObject = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleObject.transform.SetParent(panelObject.transform, false);
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.offsetMin = new Vector2(12f, -34f);
        titleRect.offsetMax = new Vector2(-12f, -8f);

        TextMeshProUGUI titleText = titleObject.GetComponent<TextMeshProUGUI>();
        titleText.text = "行动日志";
        titleText.fontSize = 24f;
        titleText.color = Color.yellow;
        titleText.alignment = TextAlignmentOptions.Left;
        titleText.raycastTarget = false;

        GameObject scrollViewObject = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollViewObject.transform.SetParent(panelObject.transform, false);
        RectTransform scrollViewRect = scrollViewObject.GetComponent<RectTransform>();
        scrollViewRect.anchorMin = new Vector2(0f, 0f);
        scrollViewRect.anchorMax = new Vector2(1f, 1f);
        scrollViewRect.pivot = new Vector2(0.5f, 0.5f);
        scrollViewRect.offsetMin = new Vector2(12f, 12f);
        scrollViewRect.offsetMax = new Vector2(-32f, -40f);

        Image scrollViewImage = scrollViewObject.GetComponent<Image>();
        scrollViewImage.color = new Color(0f, 0f, 0f, 0.15f);
        scrollViewImage.raycastTarget = true;

        GameObject viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewportObject.transform.SetParent(scrollViewObject.transform, false);
        RectTransform viewportRect = viewportObject.GetComponent<RectTransform>();
        viewportRect.anchorMin = new Vector2(0f, 0f);
        viewportRect.anchorMax = new Vector2(1f, 1f);
        viewportRect.pivot = new Vector2(0.5f, 0.5f);
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        Image viewportImage = viewportObject.GetComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        viewportImage.raycastTarget = true;
        Mask viewportMask = viewportObject.GetComponent<Mask>();
        viewportMask.showMaskGraphic = false;

        GameObject contentObject = new GameObject("Content", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
        contentObject.transform.SetParent(viewportObject.transform, false);
        RectTransform contentRect = contentObject.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 0f);

        TextMeshProUGUI contentText = contentObject.GetComponent<TextMeshProUGUI>();
        contentText.fontSize = 18f;
        contentText.alignment = TextAlignmentOptions.TopLeft;
        contentText.enableWordWrapping = true;
        contentText.overflowMode = TextOverflowModes.Overflow;
        contentText.color = Color.white;
        contentText.raycastTarget = false;
        contentText.text = "等待回合开始...";

        ContentSizeFitter fitter = contentObject.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject scrollbarObject = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        scrollbarObject.transform.SetParent(panelObject.transform, false);
        RectTransform scrollbarRect = scrollbarObject.GetComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.offsetMin = new Vector2(-16f, 12f);
        scrollbarRect.offsetMax = new Vector2(-4f, -40f);

        Image scrollbarImage = scrollbarObject.GetComponent<Image>();
        scrollbarImage.color = new Color(1f, 1f, 1f, 0.18f);

        GameObject slidingAreaObject = new GameObject("Sliding Area", typeof(RectTransform));
        slidingAreaObject.transform.SetParent(scrollbarObject.transform, false);
        RectTransform slidingAreaRect = slidingAreaObject.GetComponent<RectTransform>();
        slidingAreaRect.anchorMin = Vector2.zero;
        slidingAreaRect.anchorMax = Vector2.one;
        slidingAreaRect.pivot = new Vector2(0.5f, 0.5f);
        slidingAreaRect.offsetMin = new Vector2(0f, 8f);
        slidingAreaRect.offsetMax = new Vector2(0f, -8f);

        GameObject handleObject = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handleObject.transform.SetParent(slidingAreaObject.transform, false);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0f, 0f);
        handleRect.anchorMax = new Vector2(1f, 1f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.offsetMin = Vector2.zero;
        handleRect.offsetMax = Vector2.zero;

        Image handleImage = handleObject.GetComponent<Image>();
        handleImage.color = new Color(1f, 1f, 1f, 0.8f);

        Scrollbar scrollbar = scrollbarObject.GetComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.value = 0f;

        ScrollRect scrollRect = scrollViewObject.GetComponent<ScrollRect>();
        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 18f;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scrollRect.verticalNormalizedPosition = 0f;

        AIActionLogPanel panel = panelObject.GetComponent<AIActionLogPanel>();
        panel._content = contentText;
        panel._scrollRect = scrollRect;
        panel._contentRect = contentRect;
        panel.LoadHistory();
        return panel;
    }

    // 面板激活后订阅日志事件并加载历史。
    private void OnEnable()
    {
        AIActionLogService.OnLogAdded += HandleLog;
        LoadHistory();
    }

    // 面板禁用时取消订阅，避免重复监听和泄漏。
    private void OnDisable()
    {
        AIActionLogService.OnLogAdded -= HandleLog;
    }

    /// <summary>
    /// 手动清空面板显示（不影响服务端历史时序逻辑）。
    /// </summary>
    public void ClearLogs()
    {
        _lines.Clear();
        if (_content != null)
        {
            _content.text = "等待回合开始...";
            RefreshView(true);
        }
    }

    /// <summary>
    /// 从日志服务加载历史并刷新到面板。
    /// </summary>
    private void LoadHistory()
    {
        if (_content == null)
        {
            return;
        }

        _lines.Clear();
        IReadOnlyList<string> history = AIActionLogService.History;
        if (history.Count == 0)
        {
            _content.text = "等待回合开始...";
            RefreshView(true);
            return;
        }

        foreach (string message in history)
        {
            AppendLine(message);
        }

        _content.text = string.Join("\n", _lines);
        RefreshView(true);
    }

    // 收到新日志时统一从服务重载，确保与裁剪规则保持一致。
    private void HandleLog(string message)
    {
        if (_content == null)
        {
            return;
        }

        LoadHistory();
    }

    // 将一条日志压入本地行队列，并按上限淘汰最旧日志。
    private void AppendLine(string message)
    {
        if (_lines.Count >= _maxLines)
        {
            _lines.Dequeue();
        }

        _lines.Enqueue(message);
    }

    /// <summary>
    /// 刷新布局并在需要时滚动到底部。
    /// </summary>
    private void RefreshView(bool scrollToBottom)
    {
        if (_contentRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_contentRect);
        }

        Canvas.ForceUpdateCanvases();
        if (_scrollRect != null && scrollToBottom)
        {
            _scrollRect.verticalNormalizedPosition = 0f;
        }
    }
}
