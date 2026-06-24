using BuildingSystem;
using CampSystem;
using MapSystem;
using System.Collections.Generic;
using UnityEngine;

namespace UnitSystem
{
    /// <summary>
    /// 单位工厂：根据单位类型创建单位并挂载对应预制体。
    /// </summary>
    public class UnitFactory
    {
        /// <summary>
        /// 按兵种类型创建单位，并完成归属建筑和出生初始化。
        /// </summary>
        public static UnitBase CreateUnit(UnitType unitType, MapBlock location, Camp camp, BuildingBase ownerBuilding)
        {
            if (location.unit != null)
            {
                throw new System.InvalidOperationException($"地图块({location.x}, {location.y})上已经有单位了，无法创建新单位");
            }

            UnitBase unit;
            switch (unitType)
            {
                case UnitType.近战:
                    unit = new CloseCombatUnit(location, camp);
                    break;
                case UnitType.远程:
                    unit = new FarCombatUnit(location, camp);
                    break;
                default:
                    throw new System.ArgumentException($"未知的单位类型：{unitType}");
            }

            location.unit = unit;
            unit.ownerBuilding = ownerBuilding;
            InitUnitGo(unit);
            unit.OnCreate();
            return unit;
        }

        /// <summary>
        /// 按单位类型和阵营实例化对应预制体。
        /// </summary>
        public static void InitUnitGo(UnitBase unit)
        {
            // 优先使用精确阵营预制体；若资源未配齐，回退到可用的同兵种预制体，避免空对象实例化。
            List<string> candidatePaths = new List<string>
            {
                $"Prefabs/Map/{unit.type}_{unit.camp.type}",
                $"Prefabs/Map/{unit.type}_{CampType.人类}",
                $"Prefabs/Map/{unit.type}_{CampType.半神}"
            };

            HashSet<string> tried = new HashSet<string>();
            foreach (string path in candidatePaths)
            {
                if (!tried.Add(path))
                {
                    continue;
                }

                GameObject prefab = Resources.Load<GameObject>(path);
                if (prefab == null)
                {
                    continue;
                }

                GameObject unitGo = GameObject.Instantiate(prefab);
                unitGo.name = $"{unit.type}_{unit.camp.type}";
                unit.SetUnitGo(unitGo);
                return;
            }

            Debug.LogError($"加载单位预制体失败：未找到可用预制体。单位={unit.type}，阵营={unit.camp.type}。");
        }

        /// <summary>
        /// 创建随机友方单位（用于道具或事件效果）。
        /// </summary>
        public static UnitBase CreateRandomFriendlyUnit(Camp camp, MapBlock location)
        {
            UnitType randomType = (UnitType)Random.Range(0, System.Enum.GetValues(typeof(UnitType)).Length);
            return CreateUnit(randomType, location, camp, null);
        }
    }
}
