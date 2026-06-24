using System.Collections.Generic;
using System.Linq;
using CampSystem;
using PropertySystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class ShopView : BasePanel
{
    private static readonly string _name = "ShopView";
    private static readonly string _path = "Prefabs/Panels/GameScene/ShopView/ShopView";
    public static new UIType uiType = new(_name, _path);

    private GameObject _itemPrefab; // 道具预制体
    private GameObject _itemContainer; // 道具容器
    private readonly List<GameObject> _itemInstances = new(); // 已实例化的道具列表
    private ShopController _controller;
    public ShopView(UIType uiType) : base(uiType)
    {
    }

    public override void OnStart()
    {
        base.OnStart();
        _itemContainer = UIMethods.Instance.FindObjectInChildren(activeObj, "Properties");
        _itemPrefab = Resources.Load<GameObject>("Prefabs/Panels/GameScene/ShopView/ItemPrefab");
        _controller = UIMethods.Instance.GetComponent<ShopController>(activeObj);
    }

    private GameObject GenItemPrefab(PropertyType propertyType, int index, bool isLocked)
    {
        Debug.Log($"生成道具预制体：{propertyType}，索引：{index}，锁定状态：{isLocked}");
        var itemInstance = GameObject.Instantiate(_itemPrefab, _itemContainer.transform);
        UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(itemInstance, "Price").text = $"{PropertyBase.GetCost(propertyType)}";
        switch(propertyType)
        {
            case PropertyType.侦查卷轴:
            case PropertyType.传送卷轴:
            case PropertyType.撤退卷轴:
                UIMethods.Instance.GetComponentInChildren<Image>(itemInstance, "Img").sprite = Resources.Load<Sprite>("Art/UI/ShopView/卷轴道具");
                break;
            case PropertyType.增援号角:
            case PropertyType.治疗药剂:
            case PropertyType.蓝图碎片:
            case PropertyType.行动力恢复:
                UIMethods.Instance.GetComponentInChildren<Image>(itemInstance, "Img").sprite = Resources.Load<Sprite>("Art/UI/ShopView/其他道具");
                break;
            case PropertyType.经验书:
                UIMethods.Instance.GetComponentInChildren<Image>(itemInstance, "Img").sprite = Resources.Load<Sprite>("Art/UI/ShopView/加速卡道具");
                break;
            default:
                throw new System.Exception($"未定义的道具类型：{propertyType}");
        }
        // 显式做变量快照，避免监听器闭包引用到变化中的外部变量。
        int capturedIndex = index;
        PropertyType capturedPropertyType = propertyType;
        GameObject capturedItemInstance = itemInstance;
        itemInstance.GetComponent<PropertyInfoView>().infoText = $"{capturedPropertyType.ToString()}\n{PropertyDataBase.Instance.descriptions[capturedPropertyType]}";
        itemInstance.GetComponent<PropertyInfoView>().infoView = _controller.tip;

        var buttons = itemInstance.GetComponentsInChildren<Button>();
        foreach (var btn in buttons)
        {
            btn.onClick.AddListener(() =>
            {
                if (CampDb.Instance.playerCamp.currency >= PropertyBase.GetCost(capturedPropertyType))
                {
                    try
                    {
                        CampDb.Instance.playerCamp.AddProperties(PropertyFactory.Instance.CreateProperty(capturedPropertyType));
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError(e.Message);
                        return;
                    }

                    CampDb.Instance.playerCamp.AddCurrency(-PropertyBase.GetCost(capturedPropertyType));
                    Debug.Log($"购买了{capturedPropertyType}，剩余货币：{CampDb.Instance.playerCamp.currency}");
                    if (capturedItemInstance != null)
                    {
                        GameObject.Destroy(capturedItemInstance);
                        _controller.Purchase(capturedIndex);
                    }
                }
                else
                {
                    Debug.Log("货币不足，无法购买！");
                }
            });
        }

        var lockToggle = UIMethods.Instance.GetComponentInChildren<Toggle>(itemInstance, "Lock");
        lockToggle.isOn = isLocked;
        lockToggle.onValueChanged.AddListener(isOn =>
        {
            _controller.SetLock(capturedIndex, isOn);
            if(isOn)
            {
                Debug.Log($"锁定了{capturedPropertyType}，它将保留在下一轮商店刷新中");
            }
            else
            {
                Debug.Log($"解锁了{capturedPropertyType}，它可能会在下一轮商店刷新中被替换");
            }
        });
        return itemInstance;
    }

    public void UpdateView(ShopModel model)
    {
        // 关键保护：当商店界面已被销毁或依赖对象为空时，直接跳过刷新，避免 MissingReferenceException。
        if (model == null || model.propertyBases == null || _itemContainer == null || _itemPrefab == null || activeObj == null)
        {
            return;
        }

        foreach (var item in _itemInstances)
        {
            if (item != null)
            {
                GameObject.Destroy(item);
            }
        }
        _itemInstances.Clear();

        for (int index = 0; index < model.propertyBases.Count; index++)
        {
            var propertyType = model.propertyBases[index];
            if (_itemContainer == null)
            {
                // 关键保护：刷新过程中如果面板被关闭，立即停止后续创建。
                break;
            }

            var itemInstance = GenItemPrefab(propertyType.Key, index, model.propertyBases[index].Value);
            _itemInstances.Add(itemInstance);
        }
    }
}
