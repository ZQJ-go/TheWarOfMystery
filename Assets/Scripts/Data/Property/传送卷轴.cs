using System.Collections;
using System.Collections.Generic;
using CampSystem;
using JetBrains.Annotations;
using MapSystem;
using UnitSystem;
using UnityEngine;

namespace PropertySystem
{
    /* 
     * 描述：
     * 作者：sine5RAD
     */
    public class 传送卷轴 : PropertyBase, IEffectOnUnit, IEffectOnBlock
    {
        private UnitBase _targetUnit; // 传送目标单位
        private MapBlock _targetBlock; // 传送目标地块
        public void ApplyEffectOnUnit(Camp camp, UnitBase unit)
        {
            if(unit.camp != camp)
            {
                throw new System.Exception("传送卷轴只能对己方单位使用！");
            }
            if(unit.pathQueue.Count > 0)
            {
                throw new System.Exception("正在移动的单位不能使用传送卷轴！");
            }
            _targetUnit = unit;
        }
        public void ApplyEffectOnBlock(Camp camp, MapBlock block)
        {
            if(block.unit != null)
            {
                throw new System.Exception("目标地块上有单位，无法传送！");
            }
            if(!block.isExploredByCamp[camp.type])
            {
                throw new System.Exception("目标地块未被探索过，无法传送！");
            }
            _targetBlock = block;
            if(_targetUnit == null)
            {
                throw new System.Exception("请先选择要传送的单位！");
            }
            // 执行传送
            _targetUnit.TeleportTo(_targetBlock);
        }
        public 传送卷轴(): base()
        {
            type = PropertyType.传送卷轴;
        }
    }
}