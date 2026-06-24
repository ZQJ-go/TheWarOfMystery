using System.Collections;
using System.Collections.Generic;
using CampSystem;
using JetBrains.Annotations;
using UnitSystem;
using UnityEngine;

namespace PropertySystem
{
    /* 
     * 描述：
     * 作者：sine5RAD
     */
    public class 侦查卷轴 : PropertyBase, IEffectOnUnit
    {
        private static readonly int _revealRange = 5;
        public void ApplyEffectOnUnit(Camp camp, UnitBase unit)
        {
            if (unit.camp != camp)
            {
                throw new System.Exception("侦查卷轴只能对己方单位使用！");
            }
            var location = unit.location;
            var blockList = MapGenerator.Instance.GetBlocksInRange(location, _revealRange); // 获取单位周围5格范围内的地块
            foreach (var block in blockList)
            {
                block.isExploredByCamp[camp.type] = true; // 将这些地块标记为已被当前阵营探索过
                block.isVisibleToCamp[camp.type] = true; // 将这些地块标记为当前阵营可见
            }
        }
        public 侦查卷轴(): base()
        {
            type = PropertyType.侦查卷轴;
        }
    }
}