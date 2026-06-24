using System.Collections;
using System.Collections.Generic;
using CampSystem;
using MapSystem;
using PropertySystem;
using UnitSystem;
using UnityEngine;

namespace PropertySystem
{
    /* 
     * 描述：
     * 作者：sine5RAD
     */
    public class 增援号角 : PropertyBase, IEffectOnBlock
    {
        public void ApplyEffectOnBlock(Camp camp, MapBlock block)
        {
            if (block.unit != null)
            {
                throw new System.Exception("增援号角无法对已有单位的地块使用！");
            }
            if (block.owner != camp.type)
            {
                throw new System.Exception("增援号角只能对己方地块使用！");
            }
            // 在地块上随机生成一个友军单位
            UnitFactory.CreateRandomFriendlyUnit(camp, block);
            Debug.Log($"增援号角在地块({block.x}, {block.y})上召唤了一个友军单位！");
        }
        public 增援号角(): base()
        {
            type = PropertyType.增援号角;
        }
    }

}