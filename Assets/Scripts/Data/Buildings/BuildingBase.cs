using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MapSystem;
using CampSystem;
using UnityEngine.Events;
using WMGame.WMScript.Singleton;
using WMGame.WMScript.Constant;
using System.Linq;
using TurnSystem;
using UnitSystem;
using BuffSystem;
using BalanceSystem;

namespace BuildingSystem
{
    public enum BuildingType
    {
        无,
        主城,
        副城,
        军营
    }

    public enum BuildingTotalType
    {
        城市,
        军事,
        经济
    }

    public class BuildingDb : Singleton<BuildingDb>
    {
        private readonly string _buildingHPPath = "Data/Building/BuildingHP";
        private readonly string _buildingCostPath = "Data/Building/BuildingCost";
        private readonly string _buildingExpandPath = "Data/Building/BuildingExpand";
        private readonly string _buildingOriginUnitGenLimitPath = "Data/Building/BuildingOriginUnitGenLimit";
        private readonly string _buildingPopLimitPath = "Data/Building/BuildingPopLimit";
        private readonly string _buildingOriginPopPath = "Data/Building/BuildingOriginPop";
        public Dictionary<BuildingType, Dictionary<int, int>> lv2HP = new(); // 等级 -> HP
        public Dictionary<BuildingType, Dictionary<int, StoredResources>> lv2Cost = new(); // 等级 -> 花费的资源数目
        public Dictionary<BuildingType, Dictionary<int, int>> lv2Expand = new(); // 等级 -> 每回合扩张的地块数目
        public Dictionary<BuildingType, int> type2OriginUnitGenLimit = new(); // 等级 -> 初始生成单位数量
        public Dictionary<BuildingType, Dictionary<int, int>> type2PopLimit = new(); // 建筑类型 -> 人口上限
        public Dictionary<BuildingType, int> type2OriginPop = new(); // 建筑类型 -> 初始人口数量
        protected override void OnCreated()
        {
            LoadBuildingHPData();
            LoadBuildingCostData();
            LoadBuildingExpandData();
            LoadBuildingOriginUnitGenLimitData();
            LoadBuildingPopLimitData();
            LoadBuildingOriginPopData();
        }
        /// <summary>
        /// 从BuildingHP.csv文件中加载建筑HP数据，并存储在lv2HP字典中
        /// </summary>
        private void LoadBuildingHPData()
        {
            TextAsset textAsset = Resources.Load<TextAsset>(_buildingHPPath);
            if (textAsset == null)
            {
                Debug.LogError($"无法加载资源：{_buildingHPPath}");
                return;
            }
            string[] lines = textAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (line[0] == '#') continue; // 跳过注释行
                string[] parts = line.Split(',');
                if (parts.Length != WMConstant.建筑物最高等级 + 1)
                {
                    Debug.LogWarning($"数据行格式错误：{line}");
                    continue;
                }
                if (!System.Enum.TryParse(parts[0], out BuildingType buildingType))
                {
                    Debug.LogWarning($"未知的建筑类型：{parts[0]}");
                    continue;
                }
                lv2HP[buildingType] = new Dictionary<int, int>();
                for (int i = 1; i < parts.Length; i++)
                {
                    if (int.TryParse(parts[i], out int hp))
                    {
                        lv2HP[buildingType][i] = hp;
                    }
                    else
                    {
                        Debug.LogWarning($"无法解析HP值：{parts[i]}");
                    }
                }
            }
        }
        /// <summary>
        /// 从BuildingCost.csv文件中加载建筑花费数据，并存储在lv2Cost字典中
        /// </summary>
        private void LoadBuildingCostData()
        {
            TextAsset textAsset = Resources.Load<TextAsset>(_buildingCostPath);
            if (textAsset == null)
            {
                Debug.LogError($"无法加载资源：{_buildingCostPath}");
                return;
            }
            string[] lines = textAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (line[0] == '#') continue; // 跳过注释行
                string[] parts = line.Split(',');
                if (parts.Length != WMConstant.建筑物最高等级 + 1)
                {
                    Debug.LogWarning($"数据行格式错误：{line}");
                    continue;
                }
                if (!System.Enum.TryParse(parts[0], out BuildingType buildingType))
                {
                    Debug.LogWarning($"未知的建筑类型：{parts[0]}");
                    continue;
                }
                lv2Cost[buildingType] = new Dictionary<int, StoredResources>();
                for (int i = 1; i < parts.Length; i++)
                {
                    string[] resourceParts = parts[i].Split('|');
                    if (resourceParts.Length != 3)
                    {
                        Debug.LogWarning($"数据行格式错误：{line}");
                        continue;
                    }
                    StoredResources cost = new StoredResources();
                    if (int.TryParse(resourceParts[0], out int food) &&
                       int.TryParse(resourceParts[1], out int wood) &&
                       int.TryParse(resourceParts[2], out int ore))
                    {
                        cost.food = food;
                        cost.wood = wood;
                        cost.ore = ore;
                        lv2Cost[buildingType][i] = cost;
                    }
                    else
                    {
                        Debug.LogWarning($"无法解析资源值：{parts[i]}");
                    }
                }
            }
        }
        /// <summary>
        /// 从BuildingExpand.csv文件中加载建筑扩张数据，并存储在lv2Expand字典中
        /// </summary>
        public void LoadBuildingExpandData()
        {
            TextAsset textAsset = Resources.Load<TextAsset>(_buildingExpandPath);
            if (textAsset == null)
            {
                Debug.LogError($"无法加载资源：{_buildingExpandPath}");
                return;
            }
            string[] lines = textAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (line[0] == '#') continue; // 跳过注释行
                string[] parts = line.Split(',');
                if (parts.Length != WMConstant.建筑物最高等级 + 1)
                {
                    Debug.LogWarning($"数据行格式错误：{line}");
                    continue;
                }
                if (!System.Enum.TryParse(parts[0], out BuildingType buildingType))
                {
                    Debug.LogWarning($"未知的建筑类型：{parts[0]}");
                    continue;
                }
                lv2Expand[buildingType] = new Dictionary<int, int>();
                for (int i = 1; i < parts.Length; i++)
                {
                    if (int.TryParse(parts[i], out int expand))
                    {
                        lv2Expand[buildingType][i] = expand;
                    }
                    else
                    {
                        Debug.LogWarning($"无法解析扩张值：{parts[i]}");
                    }
                }
            }
        }
        /// <summary>
        /// 从BuildingOriginUnitGenLimit.csv文件中加载建筑初始生成单位数量数据，并存储在lv2OriginUnitGenLimit字典中
        /// </summary>
        public void LoadBuildingOriginUnitGenLimitData()
        {
            TextAsset textAsset = Resources.Load<TextAsset>(_buildingOriginUnitGenLimitPath);
            if (textAsset == null)
            {
                Debug.LogError($"无法加载资源：{_buildingOriginUnitGenLimitPath}");
                return;
            }
            string[] lines = textAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (line[0] == '#') continue; // 跳过注释行
                string[] parts = line.Split(',');
                if (parts.Length != 2)
                {
                    Debug.LogWarning($"数据行格式错误：{line}");
                    continue;
                }
                if (!System.Enum.TryParse(parts[0], out BuildingType buildingType))
                {
                    Debug.LogWarning($"未知的建筑类型：{parts[0]}");
                    continue;
                }
                if (int.TryParse(parts[1], out int originUnitGenLimit))
                {
                    type2OriginUnitGenLimit[buildingType] = originUnitGenLimit;
                }
                else
                {
                    Debug.LogWarning($"无法解析初始生成单位数量值：{parts[1]}");
                }
            }
        }

        public void LoadBuildingPopLimitData()
        {
            TextAsset textAsset = Resources.Load<TextAsset>(_buildingPopLimitPath);
            if (textAsset == null)
            {
                Debug.LogError($"无法加载资源：{_buildingPopLimitPath}");
                return;
            }
            string[] lines = textAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (line[0] == '#') continue; // 跳过注释行
                string[] parts = line.Split(',');
                if (parts.Length != WMConstant.建筑物最高等级 + 1)
                {
                    Debug.LogWarning($"数据行格式错误：{line}");
                    continue;
                }
                if (!System.Enum.TryParse(parts[0], out BuildingType buildingType))
                {
                    Debug.LogWarning($"未知的建筑类型：{parts[0]}");
                    continue;
                }
                type2PopLimit[buildingType] = new Dictionary<int, int>();
                for (int i = 1; i < parts.Length; i++)
                {
                    if (int.TryParse(parts[i], out int popLimit))
                    {
                        type2PopLimit[buildingType][i] = popLimit;
                    }
                    else
                    {
                        Debug.LogWarning($"无法解析人口上限值：{parts[i]}");
                    }
                }
            }
        }

        public void LoadBuildingOriginPopData()
        {
            TextAsset textAsset = Resources.Load<TextAsset>(_buildingOriginPopPath);
            if (textAsset == null)
            {
                Debug.LogError($"无法加载资源：{_buildingOriginPopPath}");
                return;
            }
            string[] lines = textAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                if (line[0] == '#') continue; // 跳过注释行
                string[] parts = line.Split(',');
                if (parts.Length != 2)
                {
                    Debug.LogWarning($"数据行格式错误：{line}");
                    continue;
                }
                if (!System.Enum.TryParse(parts[0], out BuildingType buildingType))
                {
                    Debug.LogWarning($"未知的建筑类型：{parts[0]}");
                    continue;
                }
                if (int.TryParse(parts[1], out int originPop))
                {
                    type2OriginPop[buildingType] = originPop;
                }
                else
                {
                    Debug.LogWarning($"无法解析初始人口数量值：{parts[1]}");
                }
            }
        }

    }
    /* 
     * 描述：建筑方法接口
     * 作者：sine5RAD
     */
    public interface IBuilding
    {
        public abstract void OnTurnStart();// 每回合开始时调用的函数，可以在子类中重写以实现不同的行为
        public abstract void OnTurnEnd();// 每回合结束时调用的函数，可以在子类中重写以实现不同的行为
        public abstract void OnBuilt(); // 建筑建造完成时调用的函数，可以在子类中重写以实现不同的行为
        public abstract void OnUpgraded(); // 建筑升级完成时调用的函数，可以在子类中重写以实现不同的行为
        public abstract void OnDamaged(int damage); // 建筑受到伤害时调用的函数，可以在子类中重写以实现不同的行为
        public abstract void OnRepaired(int repair); // 建筑被修复时调用的函数，可以在子类中重写以实现不同的行为
        public abstract void OnOccupied(Camp occupyingCamp); // 建筑被占领时调用的函数，可以在子类中重写以实现不同的行为
    }

    /*
     * 描述：建筑基类
     * 作者：sine5RAD
     */
    public abstract class BuildingBase : IBuilding, IScoreProductor, ILookAble
    {
        public GameObject buildingGo;
        public readonly int length, width;// 建筑占领的地块范围，length表示x方向占领的地块数，width表示y方向占领的地块数，默认为1表示占领一个地块，副城占领2x2的地块，军营占领1x2的地块
        public int OriginUnitGenLimit = 0; // 建筑初始生成单位数量
        public int Poplimit
        {
            get => BuildingDb.Instance.type2PopLimit[type][level];
        }
        private int _pop;
        public int pop // 建筑当前人口数量，不能超过人口上限，不能为负数
        {
            get => _pop;
            set => _pop = Mathf.Clamp(value, 0, Poplimit);
        }
        public BuildingType type; // 建筑类型
        public static readonly BuildingTotalType totalType;// 建筑总类型，根据建筑类型确定，例如主城和副城属于生产类，军营属于军事类
        public int level = 1; // 建筑等级，默认为1
        public HashSet<MapBlock> occupiedBlocks = new HashSet<MapBlock>(); // 占领的地图块列表
        public Camp owner;// 建筑所属的阵营
        public MapBlock location; // 建筑左上角所在的地图块
        private int _hp;
        public int hp
        {
            get => _hp;
            set
            {
                _hp = Mathf.Clamp(value, 0, BuildingDb.Instance.lv2HP[type][level]);
                onHpChanged?.Invoke(_hp);
            }
        }
        public int maxHp => BuildingDb.Instance.lv2HP[type][level];
        public UnityAction<int> onHpChanged; // HP变化事件

        public BuildingBase(BuildingType type, MapBlock location, Camp owner, int level, int length, int width)
        {
            this.length = length;
            this.width = width;
            Debug.Log($"建筑尺寸：长度={length}, 宽度={width}");
            // 地块检测
            for (int i = location.x; i < location.x + length; i++)
            {
                for (int j = location.y; j < location.y + width; j++)
                {
                    MapBlock block = MapGenerator.Instance.mapBlocks[i, j];
                    // Debug.Log($"检测建筑{type}的建造位置，地块({i},{j})，地块类型={block.type}，是否有建筑={block.hasBuilding}，占领阵营={block.owner}");
                    if (block.hasBuilding)
                    {
                        throw new System.ArgumentException($"无法在位置({location.x}, {location.y})建造建筑{type}，因为地块被占用");
                    }
                    if (!block.isVisibleToCamp[owner.type] && type != BuildingType.主城)
                    {
                        throw new System.ArgumentException($"无法在位置({location.x}, {location.y})建造建筑{type}，因为地块不可见");
                    }
                    if (block.type == BlockType.山脉)
                    {
                        throw new System.ArgumentException($"无法在位置({location.x}, {location.y})建造建筑{type}，因为地块是山地");
                    }
                    if (owner != null && block.owner != CampType.无 && block.owner != owner.type)
                    {
                        throw new System.ArgumentException($"无法在位置({location.x}, {location.y})建造建筑{type}，因为地块被其他阵营占领");
                    }
                }
            }
            Debug.Log($"正在建造建筑：类型={type}, 位置=({location.x}, {location.y}), 阵营={owner.type}, 等级={level}");
            this.type = type;
            this.location = location;
            this.owner = owner;
            this.level = Mathf.Clamp(level, 1, BalanceTables.GetBuildingMaxLevel(type));
            this.OriginUnitGenLimit = GetOriginUnitGenLimit(type);
            foreach (var buff in owner.buffs)
            {
                if (buff is IEffectOnBuild _buff)
                {
                    this.OriginUnitGenLimit = _buff.OnCalcOriginUnitNum(OriginUnitGenLimit);
                }
            }
            this.pop = BuildingDb.Instance.type2OriginPop[type];
            Debug.Log($"建筑初始生成单位数量：{OriginUnitGenLimit}");
            for (int i = location.x; i < location.x + length; i++)
            {
                for (int j = location.y; j < location.y + width; j++)
                {
                    MapBlock block = MapGenerator.Instance.mapBlocks[i, j];
                    occupiedBlocks.Add(block);
                    block.owner = owner.type; // 占领地块
                    block.ownerBuilding = this; // 设置地块的占领建筑
                }
            }

            this.hp = owner.ApplyBuildingMaxHp(BuildingDb.Instance.lv2HP[type][this.level]);

            GenerateOriginUnits();

            // 注册建筑到回合控制器
            TurnController.Instance.RegistBuilding(this, null);
            this.OnBuilt(); // 调用建造完成逻辑
        }

        private static int GetOriginUnitGenLimit(BuildingType type)
        {
            return BuildingDb.Instance.type2OriginUnitGenLimit[type]; // 默认使用等级1的初始生成单位数量
        }

        private void GenerateOriginUnits()
        {
            if (OriginUnitGenLimit <= 0 || owner == null)
            {
                return;
            }

            List<MapBlock> candidateBlocks = GetSpawnCandidates();
            if (candidateBlocks.Count == 0)
            {
                return;
            }

            for (int i = candidateBlocks.Count - 1; i > 0; i--)
            {
                int swapIndex = Random.Range(0, i + 1);
                (candidateBlocks[i], candidateBlocks[swapIndex]) = (candidateBlocks[swapIndex], candidateBlocks[i]);
            }

            UnitType[] unitTypes = { UnitType.近战, UnitType.远程 };
            int spawnCount = Mathf.Min(OriginUnitGenLimit, candidateBlocks.Count);
            for (int i = 0; i < spawnCount; i++)
            {
                UnitType randomType = unitTypes[Random.Range(0, unitTypes.Length)];
                UnitBase unit = UnitFactory.CreateUnit(randomType, candidateBlocks[i], owner, this);
                Debug.Log($"生成初始单位：类型={randomType}, 位置=({candidateBlocks[i].x}, {candidateBlocks[i].y}), 阵营={owner.type}");
            }

            if (spawnCount < OriginUnitGenLimit)
            {
                Debug.LogWarning($"{type} 可用地块不足，期望生成 {OriginUnitGenLimit} 个，实际生成 {spawnCount} 个单位。");
            }
        }
        /// <summary>
        /// 获取建筑周围可生成初始单位的地块列表，优先返回建筑占领的地块，如果占领的地块不足则返回建筑外围一圈的地块，最后返回所有候选地块（不包含山地和被其他建筑占领的地块）
        /// </summary>
        /// <returns></returns>
        private List<MapBlock> GetSpawnCandidates()
        {
            List<MapBlock> candidates = new List<MapBlock>();

            void TryAddCandidate(Vector2Int position)
            {
                MapBlock block = MapGenerator.Instance.GetMapBlock(position);
                if (block == null)
                {
                    return;
                }
                if (block.type == BlockType.山脉 || block.unit != null)
                {
                    return;
                }
                if (block.hasBuilding && !occupiedBlocks.Contains(block))
                {
                    return;
                }
                if (!candidates.Contains(block))
                {
                    candidates.Add(block);
                }
            }

            int startX = location.x;
            int startY = location.y;
            int endX = startX + length - 1;
            int endY = startY + width - 1;

            // 建筑内部地块
            for (int x = startX; x <= endX; x++)
            {
                for (int y = startY; y <= endY; y++)
                {
                    TryAddCandidate(new Vector2Int(x, y));
                }
            }

            // 建筑外围一圈（不含四角）
            for (int x = startX; x <= endX; x++)
            {
                TryAddCandidate(new Vector2Int(x, startY - 1));
                TryAddCandidate(new Vector2Int(x, endY + 1));
            }
            for (int y = startY; y <= endY; y++)
            {
                TryAddCandidate(new Vector2Int(startX - 1, y));
                TryAddCandidate(new Vector2Int(endX + 1, y));
            }

            return candidates;
        }

        public void TryUpgrade(Camp camp)
        {
            if (camp == null || owner == null || camp != owner)
            {
                Debug.LogWarning("只有建筑所属阵营可以升级该建筑。");
                return;
            }

            if (hp <= 0)
            {
                Debug.LogWarning("建筑已被摧毁，不能升级。");
                return;
            }

            int maxLevel = BalanceTables.GetBuildingMaxLevel(type);
            if (level >= maxLevel)
            {
                Debug.LogWarning("建筑已达最高等级，无法升级");
                return;
            }

            int nextLevel = level + 1;
            if (!BuildingDb.Instance.lv2Cost.TryGetValue(type, out var lvCostMap) ||
                !lvCostMap.TryGetValue(nextLevel, out StoredResources cost))
            {
                Debug.LogWarning($"缺少升级消耗配置：{type} -> Lv.{nextLevel}");
                return;
            }

            if (camp.resources.food < cost.food || camp.resources.wood < cost.wood || camp.resources.ore < cost.ore)
            {
                Debug.LogWarning($"升级失败：{type} 升至 Lv.{nextLevel} 资源不足。");
                return;
            }

            camp.AddResources(MapResourcesType.粮食, -cost.food);
            camp.AddResources(MapResourcesType.森林, -cost.wood);
            camp.AddResources(MapResourcesType.矿石, -cost.ore);

            level = nextLevel;
            int targetMaxHp = owner.ApplyBuildingMaxHp(BuildingDb.Instance.lv2HP[type][level]);
            hp = Mathf.Clamp(hp + Mathf.Max(1, targetMaxHp / 4), 1, targetMaxHp);

            OnUpgraded();
            GainScore("升级建筑", 100);
            TurnController.Instance.RepaintFog(owner.type);
            RepaintBorder();
        }

        public bool IsLegalPlacement(Vector2Int position)
        {
            return IsLegalPlacement(position, type, owner);
        }

        public static bool IsLegalPlacement(Vector2Int position, BuildingType buildingType, Camp owner)
        {
            (int length, int width) = GetBuildingSize(buildingType);
            if (position.x < 0 || position.x >= WMConstant.MAP_WIDTH - length + 1 || position.y < 0 || position.y >= WMConstant.MAP_HEIGHT - width + 1)
            {
                return false; // 超出地图范围
            }
            for (int i = position.x; i < position.x + length; i++)
            {
                for (int j = position.y; j < position.y + width; j++)
                {
                    MapBlock block = MapGenerator.Instance.mapBlocks[i, j];
                    if (block.hasBuilding || block.type == BlockType.山脉)
                    {
                        return false; // 该位置有建筑或者是山地，无法建造
                    }
                    if (owner != null && block.owner != CampType.无 && block.owner != owner.type)
                    {
                        return false; // 该位置被其他阵营占领，无法建造
                    }
                }
            }
            return true;
        }

        private static (int length, int width) GetBuildingSize(BuildingType buildingType)
        {
            return buildingType switch
            {
                BuildingType.主城 => (2, 2),
                BuildingType.副城 => (2, 2),
                BuildingType.军营 => (2, 2),
                _ => (1, 1)
            };
        }

        public virtual void OnTurnStart()
        {
            int taxBase = pop * WMConstant.每人口税收;
            owner.AddCurrency(owner.ApplyTaxIncome(taxBase));

            float growthRate = BalanceTables.GetBuildingPopulationGrowthRate(type, level);
            pop += owner.ApplyPopulationGrowth(pop, growthRate);
        }
        public virtual void OnTurnEnd()
        {
            int baseExpandCount = BuildingDb.Instance.lv2Expand[type][level];
            int expandCount = owner.ApplyBuildingExpandCount(baseExpandCount);
            if (expandCount > 0)
            {
                Expand(expandCount);
            }

            float productionEfficiency = BalanceTables.GetBuildingProductionEfficiency(type, level) * owner.GetBuildingProductionEfficiency();
            foreach (var block in occupiedBlocks)
            {
                if (block == null || block.owner != owner.type)
                {
                    continue;
                }

                block.CollectResources(productionEfficiency);
            }
        }
        public void CalcFoodConsumption()
        {
            int totalPop = pop;
            int foodConsumptionBase = totalPop * WMConstant.每人口粮食消费;
            int foodConsumption = owner.ApplyFoodConsumption(foodConsumptionBase);
            bool success = owner.AddResources(MapResourcesType.粮食, -foodConsumption); // 从所属阵营消耗粮食
            if (!success)
            {
                pop = owner.resources.food / Mathf.Max(1, WMConstant.每人口粮食消费); // 粮食不足时，根据剩余粮食计算可支持的人口数量
                owner.resources.food = 0; // 粮食消耗殆尽
                Debug.LogWarning($"建筑{type}人口过多，粮食不足，当前人口调整为{pop}");
            }

        }
        public virtual void OnBuilt()
        {
            GainScore("建造建筑", 100); // 建造建筑获得分数，数值根据建筑类型和等级计算，这里暂时写死为100，之后改成策划写的
            // 只在真实回合中发放建造经验，避免地图初始化时批量建造导致开局经验异常。
            if (owner != null && TurnController.Instance != null && TurnController.Instance.CurrentCamp != null)
            {
                owner.GainXp("建造建筑", BalanceTables.GetBuildBuildingXp(owner.level));
            }
            TurnSystem.TurnController.Instance.RepaintFog(this.owner.type); // 建筑建造完成后重新计算回合顺序，确保新建筑所属阵营能在本回合行动
            RepaintBorder();
        }
        public abstract void OnUpgraded();
        public virtual void OnDamaged(int damage)
        {
            if (hp <= 0)
            {
                return;
            }

            this.hp -= damage;
            if (this.hp <= 0)
            {
                this.hp = 0;
                DestroyBuilding();
            }
        }
        public virtual void OnRepaired(int repair)
        {
            this.hp += repair;
            int maxHp = owner != null
                ? owner.ApplyBuildingMaxHp(BuildingDb.Instance.lv2HP[type][level])
                : BuildingDb.Instance.lv2HP[type][level];
            if (this.hp > maxHp)
            {
                this.hp = maxHp;
            }
        }
        public virtual void OnOccupied(Camp occupyingCamp)
        {
            if (occupyingCamp == null)
            {
                throw new System.ArgumentNullException(nameof(occupyingCamp));
            }
            if (occupyingCamp == this.owner)
            {
                return;
            }
            Camp previousOwner = this.owner;
            // 建筑被占领扣分，扣分数值根据建筑类型和等级计算，这里暂时写死为100，之后改成策划写的
            previousOwner?.AddScore("建筑被占领", -100);
            if (previousOwner != null)
            {
                previousOwner.buildings.Remove(this);
            }
            this.owner = occupyingCamp;
            if (!this.owner.buildings.Contains(this))
            {
                this.owner.buildings.Add(this);
            }
            // TODO: 占领建筑获得分数，数值根据建筑类型和等级计算，这里暂时写死为100，之后改成策划写的
            this.owner.AddScore("占领建筑", 100);
            foreach (var block in this.occupiedBlocks)
            {
                block.owner = occupyingCamp.type;
            }
            if (hp <= 0)
            {
                int maxHp = owner != null
                    ? owner.ApplyBuildingMaxHp(BuildingDb.Instance.lv2HP[type][level])
                    : BuildingDb.Instance.lv2HP[type][level];
                hp = Mathf.Max(1, maxHp / 2);
            }
        }
        /// <summary>
        /// 获取周围可扩张地块
        /// </summary>
        /// <param name="mapBlock"></param>
        /// <returns></returns>
        public List<MapBlock> GetPossibleBlocks(MapBlock mapBlock)
        {
            Vector2Int[] directions = new Vector2Int[]
            {
                new Vector2Int(0, 1), // 上
                new Vector2Int(1, 0), // 右
                new Vector2Int(0, -1), // 下
                new Vector2Int(-1, 0) // 左
            };
            List<MapBlock> possibleBlocks = new List<MapBlock>();
            foreach (var dir in directions)
            {
                int newX = mapBlock.x + dir.x;
                int newY = mapBlock.y + dir.y;
                if (newX >= 0 && newX < WMConstant.MAP_WIDTH && newY >= 0 && newY < WMConstant.MAP_HEIGHT)// 边界检查
                {
                    MapBlock adjacentBlock = MapGenerator.Instance.mapBlocks[newX, newY];
                    bool hasEnemyAliveBuilding = adjacentBlock.hasBuilding &&
                                                 adjacentBlock.ownerBuilding != null &&
                                                 adjacentBlock.ownerBuilding.owner != owner &&
                                                 adjacentBlock.ownerBuilding.hp > 0;
                    if (adjacentBlock.owner != owner.type && adjacentBlock.type != BlockType.山脉 && !hasEnemyAliveBuilding)
                    {
                        possibleBlocks.Add(adjacentBlock);
                    }
                }
            }
            return possibleBlocks;
        }
        /// <summary>
        /// 扩张建筑占领的地块，number表示要扩张的地块数量，如果周围可扩张地块数量不足则全部扩张，否则随机选择number个地块进行扩张
        /// </summary>
        /// <param name="number"></param>
        public virtual void Expand(int number)
        {
            List<MapBlock> possibleBlocks = new List<MapBlock>();
            foreach (var block in occupiedBlocks)
            {
                possibleBlocks.AddRange(GetPossibleBlocks(block));
            }
            possibleBlocks = possibleBlocks.Distinct().ToList(); // 去重
            Debug.Log($"建筑{type}尝试扩张，占领地块数量={occupiedBlocks.Count}，周围可扩张地块数量={possibleBlocks.Count}，计划扩张地块数量={number}");
            if (possibleBlocks.Count <= number)
            {
                foreach (var block in possibleBlocks)
                {
                    occupiedBlocks.Add(block);
                    block.owner = owner.type;
                    block.ownerBuilding = this;
                }
            }
            else
            {
                for (int i = 0; i < number; i++)
                {
                    if (possibleBlocks.Count == 0)
                    {
                        break;
                    }

                    int index = Random.Range(0, possibleBlocks.Count);
                    MapBlock block = possibleBlocks[index];
                    occupiedBlocks.Add(block);
                    block.owner = owner.type;
                    block.ownerBuilding = this;
                    possibleBlocks.RemoveAt(index);
                }
            }
        }

        public void GainScore(string info, int score)
        {
            owner.AddScore(info, score);
        }

        public void PaintFogOfWar()
        {
            foreach (var block in occupiedBlocks)
            {
                block.PaintFogOfWar();
            }
        }

        public void SetBuildingGo(GameObject buildingGo)
        {
            // 隐藏建筑占据的length和width范围内所有地块下slot里的资源prefab
            for (int i = location.x; i < location.x + length; i++)
            {
                for (int j = location.y; j < location.y + width; j++)
                {
                    GameObject mapBlockGo = MapGenerator.Instance.tileInstances[i, j];
                    Transform slot = mapBlockGo.transform.Find("Up/mainSlot");
                    if (slot != null)
                    {
                        foreach (Transform child in slot)
                        {
                            child.gameObject.SetActive(false);
                        }
                    }
                }
            }

            // 在location.x, location.y + 1处放置建筑预制体
            GameObject mainMapBlockGo = MapGenerator.Instance.tileInstances[location.x, location.y + width / 2];
            Transform mainSlot = mainMapBlockGo.transform.Find("Up/mainSlot");
            if (mainSlot != null)
            {
                buildingGo.transform.SetParent(mainSlot, false);
                this.buildingGo = buildingGo;
                this.buildingGo.GetComponent<BuildingHpView>().building = this;
            }
            else
            {
                Debug.LogError($"未找到建筑{type}的挂载点，请确保地块预制体中有一个名为'Up/mainSlot'的子对象用于挂载建筑预制体");
            }
            // 播放建筑生成动画
            if(buildingGo != null)
            {
                GOAnimeController gOAnimeController = buildingGo.GetComponent<GOAnimeController>();
                gOAnimeController.PlayAnimation("生成", 5f);
            }

            RefreshBuildingGoSortingLayer();
        }

        private void RefreshBuildingGoSortingLayer()
        {
            if (buildingGo == null || owner == null || location == null)
            {
                return;
            }

            Camp playerCamp = CampDb.Instance != null ? CampDb.Instance.playerCamp : null;
            bool isVisible = playerCamp != null && location.isVisibleToCamp != null && location.isVisibleToCamp[playerCamp.type];
            foreach (SpriteRenderer renderer in buildingGo.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer == null || string.IsNullOrEmpty(renderer.sortingLayerName))
                {
                    continue;
                }

                if (isVisible)
                {
                    if (!renderer.sortingLayerName.StartsWith("Visible"))
                    {
                        renderer.sortingLayerName = "Visible" + renderer.sortingLayerName;
                    }
                }
                else if (renderer.sortingLayerName.StartsWith("Visible"))
                {
                    renderer.sortingLayerName = renderer.sortingLayerName.Replace("Visible", "");
                }
            }
        }
        public void RepaintBorder()
        {
            foreach (var block in occupiedBlocks)
            {
                MapGenerator.Instance.tileInstances[block.x, block.y].GetComponentInChildren<MapBlockController>().RepaintBorder();
            }
        }

        private void DestroyBuilding()
        {
            if (owner != null)
            {
                owner.buildings.Remove(this);
            }

            TurnController.Instance?.UnregistBuilding(this);

            foreach (MapBlock block in occupiedBlocks)
            {
                if (block == null)
                {
                    continue;
                }

                if (block.ownerBuilding == this)
                {
                    block.ownerBuilding = null;
                }

                block.owner = CampType.无;

                if (MapGenerator.Instance != null && MapGenerator.Instance.tileInstances != null)
                {
                    GameObject tile = MapGenerator.Instance.tileInstances[block.x, block.y];
                    if (tile == null)
                    {
                        continue;
                    }

                    Transform slot = tile.transform.Find("Up/mainSlot");
                    if (slot != null)
                    {
                        foreach (Transform child in slot)
                        {
                            child.gameObject.SetActive(true);
                        }
                    }

                    MapBlockController controller = tile.GetComponentInChildren<MapBlockController>();
                    if (controller != null)
                    {
                        controller.RepaintBorder();
                    }
                }
            }

            if (buildingGo != null)
            {
                Object.Destroy(buildingGo);
                buildingGo = null;
            }

            occupiedBlocks.Clear();
        }
    }
}
