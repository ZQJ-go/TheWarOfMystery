using System.Collections.Generic;
using CampSystem;
using MapSystem;
using UnitSystem;
using UnityEngine;
using WMGame.WMScript.Singleton;

namespace PropertySystem
{
    public enum PropertyType
    {
        增援号角,
        治疗药剂,
        经验书,
        蓝图碎片,
        行动力恢复,
        侦查卷轴,
        传送卷轴,
        撤退卷轴,
    }

    /// <summary>
    /// 道具基类
    /// </summary>
    public class PropertyBase
    {
        public static readonly int cost = 2;
        public PropertyType type;

        public virtual void ApplyEffect(Camp camp, MapBlock block, UnitBase unit)
        {
            if (this is IEffectOnUnit propertyEffectOnUnit)
            {
                propertyEffectOnUnit.ApplyEffectOnUnit(camp, unit);
            }

            if (this is IEffectOnBlock propertyEffectOnBlock)
            {
                propertyEffectOnBlock.ApplyEffectOnBlock(camp, block);
            }

            if (this is IEffectOnCamp propertyEffectOnCamp)
            {
                propertyEffectOnCamp.ApplyEffectOnCamp(camp);
            }
        }

        public static int GetCost(PropertyType propertyType)
        {
            return propertyType switch
            {
                PropertyType.增援号角 => 增援号角.cost,
                PropertyType.治疗药剂 => 治疗药剂.cost,
                PropertyType.经验书 => 经验书.cost,
                PropertyType.蓝图碎片 => 蓝图碎片.cost,
                PropertyType.行动力恢复 => 行动力恢复.cost,
                PropertyType.侦查卷轴 => 侦查卷轴.cost,
                PropertyType.传送卷轴 => 传送卷轴.cost,
                PropertyType.撤退卷轴 => 撤退卷轴.cost,
                _ => throw new System.Exception($"未知的属性类型：{propertyType}")
            };
        }
    }

    /// <summary>
    /// 蓝图碎片道具：用于解锁军营
    /// </summary>
    public class 蓝图碎片 : PropertyBase, IEffectOnCamp
    {
        public new static readonly int cost = 2;

        public 蓝图碎片()
        {
            type = PropertyType.蓝图碎片;
        }

        public void ApplyEffectOnCamp(Camp camp = null)
        {
            if (camp == null)
            {
                Debug.LogWarning("蓝图碎片使用失败：阵营为空。");
                return;
            }

            if (camp.isBarracksBlueprintUnlocked)
            {
                Debug.Log("军营蓝图已解锁，本次使用不再重复解锁。");
                return;
            }

            camp.UnlockBarracksByBlueprint();
            Debug.Log("已使用蓝图碎片：军营解锁成功。");
        }
    }
    public class PropertyDataBase: Singleton<PropertyDataBase>
    {
        public Dictionary<PropertyType, string> descriptions = new Dictionary<PropertyType, string>()
        {
            { PropertyType.增援号角, "立即获得一名随机职业的1级单位" },
            { PropertyType.治疗药剂, "恢复一个单位50%的HP" },
            { PropertyType.经验书, "获得50经验" },
            { PropertyType.蓝图碎片, "解锁1个随机蓝图" },
            { PropertyType.行动力恢复, "恢复2点行动力" },
            { PropertyType.侦查卷轴, "揭示周围5格视野" },
            { PropertyType.传送卷轴, "移动单位到任意已探索格" },
            { PropertyType.撤退卷轴, "单位返回最近主城" },
        };
    }
}
