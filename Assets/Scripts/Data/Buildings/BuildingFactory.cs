using CampSystem;
using MapSystem;
using System.Collections.Generic;
using UnityEngine;
using WMGame.WMScript.Singleton;

namespace BuildingSystem
{
    public class BuildingFactory : Singleton<BuildingFactory>
    {
        public static bool TryGetBuildCost(BuildingType buildingType, int level, out StoredResources cost)
        {
            cost = null;
            if (level <= 0)
            {
                return false;
            }

            if (!BuildingDb.Instance.lv2Cost.TryGetValue(buildingType, out Dictionary<int, StoredResources> levelCosts))
            {
                return false;
            }

            if (!levelCosts.TryGetValue(level, out StoredResources buildCost) || buildCost == null)
            {
                return false;
            }

            cost = buildCost;
            return true;
        }

        public static bool CanAffordBuilding(BuildingType buildingType, Camp camp, int level = 1)
        {
            if (camp == null)
            {
                return false;
            }

            if (!TryGetBuildCost(buildingType, level, out StoredResources cost))
            {
                return false;
            }

            return camp.resources.food >= cost.food &&
                   camp.resources.wood >= cost.wood &&
                   camp.resources.ore >= cost.ore;
        }

        public BuildingTotalType GetBuildingTotalType(BuildingType buildingType)
        {
            return buildingType switch
            {
                BuildingType.主城 => MainCity.totalType,
                BuildingType.副城 => SubCity.totalType,
                BuildingType.军营 => Barracks.totalType,
                _ => throw new System.ArgumentException($"未知的建筑类型：{buildingType}")
            };
        }

        public static BuildingBase CreateBuilding(BuildingType buildingType, MapBlock location, Camp occupiedCamp, bool consumeCost = true)
        {
            if (occupiedCamp == null)
            {
                throw new System.ArgumentNullException(nameof(occupiedCamp));
            }
            if (location == null)
            {
                throw new System.ArgumentNullException(nameof(location));
            }

            // 军营必须先通过蓝图解锁。
            if (buildingType == BuildingType.军营 && !occupiedCamp.isBarracksBlueprintUnlocked)
            {
                throw new System.Exception("缺少军营蓝图，无法建造军营。");
            }
            if (consumeCost && !CanAffordBuilding(buildingType, occupiedCamp))
            {
                throw new System.Exception($"资源不足，无法建造{buildingType}。");
            }

            BuildingBase building;
            switch (buildingType)
            {
                case BuildingType.主城:
                    building = new MainCity(occupiedCamp, location, 1);
                    TurnSystem.TurnController.Instance.RegistBuilding(building, null);
                    break;
                case BuildingType.副城:
                    building = new SubCity(occupiedCamp, location, 1);
                    TurnSystem.TurnController.Instance.RegistBuilding(building, null);
                    break;
                case BuildingType.军营:
                    building = new Barracks(occupiedCamp, location, 1);
                    TurnSystem.TurnController.Instance.RegistBuilding(building, null);
                    break;
                default:
                    throw new System.ArgumentException($"未知的建筑类型：{buildingType}");
            }

            InitBuildingGo(building);
            if (consumeCost)
            {
                ConsumeBuildCost(buildingType, occupiedCamp, 1);
            }

            return building;
        }

        private static void ConsumeBuildCost(BuildingType buildingType, Camp camp, int level)
        {
            if (camp == null || !TryGetBuildCost(buildingType, level, out StoredResources cost))
            {
                return;
            }

            if (cost.food > 0)
            {
                camp.AddResources(MapResourcesType.粮食, -cost.food);
            }

            if (cost.wood > 0)
            {
                camp.AddResources(MapResourcesType.森林, -cost.wood);
            }

            if (cost.ore > 0)
            {
                camp.AddResources(MapResourcesType.矿石, -cost.ore);
            }
        }

        public static void InitBuildingGo(BuildingBase building)
        {
            // 优先阵营精确预制体；若缺失则回退到人类/半神资源，避免空对象实例化。
            List<string> candidatePaths = new List<string>
            {
                $"Prefabs/Map/{building.type}_{building.owner.type}",
                $"Prefabs/Map/{building.type}_{CampType.人类}",
                $"Prefabs/Map/{building.type}_{CampType.半神}"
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

                GameObject buildingGo = GameObject.Instantiate(prefab);
                buildingGo.name = $"{building.type}_{building.owner.type}";
                building.SetBuildingGo(buildingGo);
                return;
            }

            Debug.LogWarning($"位于路径 Prefabs/Map 下未找到可用建筑预制体。建筑={building.type}，阵营={building.owner.type}。");
        }
    }
}
