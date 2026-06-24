using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Windows.Speech;
using WMGame.WMScript.Constant;
using WMGame.WMScript.Singleton;

namespace MapSystem
{
    /// <summary>
    /// 资源枚举类
    /// </summary>

    public enum MapResourcesType
    {
        无,
        粮食,
        森林,
        矿石,
    }

    public class StoredResources
    {
        public int food;
        public int wood;
        public int ore;
    }

    public class MapDb : Singleton<MapDb>
    {
        // 资源类型 -> 资源等级 -> 资源产量
        private Dictionary<MapResourcesType, Dictionary<int, int>> _resourceValues = new();
        private Dictionary<MapResourcesType, Dictionary<int, int>> _resourceRates = new();
        // 地块类型 -> 资源类型 -> 行动力花费
        public Dictionary<BlockType, Dictionary<MapResourcesType, int>> _movementCosts = new();
        private readonly string resourceValuesFilePath = "Data/Map/ResourceValues";
        private readonly string resourceRatesFilePath = "Data/Map/ResourceRates";
        private readonly string movementCostsFilePath = "Data/Map/MovementCosts";
        private readonly int _maxResourceLevel = 5;
        protected override void OnCreated()
        {
            base.OnCreated();
            LoadResourceValues();
            LoadResourceRates();
            LoadMovementCosts();
        }

        /// <summary>
        /// 从资源产量数据文件中加载资源产量数据，文件格式为CSV，第一列为资源类型，后续列为不同等级的资源产量，第一行为表头
        /// </summary>
        private void LoadResourceValues()
        {
            TextAsset resourceValuesTextAsset = Resources.Load<TextAsset>(resourceValuesFilePath);
            if (resourceValuesTextAsset == null)
            {
                Debug.LogError($"无法加载资源产量数据文件: {resourceValuesFilePath}");
                return;
            }

            _resourceValues = new Dictionary<MapResourcesType, Dictionary<int, int>>();
            string[] lines = resourceValuesTextAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++) // 从1开始，跳过表头
            {
                string[] parts = lines[i].Split(',');
                if (parts.Length != _maxResourceLevel + 1)
                {
                    Debug.LogError($"数据格式错误: {lines[i]}");
                    continue;
                }

                if (!System.Enum.TryParse(parts[0], out MapResourcesType resourceType))
                {
                    Debug.LogError($"未知的资源类型: {parts[0]}");
                    continue;
                }

                Dictionary<int, int> levelValues = new Dictionary<int, int>();
                for (int level = 1; level <= _maxResourceLevel; level++)
                {
                    if (int.TryParse(parts[level], out int value))
                    {
                        levelValues[level] = value;
                    }
                    else
                    {
                        Debug.LogError($"数据格式错误: {lines[i]}");
                        break;
                    }
                }
                _resourceValues[resourceType] = levelValues;
            }

        }
        /// <summary>
        /// 从资源刷新率数据文件中加载资源刷新率数据，文件格式为CSV，第一列为资源类型，后续列为不同等级的资源刷新率，第一行为表头
        /// </summary>
        private void LoadResourceRates()
        {
            TextAsset resourceRatesTextAsset = Resources.Load<TextAsset>(resourceRatesFilePath);
            if (resourceRatesTextAsset == null)
            {
                Debug.LogError($"无法加载资源刷新率数据文件: {resourceRatesFilePath}");
                return;
            }

            _resourceRates = new Dictionary<MapResourcesType, Dictionary<int, int>>();
            string[] lines = resourceRatesTextAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 1; i < lines.Length; i++) // 从1开始，跳过表头
            {
                string[] parts = lines[i].Split(',');
                if (parts.Length != _maxResourceLevel + 2)
                {
                    Debug.LogError($"数据格式错误: {lines[i]}");
                    continue;
                }

                if (!System.Enum.TryParse(parts[0], out MapResourcesType resourceType))
                {
                    Debug.LogError($"未知的资源类型: {parts[0]}");
                    continue;
                }

                Dictionary<int, int> levelRates = new Dictionary<int, int>();
                for (int level = 0; level <= _maxResourceLevel; level++)
                {
                    if (int.TryParse(parts[level + 1], out int rate))
                    {
                        levelRates[level] = rate;
                    }
                    else
                    {
                        Debug.LogError($"数据格式错误: {lines[i]}");
                        break;
                    }
                }
                _resourceRates[resourceType] = levelRates;
            }
            //Debug.Log(_resourceRates[MapResourcesType.粮食][1]);
        }
        private void LoadMovementCosts()
        {
            TextAsset movementCostsTextAsset = Resources.Load<TextAsset>(movementCostsFilePath);
            if (movementCostsTextAsset == null)
            {
                Debug.LogError($"无法加载地形行动力花费数据文件: {movementCostsFilePath}");
                return;
            }
            string[] lines = movementCostsTextAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            MapResourcesType[] resourcesTypes = (MapResourcesType[])System.Enum.GetValues(typeof(MapResourcesType));
            for (int i = 1; i < lines.Length; i++) // 从1开始，跳过表头
            {
                string[] parts = lines[i].Split(',');
                if (parts.Length != resourcesTypes.Length + 2)
                {
                    Debug.Log(parts.Length);
                    Debug.LogError($"数据格式错误: {lines[i]}");
                    continue;
                }

                if (!System.Enum.TryParse(parts[0], out BlockType blockType))
                {
                    Debug.LogError($"未知的地块类型: {parts[0]}");
                    continue;
                }

                _movementCosts[blockType] = new Dictionary<MapResourcesType, int>();
                for (int j = 0; j < resourcesTypes.Length; j++)
                {
                    MapResourcesType resourceType = resourcesTypes[j];
                    if (!int.TryParse(parts[j + 1], out int movementCost))
                    {
                        Debug.LogError($"数据格式错误: {lines[i]}");
                        break;
                    }
                    _movementCosts[blockType][resourceType] = movementCost;
                }
            }
        }
        /// <summary>
        /// 获取指定资源类型和等级的资源产量
        /// 资源等级从1开始，0表示无资源
        /// 如果资源类型或等级无效，返回0并输出错误日志
        /// </summary>
        /// <param name="resourceType"></param>
        /// <param name="level"></param>
        /// <returns></returns>
        public int GetResourceValues(MapResourcesType resourceType, int level)
        {
            if (level <= 0)
            {
                return 0; // 等级0表示无资源
            }
            if (_resourceValues.TryGetValue(resourceType, out var levelValues))
            {
                if (levelValues.TryGetValue(level, out var value))
                {
                    return value;
                }
                else
                {
                    Debug.LogError($"未知的资源等级: {level} for resource type: {resourceType}");
                    return 0;
                }
            }
            else
            {
                Debug.LogError($"未知的资源类型: {resourceType}");
                return 0;
            }
        }
        public int GetRandomResourceLevel(MapResourcesType resourceType)
        {
            if (_resourceRates.TryGetValue(resourceType, out var levelRates))
            {
                int totalRate = 0;
                foreach (var rate in levelRates.Values)
                {
                    totalRate += rate;
                }

                int randomValue = Random.Range(0, totalRate);
                int cumulativeRate = 0;
                foreach (var kvp in levelRates)
                {
                    cumulativeRate += kvp.Value;
                    if (randomValue < cumulativeRate)
                    {
                        return kvp.Key; // 返回资源等级
                    }
                }
            }
            else
            {
                Debug.LogError($"未知的资源类型: {resourceType}");
            }
            return 0; // 默认返回0，表示无资源
        }
        public int GetMovementCost(BlockType blockType, MapResourcesType resourceType)
        {
            if (_movementCosts.TryGetValue(blockType, out var resourceCosts))
            {
                if (resourceCosts.TryGetValue(resourceType, out var movementCost))
                {
                    return movementCost;
                }
                else
                {
                    Debug.LogError($"未知的资源类型: {resourceType} for block type: {blockType}");
                    return int.MaxValue; // 无法通过
                }
            }
            else
            {
                Debug.LogError($"未知的地块类型: {blockType}");
                return int.MaxValue; // 无法通过
            }
        }
    }
}