using System.Collections;
using System.Collections.Generic;
using CampSystem;
using UnitSystem;
using UnityEngine;

namespace PropertySystem
{
    /* 
     * 描述：
     * 作者：sine5RAD
     */
    public class 治疗药剂 : PropertyBase, IEffectOnUnit
    {
        private static readonly float _healPercentage = 0.5f;
        public void ApplyEffectOnUnit(Camp camp, UnitBase unit)
        {
            if (unit.camp != camp)
            {
                throw new System.Exception("治疗药剂只能对己方单位使用！");
            }
            
            unit.HealByPercentage(_healPercentage); // 治疗单位，恢复一半最大生命值
            Debug.Log($"治疗药剂治疗了单位{unit.name}，恢复了{unit.maxHP * _healPercentage}点生命值！");
        }

        public 治疗药剂(): base()
        {
            type = PropertyType.治疗药剂;
        }
    }
}
