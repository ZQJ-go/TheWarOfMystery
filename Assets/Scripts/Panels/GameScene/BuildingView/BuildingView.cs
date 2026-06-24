using System.Collections.Generic;
using BuildingSystem;
using CampSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/*
 * 建筑界面视图
 * 1. 显示建筑卡片
 * 2. 支持按建筑分类切换
 * 3. 军营在“未解锁蓝图”时显示缺少蓝图并禁用
 */
public class BuildingView : BasePanel
{
    private static readonly string _path = "Prefabs/Panels/GameScene/BuildingView/BuildingView";
    private static readonly string _name = "BuildingView";
    public static new UIType uiType = new UIType(_name, _path);

    private GameObject _buildingList;
    private GameObject _buildingCardPrefab;
    private Button _cityButton;
    private Button _battleButton;
    private Button _economyButton;

    private readonly Dictionary<BuildingTotalType, List<GameObject>> _buildingCardObjectsByType = new()
    {
        { BuildingTotalType.城市, new List<GameObject>() },
        { BuildingTotalType.军事, new List<GameObject>() },
        { BuildingTotalType.经济, new List<GameObject>() }
    };

    // 用于快速更新“军营蓝图锁定”状态
    private readonly Dictionary<BuildingType, GameObject> _cardByBuildingType = new();
    private readonly Dictionary<BuildingType, TextMeshProUGUI> _cardNameTextByBuildingType = new();
    private readonly Dictionary<BuildingType, Color> _defaultCardNameColorByBuildingType = new();

    private BuildingTotalType _currentBuildingTotalType = BuildingTotalType.经济;
    private readonly Color _blueprintMissingColor = new Color(0.86f, 0.22f, 0.22f, 1f);

    public BuildingView(UIType uIType) : base(uIType)
    {
    }

    public override void OnStart()
    {
        base.OnStart();

        _buildingList = UIMethods.Instance.FindObjectInChildren(activeObj, "BuildingList");
        _buildingCardPrefab = Resources.Load<GameObject>("Prefabs/Panels/GameScene/BuildingView/BuildingCard");

        BindCategoryButtons();
        BuildCards();
        ApplyBarracksBlueprintState();
    }

    private void BindCategoryButtons()
    {
        _cityButton = UIMethods.Instance.FindObjectInChildren(activeObj, "CityBuilding").GetComponent<Button>();
        _battleButton = UIMethods.Instance.FindObjectInChildren(activeObj, "BattleBuilding").GetComponent<Button>();
        _economyButton = UIMethods.Instance.FindObjectInChildren(activeObj, "EconomyBuilding").GetComponent<Button>();

        _cityButton.onClick.RemoveAllListeners();
        _battleButton.onClick.RemoveAllListeners();
        _economyButton.onClick.RemoveAllListeners();

        _cityButton.onClick.AddListener(() => BuildingController.Instance.SetBuildingTotalType(BuildingTotalType.城市));
        _battleButton.onClick.AddListener(() => BuildingController.Instance.SetBuildingTotalType(BuildingTotalType.军事));
        _economyButton.onClick.AddListener(() => BuildingController.Instance.SetBuildingTotalType(BuildingTotalType.经济));
    }

    private void BuildCards()
    {
        foreach (var buildingType in System.Enum.GetValues(typeof(BuildingType)))
        {
            BuildingType currentBuildingType = (BuildingType)buildingType;
            if (currentBuildingType == BuildingType.无 || currentBuildingType == BuildingType.主城)
            {
                continue;
            }

            BuildingTotalType buildingTotalType = BuildingFactory.Instance.GetBuildingTotalType(currentBuildingType);
            if (!_buildingCardObjectsByType.ContainsKey(buildingTotalType))
            {
                Debug.LogWarning($"建筑总类型未初始化：{buildingTotalType}");
                continue;
            }

            GameObject buildingCardObj = GameObject.Instantiate(_buildingCardPrefab, _buildingList.transform);
            buildingCardObj.name = $"{currentBuildingType}Card";

            TextMeshProUGUI nameText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(buildingCardObj, "Name");
            if (nameText != null)
            {
                nameText.text = currentBuildingType.ToString();
                _cardNameTextByBuildingType[currentBuildingType] = nameText;
                _defaultCardNameColorByBuildingType[currentBuildingType] = nameText.color;
            }

            Sprite icon = Resources.Load<Sprite>($"Art/Tiles/{currentBuildingType}_{CampDb.Instance.playerCamp.type}");
            UIMethods.Instance.GetComponentInChildren<Image>(buildingCardObj, "Image").sprite = icon;

            Button cardButton = buildingCardObj.GetComponent<Button>();
            cardButton.onClick.AddListener(() =>
            {
                // 军营需要蓝图解锁，未解锁时不允许选择建造。
                if (currentBuildingType == BuildingType.军营 && !CampDb.Instance.playerCamp.isBarracksBlueprintUnlocked)
                {
                    Debug.LogWarning("缺少军营蓝图，无法选择建造军营。");
                    return;
                }

                MapBlockController.buildingTypeToConstruct = currentBuildingType;
                Debug.Log($"选择建造 {currentBuildingType}");
            });

            buildingCardObj.SetActive(false);
            _buildingCardObjectsByType[buildingTotalType].Add(buildingCardObj);
            _cardByBuildingType[currentBuildingType] = buildingCardObj;
        }
    }

    public void UpdateView(BuildingModel model)
    {
        if (_currentBuildingTotalType != model.selectedBuildingTotalType)
        {
            if (_buildingCardObjectsByType.TryGetValue(_currentBuildingTotalType, out List<GameObject> currentCards))
            {
                foreach (GameObject card in currentCards)
                {
                    card.SetActive(false);
                    card.transform.SetParent(null, false);
                }
            }

            if (_buildingCardObjectsByType.TryGetValue(model.selectedBuildingTotalType, out List<GameObject> newCards))
            {
                foreach (GameObject card in newCards)
                {
                    card.SetActive(true);
                    card.transform.SetParent(_buildingList.transform, false);
                }
            }
        }

        _currentBuildingTotalType = model.selectedBuildingTotalType;
        ApplyBarracksBlueprintState();
    }

    /// <summary>
    /// 根据“军营蓝图解锁状态”更新军营卡片交互和文案。
    /// </summary>
    private void ApplyBarracksBlueprintState()
    {
        if (!_cardByBuildingType.TryGetValue(BuildingType.军营, out GameObject barracksCard))
        {
            return;
        }

        bool unlocked = CampDb.Instance.playerCamp.isBarracksBlueprintUnlocked;
        Button barracksButton = barracksCard.GetComponent<Button>();
        if (barracksButton != null)
        {
            barracksButton.interactable = unlocked;
        }

        if (_cardNameTextByBuildingType.TryGetValue(BuildingType.军营, out TextMeshProUGUI nameText))
        {
            if (unlocked)
            {
                nameText.text = BuildingType.军营.ToString();
                if (_defaultCardNameColorByBuildingType.TryGetValue(BuildingType.军营, out Color defaultColor))
                {
                    nameText.color = defaultColor;
                }
            }
            else
            {
                nameText.text = $"{BuildingType.军营}（缺少蓝图）";
                nameText.color = _blueprintMissingColor;
            }
        }
    }
}
