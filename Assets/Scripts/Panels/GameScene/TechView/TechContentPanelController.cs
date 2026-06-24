using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using BuildingSystem;
using CampSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/*
 * 科技内容面板控制器
 * 作用：
 * 1. 管理科技节点数据（名字、效果、等级、前置、蓝图条件）
 * 2. 点击科技节点后，填充右侧详情面板
 * 3. 按科技点/等级/前置/蓝图判定能否研究
 * 4. 研究成功后扣除科技点并将科技效果即时作用到阵营数值
 */
public class TechContentPanelController : MonoBehaviour
{
    [Serializable]
    public class TechEntry
    {
        [Header("基础信息")]
        public string techName;

        [TextArea(2, 6)]
        public string techEffect;

        public int requiredLevel = 1;
        public int techCost = 1;
        public Button techButton;
        public Sprite techIcon;

        [Header("前置科技（可在 Inspector 手动挂载）")]
        public List<Button> prerequisiteTechButtons = new();

        [Header("蓝图条件")]
        public bool requiresBlueprint;
        public bool missingBlueprint;
        public bool useCampBarracksBlueprintState;

        [Header("运行时状态（调试查看）")]
        public bool researched;
    }

    [Header("科技数据列表")]
    [SerializeField] private List<TechEntry> techEntries = new();

    [Header("科技点设置")]
    [SerializeField] private int currentTechPoints = 1; // 仅在拿不到 Camp 数据时作为回退值
    [SerializeField] private int debugFallbackLevel = 1;

    [Header("详情面板引用（可手动拖拽，不拖则自动按名称查找）")]
    [SerializeField] private GameObject detailPanelRoot;
    [SerializeField] private Image detailIconImage;
    [SerializeField] private TMP_Text detailNameText;
    [SerializeField] private TMP_Text detailEffectText;
    [SerializeField] private Button detailResearchButton;
    [SerializeField] private TMP_Text detailResearchButtonText;
    [SerializeField] private Button detailQuitButton;

    [Header("顶部信息显示（可选）")]
    [SerializeField] private TMP_Text techPointCountText;
    [SerializeField] private TMP_Text currentLevelText;

    [Header("颜色设置")]
    [SerializeField] private Color normalTextColor = Color.black;
    [SerializeField] private Color warningTextColor = new(0.85f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color researchedNodeColor = new(0.7f, 0.7f, 0.7f, 1f);
    [SerializeField] private Color canResearchNodeColor = Color.white;
    [SerializeField] private Color lockedNodeColor = new(1f, 0.85f, 0.85f, 1f);

    private readonly Dictionary<Button, TechEntry> _buttonToEntry = new();
    private readonly Dictionary<Button, UnityAction> _buttonClickActions = new();
    private TechEntry _selectedEntry;
    private Camp _playerCamp;

    private void Start()
    {
        TryAutoBindCommonReferences();
        BuildEntryLookup();
        BindTechButtons();
        BindDetailButtons();
        TryBindCampChangedEvent();
        SyncResearchedStateFromCamp();

        if (detailPanelRoot != null)
        {
            detailPanelRoot.SetActive(false);
        }

        RefreshTopInfo();
        RefreshAllTechNodeVisuals();
    }

    private void OnDestroy()
    {
        foreach (var pair in _buttonClickActions)
        {
            if (pair.Key != null)
            {
                pair.Key.onClick.RemoveListener(pair.Value);
            }
        }

        _buttonClickActions.Clear();

        if (detailResearchButton != null)
        {
            detailResearchButton.onClick.RemoveListener(OnResearchButtonClicked);
        }

        if (detailQuitButton != null)
        {
            detailQuitButton.onClick.RemoveListener(HideDetailPanel);
        }

        if (_playerCamp != null)
        {
            _playerCamp.OnChanged -= OnPlayerCampChanged;
        }
    }

    /// <summary>
    /// 外部可调用：设置科技点。
    /// </summary>
    public void SetTechPoints(int points)
    {
        SetCurrentTechPoints(points);
        RefreshTopInfo();
        RefreshSelectedDetailPanel();
        RefreshAllTechNodeVisuals();
    }

    /// <summary>
    /// 外部可调用：增加/减少科技点。
    /// </summary>
    public void AddTechPoints(int delta)
    {
        SetTechPoints(GetCurrentTechPoints() + delta);
    }

    /// <summary>
    /// 外部可调用：按科技按钮设置“缺少蓝图”状态。
    /// </summary>
    public void SetBlueprintMissing(Button techButton, bool isMissing)
    {
        if (techButton == null)
        {
            return;
        }

        if (_buttonToEntry.TryGetValue(techButton, out TechEntry entry))
        {
            entry.missingBlueprint = isMissing;
            RefreshSelectedDetailPanel();
            RefreshAllTechNodeVisuals();
        }
    }

    /// <summary>
    /// 外部可调用：按科技名字设置“缺少蓝图”状态。
    /// </summary>
    public void SetBlueprintMissing(string techName, bool isMissing)
    {
        if (string.IsNullOrEmpty(techName))
        {
            return;
        }

        foreach (TechEntry entry in techEntries)
        {
            if (entry != null && entry.techName == techName)
            {
                entry.missingBlueprint = isMissing;
            }
        }

        RefreshSelectedDetailPanel();
        RefreshAllTechNodeVisuals();
    }

    private void TryBindCampChangedEvent()
    {
        if (_playerCamp != null)
        {
            return;
        }

        try
        {
            _playerCamp = CampDb.Instance.playerCamp;
            if (_playerCamp != null)
            {
                _playerCamp.OnChanged += OnPlayerCampChanged;

                currentTechPoints = _playerCamp.techPoints;
            }
        }
        catch
        {
            // 某些初始化阶段可能拿不到 CampDb，这里不抛错。
        }
    }

    private void OnPlayerCampChanged()
    {
        if (_playerCamp != null)
        {
            currentTechPoints = _playerCamp.techPoints;
            SyncResearchedStateFromCamp();
        }

        RefreshTopInfo();
        RefreshSelectedDetailPanel();
        RefreshAllTechNodeVisuals();
    }

    /// <summary>
    /// 读取当前科技点：优先从 Camp 读取，失败时回退到本地缓存。
    /// </summary>
    private int GetCurrentTechPoints()
    {
        if (_playerCamp == null)
        {
            TryBindCampChangedEvent();
        }

        if (_playerCamp != null)
        {
            return Mathf.Max(0, _playerCamp.techPoints);
        }

        return Mathf.Max(0, currentTechPoints);
    }

    /// <summary>
    /// 设置当前科技点：优先写入 Camp，失败时写入本地缓存。
    /// </summary>
    private void SetCurrentTechPoints(int points)
    {
        int clampedPoints = Mathf.Max(0, points);

        if (_playerCamp == null)
        {
            TryBindCampChangedEvent();
        }

        if (_playerCamp != null)
        {
            _playerCamp.techPoints = clampedPoints;
            currentTechPoints = _playerCamp.techPoints;
            return;
        }

        currentTechPoints = clampedPoints;
    }

    /// <summary>
    /// 尝试消耗科技点：优先走 Camp，失败时走本地缓存。
    /// </summary>
    private bool TrySpendTechPoints(int amount)
    {
        if (amount <= 0)
        {
            return true;
        }

        if (_playerCamp == null)
        {
            TryBindCampChangedEvent();
        }

        if (_playerCamp != null)
        {
            bool success = _playerCamp.TrySpendTechPoints(amount);
            currentTechPoints = _playerCamp.techPoints;
            return success;
        }

        if (currentTechPoints < amount)
        {
            return false;
        }

        currentTechPoints -= amount;
        return true;
    }

    /// <summary>
    /// 将“已研究科技”从 Camp 运行时数据同步到面板节点，确保重开面板不丢状态。
    /// </summary>
    private void SyncResearchedStateFromCamp()
    {
        if (_playerCamp == null)
        {
            return;
        }

        foreach (TechEntry entry in techEntries)
        {
            if (entry == null)
            {
                continue;
            }

            entry.researched = _playerCamp.IsTechResearched(GetTechPersistKey(entry));
        }
    }

    private void TryAutoBindCommonReferences()
    {
        if (detailPanelRoot == null) detailPanelRoot = FindChildByName(gameObject, "Item");
        if (detailIconImage == null && detailPanelRoot != null) detailIconImage = FindComponentByNameInRoot<Image>(detailPanelRoot, "Icon");
        if (detailNameText == null && detailPanelRoot != null) detailNameText = FindComponentByNameInRoot<TMP_Text>(detailPanelRoot, "Name");
        if (detailEffectText == null && detailPanelRoot != null) detailEffectText = FindComponentByNameInRoot<TMP_Text>(detailPanelRoot, "Discription");
        if (detailResearchButton == null && detailPanelRoot != null) detailResearchButton = FindComponentByNameInRoot<Button>(detailPanelRoot, "Button");
        if (detailQuitButton == null && detailPanelRoot != null) detailQuitButton = FindComponentByNameInRoot<Button>(detailPanelRoot, "Quit");
        if (detailResearchButtonText == null && detailResearchButton != null) detailResearchButtonText = detailResearchButton.GetComponentInChildren<TMP_Text>(true);

        if (techPointCountText == null) techPointCountText = FindComponentByNameInRoot<TMP_Text>(gameObject, "Count");
        if (currentLevelText == null) currentLevelText = FindComponentByNameInRoot<TMP_Text>(gameObject, "Rank");
    }

    private void BuildEntryLookup()
    {
        _buttonToEntry.Clear();

        foreach (TechEntry entry in techEntries)
        {
            if (entry == null || entry.techButton == null)
            {
                continue;
            }

            if (!_buttonToEntry.ContainsKey(entry.techButton))
            {
                _buttonToEntry.Add(entry.techButton, entry);
            }
            else
            {
                Debug.LogWarning($"科技按钮重复绑定：{entry.techButton.name}");
            }
        }
    }

    private static string GetTechPersistKey(TechEntry entry)
    {
        if (entry == null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(entry.techName))
        {
            return $"name:{entry.techName.Trim()}";
        }

        if (entry.techButton != null && !string.IsNullOrWhiteSpace(entry.techButton.name))
        {
            return $"btn:{entry.techButton.name.Trim()}";
        }

        return string.Empty;
    }

    private void BindTechButtons()
    {
        foreach (TechEntry entry in techEntries)
        {
            if (entry == null || entry.techButton == null)
            {
                continue;
            }

            UnityAction clickAction = () => OnTechButtonClicked(entry);
            entry.techButton.onClick.AddListener(clickAction);
            _buttonClickActions[entry.techButton] = clickAction;
        }
    }

    private void BindDetailButtons()
    {
        if (detailResearchButton != null)
        {
            detailResearchButton.onClick.RemoveListener(OnResearchButtonClicked);
            detailResearchButton.onClick.AddListener(OnResearchButtonClicked);
        }

        if (detailQuitButton != null)
        {
            detailQuitButton.onClick.RemoveListener(HideDetailPanel);
            detailQuitButton.onClick.AddListener(HideDetailPanel);
        }
    }

    private void OnTechButtonClicked(TechEntry entry)
    {
        _selectedEntry = entry;

        if (detailPanelRoot != null)
        {
            detailPanelRoot.SetActive(true);
        }

        RefreshSelectedDetailPanel();
    }

    private void HideDetailPanel()
    {
        if (detailPanelRoot != null)
        {
            detailPanelRoot.SetActive(false);
        }
    }

    private void OnResearchButtonClicked()
    {
        if (_selectedEntry == null)
        {
            return;
        }

        if (!CanResearch(_selectedEntry, out _))
        {
            RefreshSelectedDetailPanel();
            return;
        }

        int techCost = GetTechCost(_selectedEntry);
        _selectedEntry.researched = true;
        if (!TrySpendTechPoints(techCost))
        {
            _selectedEntry.researched = false;
            RefreshSelectedDetailPanel();
            return;
        }

        // 先持久化“已研究”状态，再触发后续 OnChanged 刷新，避免被同步逻辑回滚成未研究。
        if (_playerCamp != null)
        {
            _playerCamp.MarkTechResearched(GetTechPersistKey(_selectedEntry));
            SyncResearchedStateFromCamp();
        }
        else
        {
            _selectedEntry.researched = true;
        }

        // 科技研究成功后立即作用到阵营参数。
        ApplyTechEffectToCamp(_selectedEntry);

        RefreshTopInfo();
        RefreshSelectedDetailPanel();
        RefreshAllTechNodeVisuals();
    }

    private void RefreshTopInfo()
    {
        if (techPointCountText != null)
        {
            techPointCountText.text = $"{GetCurrentTechPoints().ToString()}/{CampDb.Instance.playerCamp.level}";
        }

        if (currentLevelText != null)
        {
            currentLevelText.text = $"Lv.{GetCurrentCampLevel()}";
        }
    }

    private void RefreshSelectedDetailPanel()
    {
        if (_selectedEntry == null)
        {
            return;
        }

        if (detailNameText != null)
        {
            detailNameText.text = string.IsNullOrEmpty(_selectedEntry.techName) ? "未命名科技" : _selectedEntry.techName;
        }

        if (detailIconImage != null && _selectedEntry.techIcon != null)
        {
            detailIconImage.sprite = _selectedEntry.techIcon;
        }

        string prerequisiteNames = GetPrerequisiteNames(_selectedEntry);
        bool canResearch = CanResearch(_selectedEntry, out string reasonText);
        bool blueprintMissing = IsBlueprintMissing(_selectedEntry);

        if (detailEffectText != null)
        {
            // 科技效果介绍统一用白色基色，保证在深色背景上清晰可读。
            detailEffectText.color = Color.white;

            StringBuilder sb = new();
            sb.AppendLine(string.IsNullOrEmpty(_selectedEntry.techEffect) ? "暂无科技效果描述" : _selectedEntry.techEffect);
            sb.AppendLine($"需求等级：Lv.{Mathf.Max(1, _selectedEntry.requiredLevel)}");
            sb.AppendLine($"科技消耗：{GetTechCost(_selectedEntry)} 点");
            sb.AppendLine($"前置科技：{prerequisiteNames}");

            if (_selectedEntry.requiresBlueprint)
            {
                if (blueprintMissing)
                {
                    sb.AppendLine("<color=#D9534F>蓝图状态：缺少蓝图</color>");
                }
                else
                {
                    sb.AppendLine("<color=#4CAF50>蓝图状态：已满足</color>");
                }
            }

            if (_selectedEntry.researched)
            {
                sb.AppendLine("<color=#4CAF50>状态：已研究</color>");
            }
            else if (canResearch)
            {
                sb.AppendLine("<color=#FFFFFF>状态：未研究（可研究）</color>");
            }
            else
            {
                sb.AppendLine($"<color=#D9534F>状态：无法研究（{reasonText}）</color>");
            }

            detailEffectText.text = sb.ToString();
        }

        RefreshResearchButtonState(_selectedEntry, canResearch, reasonText);
    }

    private void RefreshResearchButtonState(TechEntry entry, bool canResearch, string reasonText)
    {
        if (detailResearchButton == null || detailResearchButtonText == null)
        {
            return;
        }

        if (entry.researched)
        {
            detailResearchButton.interactable = false;
            detailResearchButtonText.text = "已研究";
            detailResearchButtonText.color = new Color(0.45f, 0.45f, 0.45f, 1f);
            return;
        }

        if (canResearch)
        {
            detailResearchButton.interactable = true;
            detailResearchButtonText.text = $"研究(-{GetTechCost(entry)})";
            detailResearchButtonText.color = normalTextColor;
        }
        else
        {
            detailResearchButton.interactable = false;
            detailResearchButtonText.text = $"（{reasonText}）";
            detailResearchButtonText.color = warningTextColor;
        }
    }

    private void RefreshAllTechNodeVisuals()
    {
        foreach (TechEntry entry in techEntries)
        {
            if (entry == null || entry.techButton == null || entry.techButton.targetGraphic == null)
            {
                continue;
            }

            if (entry.researched)
            {
                entry.techButton.targetGraphic.color = researchedNodeColor;
                continue;
            }

            bool canResearch = CanResearch(entry, out _);
            entry.techButton.targetGraphic.color = canResearch ? canResearchNodeColor : lockedNodeColor;
        }
    }

    /// <summary>
    /// 判定科技是否可研究：
    /// 1. 未研究
    /// 2. 科技点充足
    /// 3. 玩家等级满足
    /// 4. 前置科技已研究
    /// 5. 蓝图条件满足（如果该科技需要蓝图）
    /// </summary>
    private bool CanResearch(TechEntry entry, out string reasonText)
    {
        if (entry == null)
        {
            reasonText = "无效科技";
            return false;
        }

        if (entry.researched)
        {
            reasonText = "已研究";
            return false;
        }

        List<string> reasons = new();

        if (GetCurrentTechPoints() < GetTechCost(entry))
        {
            reasons.Add("科技点不足");
        }

        int currentLevel = GetCurrentCampLevel();
        if (currentLevel < Mathf.Max(1, entry.requiredLevel))
        {
            reasons.Add("等级不足");
        }

        if (!ArePrerequisitesResearched(entry))
        {
            reasons.Add("前置科技未研究");
        }

        if (IsBlueprintMissing(entry))
        {
            reasons.Add("缺少蓝图");
        }

        reasonText = reasons.Count == 0 ? string.Empty : string.Join("、", reasons);
        return reasons.Count == 0;
    }

    /// <summary>
    /// 计算该科技当前是否缺少蓝图。
    /// </summary>
    private bool IsBlueprintMissing(TechEntry entry)
    {
        if (entry == null || !entry.requiresBlueprint)
        {
            return false;
        }

        if (entry.useCampBarracksBlueprintState)
        {
            try
            {
                return CampDb.Instance == null || CampDb.Instance.playerCamp == null || !CampDb.Instance.playerCamp.isBarracksBlueprintUnlocked;
            }
            catch
            {
                return true;
            }
        }

        return entry.missingBlueprint;
    }

    private bool ArePrerequisitesResearched(TechEntry entry)
    {
        if (entry.prerequisiteTechButtons == null || entry.prerequisiteTechButtons.Count == 0)
        {
            return true;
        }

        foreach (Button prerequisiteButton in entry.prerequisiteTechButtons)
        {
            if (prerequisiteButton == null)
            {
                continue;
            }

            if (!_buttonToEntry.TryGetValue(prerequisiteButton, out TechEntry prerequisiteEntry))
            {
                return false;
            }

            if (!prerequisiteEntry.researched)
            {
                return false;
            }
        }

        return true;
    }

    private string GetPrerequisiteNames(TechEntry entry)
    {
        if (entry.prerequisiteTechButtons == null || entry.prerequisiteTechButtons.Count == 0)
        {
            return "无";
        }

        List<string> names = new();
        foreach (Button prerequisiteButton in entry.prerequisiteTechButtons)
        {
            if (prerequisiteButton == null)
            {
                continue;
            }

            if (_buttonToEntry.TryGetValue(prerequisiteButton, out TechEntry prerequisiteEntry))
            {
                names.Add(string.IsNullOrEmpty(prerequisiteEntry.techName) ? prerequisiteButton.name : prerequisiteEntry.techName);
            }
            else
            {
                names.Add(prerequisiteButton.name);
            }
        }

        return names.Count == 0 ? "无" : string.Join("、", names);
    }

    /// <summary>
    /// 获取科技点消耗，最小为 1。
    /// </summary>
    private static int GetTechCost(TechEntry entry)
    {
        if (entry == null)
        {
            return 1;
        }

        return Mathf.Max(1, entry.techCost);
    }

    /// <summary>
    /// 科技生效入口：将科技文本效果映射到 Camp 运行时数值。
    /// </summary>
    private void ApplyTechEffectToCamp(TechEntry entry)
    {
        if (entry == null)
        {
            return;
        }

        if (_playerCamp == null)
        {
            TryBindCampChangedEvent();
        }

        if (_playerCamp == null)
        {
            return;
        }

        string mergedText = $"{entry.techName} {entry.techEffect}";
        int effectValue = ExtractFirstInt(mergedText, 0);
        bool hasPercent = mergedText.Contains("%");

        // 兵种数值
        if (ContainsAny(mergedText, "近战") && ContainsAny(mergedText, "生命", "血量", "HP"))
        {
            ApplyPercent(ref _playerCamp.unitCloseHpMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "远程") && ContainsAny(mergedText, "生命", "血量", "HP"))
        {
            ApplyPercent(ref _playerCamp.unitFarHpMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "近战") && ContainsAny(mergedText, "攻击"))
        {
            ApplyPercent(ref _playerCamp.unitCloseAtkMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "远程") && ContainsAny(mergedText, "攻击"))
        {
            ApplyPercent(ref _playerCamp.unitFarAtkMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "全兵种", "全部", "联合战术") && ContainsAny(mergedText, "攻击"))
        {
            ApplyPercent(ref _playerCamp.unitCloseAtkMultiplier, effectValue);
            ApplyPercent(ref _playerCamp.unitFarAtkMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "射程"))
        {
            _playerCamp.unitFarRangeBonus += Mathf.Max(0, effectValue == 0 ? 1 : Mathf.Abs(effectValue));
        }

        if (ContainsAny(mergedText, "移动") && ContainsAny(mergedText, "消耗"))
        {
            _playerCamp.unitMovementCostDelta += GetSignedDelta(mergedText, effectValue == 0 ? 1 : effectValue);
        }

        // 经济与建筑联动
        if (ContainsAny(mergedText, "采集", "资源") && ContainsAny(mergedText, "效率", "%"))
        {
            ApplyPercent(ref _playerCamp.resourceYieldMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "税收", "货币收入", "征收") && hasPercent)
        {
            ApplyPercent(ref _playerCamp.taxIncomeMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "每回合") && ContainsAny(mergedText, "货币") && !hasPercent)
        {
            _playerCamp.turnEndEconomyFlatBonus += Mathf.Max(0, effectValue == 0 ? 1 : Mathf.Abs(effectValue));
        }

        if (ContainsAny(mergedText, "科技点") && ContainsAny(mergedText, "每回合"))
        {
            _playerCamp.turnEndTechPointBonus += Mathf.Max(1, effectValue == 0 ? 1 : Mathf.Abs(effectValue));
        }

        if (ContainsAny(mergedText, "扩张"))
        {
            _playerCamp.buildingExpandFlatBonus += Mathf.Max(1, effectValue == 0 ? 1 : Mathf.Abs(effectValue));
        }

        if (ContainsAny(mergedText, "生产效率", "产兵效率"))
        {
            ApplyPercent(ref _playerCamp.buildingProductionEfficiencyMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "建筑") && ContainsAny(mergedText, "生命", "防御"))
        {
            ApplyPercent(ref _playerCamp.buildingHpMultiplier, effectValue);
            ClampBuildingHpToNewMax(_playerCamp);
        }

        if (ContainsAny(mergedText, "人口") && ContainsAny(mergedText, "增长"))
        {
            ApplyPercent(ref _playerCamp.populationGrowthMultiplier, effectValue);
        }

        if (ContainsAny(mergedText, "粮食") && ContainsAny(mergedText, "消耗"))
        {
            int signed = GetSignedDelta(mergedText, effectValue == 0 ? 10 : effectValue);
            float multiplier = 1f + signed / 100f;
            _playerCamp.foodConsumptionMultiplier = Mathf.Max(0.1f, _playerCamp.foodConsumptionMultiplier * Mathf.Max(0.1f, multiplier));
        }

        if (ContainsAny(mergedText, "道具") && ContainsAny(mergedText, "额外", "可使用", "上限"))
        {
            _playerCamp.extraPropertyUsePerTurn += Mathf.Max(1, effectValue == 0 ? 1 : Mathf.Abs(effectValue));
        }

        // 通知 UI 刷新：+0 不改变实际货币值，只触发 Camp.OnChanged。
        _playerCamp.AddCurrency(0);
    }

    /// <summary>
    /// 将建筑当前血量限制在新上限内，避免研究后出现越界血量。
    /// </summary>
    private static void ClampBuildingHpToNewMax(Camp camp)
    {
        if (camp == null || camp.buildings == null)
        {
            return;
        }

        foreach (var building in camp.buildings)
        {
            if (building == null)
            {
                continue;
            }

            int baseMaxHp = BuildingDb.Instance.lv2HP[building.type][building.level];
            int newMaxHp = camp.ApplyBuildingMaxHp(baseMaxHp);
            if (building.hp > newMaxHp)
            {
                building.hp = newMaxHp;
            }
        }
    }

    private static bool ContainsAny(string text, params string[] keywords)
    {
        if (string.IsNullOrEmpty(text) || keywords == null)
        {
            return false;
        }

        for (int i = 0; i < keywords.Length; i++)
        {
            string keyword = keywords[i];
            if (!string.IsNullOrEmpty(keyword) && text.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static int ExtractFirstInt(string text, int fallback)
    {
        if (string.IsNullOrEmpty(text))
        {
            return fallback;
        }

        Match match = Regex.Match(text, "-?\\d+");
        if (!match.Success)
        {
            return fallback;
        }

        if (int.TryParse(match.Value, out int value))
        {
            return value;
        }

        return fallback;
    }

    /// <summary>
    /// 根据文字语义推断增减方向：包含“降低/减少/下调/-”则视为负值。
    /// </summary>
    private static int GetSignedDelta(string text, int absValue)
    {
        int magnitude = Mathf.Abs(absValue);
        bool isNegative = ContainsAny(text, "降低", "减少", "下调") || text.Contains("-");
        return isNegative ? -magnitude : magnitude;
    }

    private static void ApplyPercent(ref float multiplier, int percent)
    {
        int safePercent = Mathf.Abs(percent);
        if (safePercent <= 0)
        {
            return;
        }

        multiplier = Mathf.Max(0.1f, multiplier * (1f + safePercent / 100f));
    }

    private int GetCurrentCampLevel()
    {
        try
        {
            if (CampDb.Instance != null && CampDb.Instance.playerCamp != null)
            {
                return CampDb.Instance.playerCamp.level;
            }
        }
        catch
        {
            // 某些测试场景可能拿不到 CampDb，这里回退到调试等级。
        }

        return Mathf.Max(1, debugFallbackLevel);
    }

    private static GameObject FindChildByName(GameObject root, string childName)
    {
        if (root == null)
        {
            return null;
        }

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        foreach (Transform t in transforms)
        {
            if (t.gameObject.name == childName)
            {
                return t.gameObject;
            }
        }

        return null;
    }

    private static T FindComponentByNameInRoot<T>(GameObject root, string childName) where T : Component
    {
        GameObject obj = FindChildByName(root, childName);
        if (obj == null)
        {
            return null;
        }

        return obj.GetComponent<T>();
    }
}
