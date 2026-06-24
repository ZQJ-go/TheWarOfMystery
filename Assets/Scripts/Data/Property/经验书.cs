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
    public class 经验书 : PropertyBase, IEffectOnCamp
    {
        public void ApplyEffectOnCamp(Camp camp)
        {
            camp.xp += 50; // 增加50点经验值，具体数值可以根据需要调整
            camp.level++;
        }
        public 经验书()
        {
            type = PropertyType.经验书;
        }
    }
}
