using System.Collections;
using System.Collections.Generic;
using BuildingSystem;
using CampSystem;
using UnitSystem;
using Unity.IO.LowLevel.Unsafe;
using UnityEngine;

namespace PropertySystem
{
    /* 
     * 描述：撤退卷轴，使用后可以将单位撤退最近的城市建筑
     * 作者：sine5RAD
     */
    public class 撤退卷轴 : PropertyBase, IEffectOnUnit
    {
        public void ApplyEffectOnUnit(Camp camp, UnitBase unit)
        {
            if (unit.camp != camp)
            {
                throw new System.Exception("撤退卷轴只能对己方单位使用！");
            }
            if (unit.pathQueue.Count > 0)
            {
                throw new System.Exception("正在移动的单位不能使用撤退卷轴！");
            }
            // 收集所有城市建筑并按距离升序排序，最近的满了就尝试下一个
            List<KeyValuePair<BuildingSystem.BuildingBase, int>> candidateCities = new List<KeyValuePair<BuildingSystem.BuildingBase, int>>();
            foreach (var building in camp.buildings)
            {
                if (BuildingTotalType.城市 == BuildingFactory.Instance.GetBuildingTotalType(building.type))
                {
                    int distance = Mathf.Abs(unit.location.x - building.location.x) + Mathf.Abs(unit.location.y - building.location.y);
                    candidateCities.Add(new KeyValuePair<BuildingSystem.BuildingBase, int>(building, distance));
                }
            }
            candidateCities.Sort((a, b) => a.Value.CompareTo(b.Value));
            if (candidateCities.Count == 0)
            {
                throw new System.Exception("没有找到可撤退的城市建筑！");
            }

            foreach (var cityEntry in candidateCities)
            {
                BuildingSystem.BuildingBase city = cityEntry.Key;
                for (int i = city.location.x; i < city.location.x + city.length; i++)
                {
                    for (int j = city.location.y; j < city.location.y + city.width; j++)
                    {
                        if (MapGenerator.Instance.GetMapBlock(new Vector2Int(i, j)).unit == null)
                        {
                            unit.TeleportTo(MapGenerator.Instance.GetMapBlock(new Vector2Int(i, j)));
                            Debug.Log($"撤退卷轴将单位{unit.name}撤退到了{new Vector2Int(i, j)}！");
                            return;
                        }
                    }
                }

                Debug.Log($"城市{new Vector2Int(city.location.x, city.location.y)}已满，尝试在城市下属地块中寻找空位！");
                foreach (var block in city.occupiedBlocks)
                {
                    if (block.unit == null)
                    {
                        unit.TeleportTo(block);
                        Debug.Log($"撤退卷轴将单位{unit.name}撤退到了{new Vector2Int(block.x, block.y)}！");
                        return;
                    }
                }
            }

            throw new System.Exception("没有找到可撤退的城市建筑！");
        }
        public 撤退卷轴()
        {
            this.type = PropertyType.撤退卷轴;
        }
    }
}
