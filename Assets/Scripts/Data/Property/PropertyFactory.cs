using UnityEngine;
using WMGame.WMScript.Singleton;

namespace PropertySystem
{
    /*
     * 属性工厂类：用于创建各种道具实例
     */
    public class PropertyFactory : Singleton<PropertyFactory>
    {
        public PropertyBase CreateProperty(PropertyType propertyType)
        {
            Debug.Log($"正在创建道具：{propertyType}");
            return propertyType switch
            {
                PropertyType.治疗药剂 => new 治疗药剂(),
                PropertyType.增援号角 => new 增援号角(),
                PropertyType.经验书 => new 经验书(),
                PropertyType.蓝图碎片 => new 蓝图碎片(),
                PropertyType.侦查卷轴 => new 侦查卷轴(),
                PropertyType.行动力恢复 => new 行动力恢复(),
                PropertyType.传送卷轴 => new 传送卷轴(),
                PropertyType.撤退卷轴 => new 撤退卷轴(),
                _ => throw new System.Exception($"未知的属性类型：{propertyType}")
            };
        }

        public PropertyBase CreateRandomProperty()
        {
            var propertyTypes = System.Enum.GetValues(typeof(PropertyType));
            var randomType = (PropertyType)propertyTypes.GetValue(Random.Range(0, propertyTypes.Length));
            return CreateProperty(randomType);
        }
    }
}
