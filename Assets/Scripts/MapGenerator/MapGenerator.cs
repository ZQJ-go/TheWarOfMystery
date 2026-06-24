using System.Collections;
using System.Collections.Generic;
using BuildingSystem;
using CampSystem;
using MapSystem;
using TurnSystem;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using WMGame.WMScript.Constant;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：地图生成器
 * 作者：sine5RAD
 */
public class MapGenerator : MonoBehaviour
{
    private static MapGenerator _instance;

    public static MapGenerator Instance => _instance != null ? _instance : FindObjectOfType<MapGenerator>();

    public List<GameObject> wasteLandTileCube;
    public List<GameObject> grasslandTileCube;
    public List<GameObject> mountainTileCube;
    public float noiseScale = 0.12f; // 柏林噪声缩放，值越小地形块越大
    public int seed; // 随机种子，保持不变可以生成同样的地图
    public float mountainMinStrength = 10000f; // 生成山脉所需的最小噪声强度，目前来看这个不会生成
    public float grasslandMinStrength = 0.2f; // 生成草地所需的最小噪声强度，低于这个值的地块将生成荒地

    public GameObject[,] tileInstances = new GameObject[WMConstant.MAP_WIDTH, WMConstant.MAP_HEIGHT];
    public MapBlock[,] mapBlocks = new MapBlock[WMConstant.MAP_WIDTH, WMConstant.MAP_HEIGHT];
    private MapModel _mapModel;
    public MapModel CurrentMapModel => _mapModel;
    public MapView mapView;
    public CampType playerCampType;// 玩家控制的阵营类型，在编辑器中设置，生成地图时主城会放在这个阵营对应的位置上
    public int lv;
    public GameObject slot;// 插槽预制体，用于把单位和建筑放在地块上，保持它们的位置和地块一致
    public List<GameObject> corns, woods, ores, oceans;// 资源预制体，用于在地块上显示资源，保持它们的位置和地块一致
    public int bounderySize = 10;// 地图边界的大小，边界内的地块将生成海洋，增加地图的美观度和可玩性
    public GameObject ocean;
    public GameObject blockInfoViewPrefab;// 地块信息界面预制体，用于在显示地块的详细信息，包含地块类型、资源类型和资源等级等信息

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        TurnController.Instance.lv = lv;
        ValidateReferences();

        const int maxGenerateAttempts = 100;
        for (int attempt = 0; attempt < maxGenerateAttempts; attempt++)
        {
            ClearGeneratedMapVisuals();

            if (seed == 0)
            {
                seed = Random.Range(0, int.MaxValue);
            }

            GenerateMap();
            InitializeMap();

            if (PutMainCity())
            {
                _mapModel = new MapModel(mapBlocks);
                _mapModel.AddListener(mapView.UpdateView);

                TurnController.Instance.InitTurn();// 初始化回合制系统，放在地图生成后，确保地图数据和主城信息已经准备好，可以正确地注册建筑和单位
                return;
            }

            seed = Random.Range(0, int.MaxValue);
        }

        throw new System.Exception("地图生成失败：重试多次后仍然无法生成三城互相可达的地图。");
    }

    /// <summary>
    /// 验证必要的引用是否已绑定，如果未绑定则抛出异常，防止后续代码因引用缺失而出现NullReferenceException
    /// </summary>
    /// <exception cref="System.ArgumentNullException"></exception>
    private void ValidateReferences()
    {
        if (wasteLandTileCube == null)
        {
            throw new System.ArgumentNullException(nameof(wasteLandTileCube), "MapGenerator 未绑定 wasteLandTileCube 预制体。");
        }

        if (grasslandTileCube == null)
        {
            throw new System.ArgumentNullException(nameof(grasslandTileCube), "MapGenerator 未绑定 grasslandTileCube 预制体。");
        }

        if (mountainTileCube == null)
        {
            throw new System.ArgumentNullException(nameof(mountainTileCube), "MapGenerator 未绑定 mountainTileCube 预制体。");
        }

        if (mapView == null)
        {
            throw new System.ArgumentNullException(nameof(mapView), "MapGenerator 未绑定 mapView。");
        }

        if (slot == null)
        {
            throw new System.ArgumentNullException(nameof(slot), "MapGenerator 未绑定 slot 预制体。");
        }
    }

    /// <summary>
    /// 生成地图数据，按照山地簇原点占比生成山地簇，剩余部分按照草地占比和荒地占比分布生成草地和荒地
    /// </summary>
    private void GenerateMap()
    {
        float safeNoiseScale = Mathf.Max(0.0001f, noiseScale);
        Random.InitState(seed);
        float xOffset = Random.Range(0f, 10000f);
        float yOffset = Random.Range(0f, 10000f);

        for (int i = 0; i < WMConstant.MAP_WIDTH; i++)
        {
            for (int j = 0; j < WMConstant.MAP_HEIGHT; j++)
            {
                float noise = Mathf.PerlinNoise(i * safeNoiseScale + xOffset, j * safeNoiseScale + yOffset);
                //Debug.Log($"({i}, {j}) noise: " + noise);

                #region 生成地块类型
                BlockType blockType;
                if (noise >= mountainMinStrength)
                {
                    blockType = BlockType.山脉;
                }
                else if (noise >= grasslandMinStrength)
                {
                    blockType = BlockType.草地;
                }
                else
                {
                    blockType = BlockType.荒地;
                }
                //Debug.Log($"({i}, {j}) block type: " + blockType);
                #endregion
                #region 生成资源类型和资源等级
                MapResourcesType resourceType;
                switch (blockType)
                {
                    case BlockType.荒地:
                    case BlockType.草地:
                        var rand = Random.Range(0f, 1f);
                        if (rand < 0.25f)
                        {
                            resourceType = MapResourcesType.森林;
                        }
                        else if (rand < 0.5f)
                        {
                            resourceType = MapResourcesType.矿石;
                        }
                        else if (rand < 0.75f)
                        {
                            resourceType = MapResourcesType.粮食;
                        }
                        else resourceType = MapResourcesType.无;
                        break;
                    default:
                        resourceType = MapResourcesType.无;
                        break;
                }
                int level = 0;
                if (resourceType != MapResourcesType.无)
                {
                    level = MapDb.Instance.GetRandomResourceLevel(resourceType);
                }

                mapBlocks[i, j] = new MapBlock
                {
                    x = i,
                    y = j,
                    type = blockType,
                    resource = resourceType,
                    resourceLevel = level
                };
                #endregion
            }
        }
    }

    /// <summary>
    /// 根据地图数据实例化地块预制体，并为每个地块添加点击事件，点击时调用MapModel的SelectBlock或SetEndBlock方法更新选中状态和路径
    /// </summary>
    /// <exception cref="System.Exception"></exception>
    private void InitializeMap()
    {
        /*
        #region 生成地图边界
        for (int i = 0 - bounderySize; i < WMConstant.MAP_WIDTH + bounderySize; i++)
        {
            for (int j = 0 - bounderySize; j < WMConstant.MAP_HEIGHT + bounderySize; j++)
            {
                if (i < 0 || i >= WMConstant.MAP_WIDTH || j < 0 || j >= WMConstant.MAP_HEIGHT)
                {
                    if (i >= -bounderySize && i < WMConstant.MAP_WIDTH + bounderySize && j >= -bounderySize && j < WMConstant.MAP_HEIGHT + bounderySize)
                    {
                        GameObject prefab = oceans[Random.Range(0, oceans.Count)];
                        GameObject tileInstance = Instantiate(prefab, new Vector3(i, 0.4f, j), Quaternion.Euler(90, 0, 0), ocean.transform);
                        tileInstance.name = $"Ocean_{i}_{j}";
                    }
                }
            }
        }
        #endregion
        */
        for (int i = 0; i < WMConstant.MAP_WIDTH; i++)
        {
            for (int j = 0; j < WMConstant.MAP_HEIGHT; j++)
            {
                BlockType blockType = mapBlocks[i, j].type;
                GameObject prefab;
                if (blockType == BlockType.荒地)
                {
                    prefab = wasteLandTileCube[Random.Range(0, wasteLandTileCube.Count)];
                }
                else if (blockType == BlockType.草地)
                {
                    prefab = grasslandTileCube[Random.Range(0, grasslandTileCube.Count)];
                }
                else if (blockType == BlockType.山脉)
                {
                    prefab = mountainTileCube[Random.Range(0, mountainTileCube.Count)];
                }
                else throw new System.Exception($"未知的地块类型: {blockType}");
                //Debug.Log($"Instantiating {blockType} tile at ({i}, {j})");

                if (prefab == null)
                {
                    throw new System.ArgumentNullException(nameof(prefab), $"地块 {blockType} 对应的预制体为空，请检查 MapGenerator 组件上的预制体绑定。");
                }

                GameObject tileInstance = Instantiate(prefab, new Vector3(i, 0, j), Quaternion.identity, transform);
                tileInstance.name = $"{mapBlocks[i, j].type}_{i}_{j}";
                tileInstances[i, j] = tileInstance;

                PlaceSlotsOnUp(tileInstance);// 在地块上放置插槽，方便单位和建筑放置在地块上，并保持位置一致

                #region 显示资源
                var slot = UIMethods.Instance.FindObjectInChildren(tileInstance, "mainSlot");
                if (true)
                {
                    for (int childIndex = slot.transform.childCount - 1; childIndex >= 0; childIndex--)
                    {
                        Destroy(slot.transform.GetChild(childIndex).gameObject);
                    }

                    GameObject resourcePrefab = null;
                    switch (mapBlocks[i, j].resource)
                    {
                        case MapResourcesType.森林:
                            resourcePrefab = woods[Random.Range(0, woods.Count)];
                            break;
                        case MapResourcesType.矿石:
                            resourcePrefab = ores[Random.Range(0, ores.Count)];
                            break;
                        case MapResourcesType.粮食:
                            resourcePrefab = corns[Random.Range(0, corns.Count)];
                            break;
                    }

                    if (resourcePrefab != null)
                    {
                        GameObject resourceInstance = Instantiate(resourcePrefab, slot.transform);

                        //float scale = 0.2f + 0.05f * mapBlocks[i, j].resourceLevel; // 根据资源等级调整资源显示的大小，等级越高显示越大
                        float scale = 0.4f;
                        resourceInstance.transform.localScale *= scale;
                        resourceInstance.transform.localPosition = Vector3.zero;

                        resourceInstance.name = $"{mapBlocks[i, j].resource}";
                    }
                }
                #endregion


                #region 绑定地块事件
                // 将循环变量复制到局部变量，避免闭包问题。
                // C#好复杂，我不想干了我要去玩原神QAQ
                int x = i, y = j;
                MapBlockController controller = tileInstance.GetComponentInChildren<MapBlockController>();
                controller.mapBlock = mapBlocks[x, y]; // 将地块数据模型赋值给控制器，方便在事件中访问和修改地块数据
                if (controller == null)
                {
                    throw new System.ArgumentNullException(nameof(controller), $"预制体 {prefab.name} 缺少 MapBlockController 组件。");
                }

                controller.onLeftMouseClicked += () =>
                {
                    _mapModel.SelectBlock(mapBlocks[x, y]);
                };
                controller.onRightMouseClicked += () =>
                {
                    _mapModel.SetEndBlock(mapBlocks[x, y]);
                };
                controller.onHoverToThreshold += () =>
                {
                    blockInfoViewPrefab.SetActive(true);
                    // 将鼠标屏幕坐标转换到 Up 平面上的坐标，并放置信息面板。
                    Transform upTransform = tileInstance.transform.Find("Up");
                    if (upTransform != null && Camera.main != null)
                    {
                        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                        Plane upPlane = new Plane(upTransform.up, upTransform.position);

                        if (upPlane.Raycast(ray, out float enter))
                        {
                            Vector3 worldPointOnUp = ray.GetPoint(enter);
                            Vector3 localPointOnUp = upTransform.InverseTransformPoint(worldPointOnUp);
                            blockInfoViewPrefab.transform.position = upTransform.TransformPoint(localPointOnUp);
                        }
                        else
                        {
                            blockInfoViewPrefab.transform.position = upTransform.position;
                        }
                    }
                    blockInfoViewPrefab.GetComponent<BlockInfoView>().ShowInfo(mapBlocks[x, y]);
                };
                controller.onHoverEnd += () =>
                {
                    blockInfoViewPrefab.SetActive(false);
                };
                mapBlocks[x, y].OnOwnerChange += (campType) =>
                {
                    controller.OnOwnerChanged(campType);
                };
                #endregion
            }
        }
    }

    private void ClearGeneratedMapVisuals()
    {
        for (int i = 0; i < WMConstant.MAP_WIDTH; i++)
        {
            for (int j = 0; j < WMConstant.MAP_HEIGHT; j++)
            {
                if (tileInstances[i, j] != null)
                {
                    Destroy(tileInstances[i, j]);
                    tileInstances[i, j] = null;
                }

                mapBlocks[i, j] = null;
            }
        }
    }

    ///<summary>
    /// 在地块的up子物体上放置插槽，up子物体是地块预制体上的一个空物体，位于地块的正上方，作为单位和建筑的父物体，保持它们的位置和地块一致
    /// 每个地块的up上会放置一个名为mainSlot的插槽，位于up的中心位置，另外还会随机放置5个随机插槽，位置在up的范围内，且与mainSlot和其他随机插槽保持一定的距离，避免重叠
    /// </summary> <param name="tileInstance">地块实例</param>
    private void PlaceSlotsOnUp(GameObject tileInstance)
    {
        Transform upTransform = tileInstance.transform.Find("Up");
        if (upTransform == null)
        {
            Debug.LogWarning($"{tileInstance.name} 下未找到名为 Up 的子物体，跳过 slot 放置。");
            return;
        }

        Vector3 center = upTransform.position;
        GameObject mainSlot = Instantiate(slot, center, Quaternion.identity, upTransform);
        mainSlot.name = "mainSlot";

        Bounds placementBounds;
        Renderer upRenderer = upTransform.GetComponent<Renderer>();
        Collider upCollider = upTransform.GetComponent<Collider>();

        if (upRenderer != null)
        {
            placementBounds = upRenderer.bounds;
        }
        else if (upCollider != null)
        {
            placementBounds = upCollider.bounds;
        }
        else
        {
            placementBounds = new Bounds(center, new Vector3(0.8f, 0.1f, 0.8f));
        }
    }

    /// <summary>
    /// 在地图上放置主城，主城分布在地图中心的三个等分点上，确保主城不放在山地上，如果选中的位置是山地则向右调整位置直到找到非山地为止
    /// </summary>
    private bool PutMainCity()
    {
        Vector2Int center = new Vector2Int(WMConstant.MAP_WIDTH / 2 + Random.Range(-1, 0), WMConstant.MAP_HEIGHT / 2 + Random.Range(-1, 0));// 地图中心点，稍微随机偏移一下避免每次生成的地图主城都在同一个位置
        float 初始角度 = Random.Range(0f, 360f);
        float 半径 = Mathf.Min(WMConstant.MAP_WIDTH, WMConstant.MAP_HEIGHT) * Random.Range(0.4f, 0.45f); // 主城距离地图中心的距离，调整这个值可以控制主城离中心的远近
        float 角度增量 = 120f; // 每个主城之间的角度增量，120度可以让三个主城均匀分布
        List<Vector2Int> cityPositions = new List<Vector2Int>();

        for (int i = 1; i <= 3; i++)
        {
            Camp camp = CampDb.Instance.GetCamp((CampType)i);
            float angle = 初始角度 + i * 角度增量;
            int x = Mathf.RoundToInt(center.x + 半径 * Mathf.Cos(angle * Mathf.Deg2Rad));
            int y = Mathf.RoundToInt(center.y + 半径 * Mathf.Sin(angle * Mathf.Deg2Rad));
            Debug.Log($"Placing main city for camp {i} at ({x}, {y}) with angle {angle}");

            // 确保主城放在合法位置上，如果不合法则随机游走调整位置直到找到可建造点
            int moveCount = 0;
            while (!BuildingBase.IsLegalPlacement(new Vector2Int(x, y), BuildingType.主城, camp) || OverlapsExistingCity(new Vector2Int(x, y), cityPositions))
            {
                int flg = Random.Range(0, 4);
                if (flg == 0) x++; // 向右调整
                else if (flg == 1) x--; // 向左调整
                else if (flg == 2) y++; // 向上调整
                else y--; // 向下调整
                moveCount++;
                if (moveCount > WMConstant.MAP_WIDTH * WMConstant.MAP_HEIGHT)
                {
                    return false;
                }
            }

            cityPositions.Add(new Vector2Int(x, y));
        }

        if (!AreAllCitiesConnected(cityPositions))
        {
            return false;
        }

        for (int i = 1; i <= 3; i++)
        {
            Camp camp = CampDb.Instance.GetCamp((CampType)i);
            Vector2Int position = cityPositions[i - 1];
            mapBlocks[position.x, position.y].ownerBuilding = BuildingFactory.CreateBuilding(BuildingType.主城, mapBlocks[position.x, position.y], camp);
            mapBlocks[position.x, position.y].owner = camp.type; // 设置主城所在地块的拥有者为对应的阵营
            mapBlocks[position.x, position.y].ownerBuilding.RepaintBorder();
        }

        return true;
    }

    private bool OverlapsExistingCity(Vector2Int position, List<Vector2Int> existingCityPositions)
    {
        for (int i = 0; i < existingCityPositions.Count; i++)
        {
            Vector2Int existing = existingCityPositions[i];
            if (position.x < existing.x + 2 && position.x + 2 > existing.x &&
                position.y < existing.y + 2 && position.y + 2 > existing.y)
            {
                return true;
            }
        }

        return false;
    }

    private bool AreAllCitiesConnected(List<Vector2Int> cityPositions)
    {
        if (cityPositions.Count != 3)
        {
            return false;
        }

        bool[] reached = new bool[cityPositions.Count];
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        void TryEnqueue(Vector2Int position)
        {
            MapBlock block = GetMapBlock(position);
            if (block == null || block.type == BlockType.山脉)
            {
                return;
            }

            if (visited.Add(position))
            {
                queue.Enqueue(position);
            }
        }

        for (int x = 0; x < 2; x++)
        {
            for (int y = 0; y < 2; y++)
            {
                TryEnqueue(new Vector2Int(cityPositions[0].x + x, cityPositions[0].y + y));
            }
        }

        reached[0] = true;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            for (int i = 1; i < cityPositions.Count; i++)
            {
                if (!reached[i] && IsInsideCityFootprint(current, cityPositions[i]))
                {
                    reached[i] = true;
                }
            }

            TryEnqueue(new Vector2Int(current.x + 1, current.y));
            TryEnqueue(new Vector2Int(current.x - 1, current.y));
            TryEnqueue(new Vector2Int(current.x, current.y + 1));
            TryEnqueue(new Vector2Int(current.x, current.y - 1));
        }

        for (int i = 0; i < reached.Length; i++)
        {
            if (!reached[i])
            {
                return false;
            }
        }

        return true;
    }

    private bool IsInsideCityFootprint(Vector2Int position, Vector2Int cityPosition)
    {
        return position.x >= cityPosition.x && position.x < cityPosition.x + 2 &&
               position.y >= cityPosition.y && position.y < cityPosition.y + 2;
    }

    /// <summary>
    /// 获取指定位置的地块信息，如果位置超出地图范围则返回null并输出警告日志
    /// </summary> 
    /// <param name="position">地块位置</param>
    /// <returns>地块信息</returns>
    public MapBlock GetMapBlock(Vector2Int position)
    {
        if (position.x < 0 || position.x >= WMConstant.MAP_WIDTH || position.y < 0 || position.y >= WMConstant.MAP_HEIGHT)
        {
            //Debug.LogWarning($"请求的地块位置 ({position.x}, {position.y}) 超出地图范围。");
            return null;
        }

        MapBlock block = mapBlocks[position.x, position.y];
        return block;
    }
    public List<MapBlock> GetBlocksInRange(MapBlock centerBlock, int range)
    {
        List<MapBlock> blocksInRange = new List<MapBlock>();

        for (int x = centerBlock.x - range; x <= centerBlock.x + range; x++)
        {
            for (int y = centerBlock.y - range; y <= centerBlock.y + range; y++)
            {
                if (x < 0 || x >= WMConstant.MAP_WIDTH || y < 0 || y >= WMConstant.MAP_HEIGHT)
                {
                    continue;
                }
                if(Mathf.Abs(x - centerBlock.x) + Mathf.Abs(y - centerBlock.y) > range) // 曼哈顿距离超过范围的地块不算在范围内
                {
                    continue;
                }
                MapBlock block = mapBlocks[x, y];
                if (block != null)
                {
                    blocksInRange.Add(block);
                }
            }
        }

        return blocksInRange;
    }
    
}
