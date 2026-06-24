using System.Collections;
using System.Collections.Generic;
using BuildingSystem;
using CampSystem;
using JetBrains.Annotations;
using MapSystem;
using PropertySystem;
using UnitSystem;
using UnityEngine;
using UnityEngine.Events;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class MapBlockController : MonoBehaviour
{
    public static BuildingType buildingTypeToConstruct; // 当前选择的要建造的建筑类型，由建筑建造界面设置
    private static PropertyBase _propertyToUse;
    private static SpriteRenderer _selectedBlockOutline; // 当前选择的地块边框，用于在选择单位作为道具目标时高亮显示
    private static SpriteRenderer selectedBlockOutline
    {
        get => _selectedBlockOutline;
        set
        {
            if (_selectedBlockOutline != null)
            {
                _selectedBlockOutline.sortingLayerName = "HideGroundBorder"; // 取消之前选择的地块的高亮显示
            }
            _selectedBlockOutline = value;
            if (_selectedBlockOutline != null)
            {
                _selectedBlockOutline.sortingLayerName = "VisibleGroundBorder"; // 将新选择的地块的边框改为可见层，使其高亮显示
            }
        }
    }
    public static PropertyBase propertyToUse
    {
        get => _propertyToUse;
        set
        {
            if (value is IEffectOnCamp)
            {
                CampDb.Instance.playerCamp.UseProperties(value, null, null); // 如果道具是对阵营生效的，直接使用并不需要选择目标
                _propertyToUse = null; // 使用后重置选择的道具
            }
            else
            {
                _propertyToUse = value;
            }
        }
    } // 当前选择的要使用的道具，由道具界面设置
    public static UnitBase unitToUse; // 当前选择的要使用道具的单位，由道具界面设置
    private GameObject _fog; // 用于遮罩未探索区域的预制体
    public GameObject front, back, left, right; // 地块四个方向的边界预制体，用于在地块边缘显示边界，增加地图的美观度和可玩性

    public static bool TryBuildingConstruction(BuildingType type, MapBlock mapBlock, Camp camp)
    {
        if (type == BuildingType.无)
        {
            Debug.LogWarning("未选择建筑类型，无法建造");
            return false;
        }
        try
        {
            BuildingFactory.CreateBuilding(type, mapBlock, camp);
            return true;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"建造建筑失败：{ex.Message}");
            return false;
        }
    }
    public UnityAction onLeftMouseClicked, onRightMouseClicked; // 地块被点击时的事件
    public float timeCnt = 0; // 鼠标悬停时间计数器
    public readonly float hoverThreshold = 2f; // 鼠标悬停触发事件的时间阈值
    public GameObject blockInfoView; // 地块信息界面预制体，用于在显示地块的详细信息，包含地块类型、资源类型和资源等级等信息
    public UnityAction onHoverToThreshold, onHoverEnd; // 鼠标悬停时的事件
    private bool isShowInfoView = false; // 是否正在悬停
    public MapBlock mapBlock; // 当前地块的数据模型
    public SpriteRenderer outline; // 用于显示地块边框的预制体

    private void OnMouseOver()
    {
        if (Input.GetMouseButtonDown(1)) // 右键点击
        {
            if (propertyToUse != null)
            {
                propertyToUse = null; // 右键点击取消当前选择的道具
                return; // 取消选择道具后不触发普通的右键点击事件
            }
            onRightMouseClicked?.Invoke();
        }


        if (!mapBlock.isExploredByCamp[CampDb.Instance.playerCamp.type]) return; // 如果当前地块未被玩家阵营探索过，则不显示信息界面
        timeCnt += Time.deltaTime;
        if (Input.GetMouseButtonDown(0)) // 左键点击
        {
            //Debug.Log(mapBlock.owner);
            if (buildingTypeToConstruct != BuildingType.无)
            {
                // 如果当前选择了要建造的建筑类型，则尝试建造
                if (TryBuildingConstruction(buildingTypeToConstruct, mapBlock, CampDb.Instance.playerCamp))
                {
                    Debug.Log($"成功建造{buildingTypeToConstruct}在地块({mapBlock.x},{mapBlock.y})");
                    buildingTypeToConstruct = BuildingType.无; // 建造成功后重置选择的建筑类型
                }
                else
                {
                    Debug.LogWarning($"无法在地块({mapBlock.x},{mapBlock.y})建造{buildingTypeToConstruct}");
                }
                return; // 无论建造成功与否，都不触发普通的点击事件
            }
            if (propertyToUse != null)
            {
                try
                {
                    bool propertyUsed = false;
                    if (propertyToUse is IEffectOnBlock && propertyToUse is IEffectOnUnit)
                    {
                        if (unitToUse == null)
                        {
                            if (mapBlock.unit == null)
                            {
                                throw new System.Exception("请选择一个单位作为道具的目标！");
                            }
                            unitToUse = mapBlock.unit; // 如果第一次选择了道具但没有选择单位，则默认对地块上的单位使用道具
                            Debug.Log($"默认选择了地块({mapBlock.x},{mapBlock.y})上的单位{unitToUse?.type}作为道具{propertyToUse.type}的目标");
                            selectedBlockOutline = outline; // 高亮显示当前地块的边框，提示玩家选择了地块上的单位作为道具目标
                            return; // 选择了单位后不触发普通的点击事件，等待下一次点击来使用道具
                        }
                        else
                        {
                            // 如果道具是单位与地块交互的，并且第一次选择了单位，则对选择的地块使用道具
                            propertyUsed = CampDb.Instance.playerCamp.UseProperties(propertyToUse, mapBlock, unitToUse);
                            if (propertyUsed)
                            {
                                unitToUse = null; // 使用成功后重置选择的单位
                                selectedBlockOutline = null; // 取消地块边框的高亮显示
                            }
                        }
                    }
                    else
                    {
                        propertyUsed = CampDb.Instance.playerCamp.UseProperties(propertyToUse, mapBlock, mapBlock.unit);
                    }

                    if (propertyUsed)
                    {
                        Debug.Log($"成功使用道具{propertyToUse.type}在地块({mapBlock.x},{mapBlock.y})");
                        propertyToUse = null; // 使用成功后重置选择的道具
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"无法使用道具{propertyToUse.type}在地块({mapBlock.x},{mapBlock.y})：{ex.Message}");
                }
                return; // 无论使用成功与否，都不触发普通的点击事件
            }
            selectedBlockOutline = outline; // 高亮显示当前地块的边框，提示玩家选择了这个地块
            onLeftMouseClicked?.Invoke();
        }
        if (timeCnt >= hoverThreshold && !isShowInfoView)
        {
            onHoverToThreshold?.Invoke();
            isShowInfoView = true;
        }

    }
    private void OnMouseExit()
    {
        timeCnt = 0; // 鼠标离开时重置计数器
        isShowInfoView = false;
        onHoverEnd.Invoke();
    }
    public Color GetColor(CampType campType)
    {
        switch (campType)
        {
            case CampType.无:
                return Color.clear;
            case CampType.人类:
                return Color.blue;
            case CampType.兽人:
                return Color.green;
            case CampType.半神:
                return Color.yellow;
            default:
                return Color.clear;
        }
    }

    /// <summary>
    /// 根据当前地块的归属情况重绘地块边界的显示状态
    /// 如果地块边缘与不同归属的地块相邻，则显示边界；如果相邻地块归属相同或相邻位置没有地块，则不显示边界
    /// </summary>
    public void RepaintBorder()
    {
        if (mapBlock.owner == CampType.无)
        {
            left.SetActive(false);
            right.SetActive(false);
            back.SetActive(false);
            front.SetActive(false);
            return;
        }

        bool check(int dx, int dy)
        {
            MapBlock mb = MapGenerator.Instance.GetMapBlock(new Vector2Int(mapBlock.x + dx, mapBlock.y + dy));
            if(mb == null)return true; // 如果相邻位置没有地块，则显示边界
            if(mb.owner == CampType.无)return true; // 如果相邻地块无主，则显示边界
            if(mb.ownerBuilding == null)return true; // 如果相邻地块没有建筑，则显示边界
            if(mb.ownerBuilding != mapBlock.ownerBuilding)return true; // 如果相邻地块的建筑与当前地块的建筑相同，则不显示边界
            return false;
        }
        // Debug.Log($"重绘地块({mapBlock.x},{mapBlock.y})的边界，当前归属：{mapBlock.owner}");
        if (check(-1, 0))
        {
            left.SetActive(true);
        }
        else
        {
            left.SetActive(false);
        }
        if (check(1, 0))
        {
            right.SetActive(true);
        }
        else
        {
            right.SetActive(false);
        }
        if (check(0, -1))
        {
            back.SetActive(true);
        }
        else
        {
            back.SetActive(false);
        }
        if (check(0, 1))
        {
            front.SetActive(true);
        }
        else
        {
            front.SetActive(false);
        }
        left.GetComponent<SpriteRenderer>().color = GetColor(mapBlock.owner);
        right.GetComponent<SpriteRenderer>().color = GetColor(mapBlock.owner);
        back.GetComponent<SpriteRenderer>().color = GetColor(mapBlock.owner);
        front.GetComponent<SpriteRenderer>().color = GetColor(mapBlock.owner);
    }
    /// <summary>
    /// 地块所属阵营改变时调用，根据新的阵营类型改变地块颜色
    /// </summary>
    /// <param name="newOwner"></param>
    public void OnOwnerChanged(CampType prevOwner)
    {
        if (prevOwner != CampType.无)
        {
            CampDb.Instance.GetCamp(prevOwner).RepaintAllBorder(); // 之前的阵营边界可能会变，所以需要重绘之前的阵营的所有边界
        }
        if (mapBlock.owner != CampType.无)
        {
            CampDb.Instance.GetCamp(mapBlock.owner).RepaintAllBorder(); // 新的阵营边界可能会变，所以需要重绘新的阵营的所有边界
        }
        RepaintBorder(); // 最后重绘当前地块的边界，确保边界显示正确
    }

    private void Start()
    {
        Transform fogTransform = transform.Find("Fog");
        if (fogTransform == null)
        {
            Debug.LogError("未找到名为'Fog'的子对象，请确保地块预制体中有一个名为'Fog'的子对象用于遮罩。");
            return;
        }

        _fog = fogTransform.gameObject; // 获取遮罩对象
        _fog.GetComponent<SpriteRenderer>().color = new Color(0.78f, 0.78f, 0.78f, 1f); // 初始状态为灰色遮罩

        if (mapBlock != null)
        {
            mapBlock.OnFogStateChanged += UpdateFog;
        }

        UpdateFog();
    }

    private void OnDestroy()
    {
        if (mapBlock != null)
        {
            mapBlock.OnFogStateChanged -= UpdateFog;
        }
    }
    public void UpdateFog()
    {
        if (_fog == null)
        {
            return;
        }

        CampType playerCampType = CampDb.Instance.playerCamp.type;
        SpriteRenderer fogRenderer = _fog.GetComponent<SpriteRenderer>();
        Transform mainSlot = transform.Find("mainSlot");

        // 如果当前地块未被玩家阵营探索过，则显示遮罩
        if (!mapBlock.isExploredByCamp[playerCampType])
        {
            fogRenderer.color = new Color(0.78f, 0.78f, 0.78f, 1f); // 未探索：不透明灰色遮罩
            foreach (Transform item in mainSlot)
            {
                item.gameObject.SetActive(false);
            }
        }
        else if (!mapBlock.isVisibleToCamp[playerCampType])
        {
            fogRenderer.color = new Color(0.78f, 0.78f, 0.78f, 0.5f); // 已探索但不可见：半透明白色遮罩
            if (mainSlot == null)
            {
                return;
            }

            foreach (Transform item in mainSlot)
            {
                item.gameObject.SetActive(true);
                foreach (SpriteRenderer renderer in item.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.sortingLayerName.StartsWith("Visible"))
                    {
                        renderer.sortingLayerName = renderer.sortingLayerName.Replace("Visible", ""); // 将可见层改为迷雾层，使其被遮罩遮住
                        // Debug.Log($"地块({mapBlock.x},{mapBlock.y})的{renderer.gameObject.name}改为{renderer.sortingLayerName}层");
                    }
                }
            }
        }
        else
        {
            fogRenderer.color = new Color(0.78f, 0.78f, 0.78f, 0f); // 可见：无迷雾
            if (mainSlot == null)
            {
                return;
            }

            foreach (Transform item in mainSlot)
            {
                item.gameObject.SetActive(true);
                foreach (SpriteRenderer renderer in item.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (renderer.sortingLayerName.StartsWith("Visible"))
                    {
                        continue; // 已经在可见层，无需修改
                    }
                    else
                    {
                        renderer.sortingLayerName = "Visible" + renderer.sortingLayerName; // 改为可见层，使其显示出来
                    }
                }
            }
        }
    }

    private void Update()
    {
    }
}
