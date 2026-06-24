using System.Collections;
using System.Collections.Generic;
using CampSystem;
using UnityEngine;

namespace PropertySystem
{
    /* 
     * 描述：
     * 作者：sine5RAD
     */
    public class 行动力恢复 : PropertyBase, IEffectOnCamp
    {
        private static readonly int movementIncrease = 2;
        public void ApplyEffectOnCamp(Camp camp)
        {
            camp.currentMovement += movementIncrease;
        }
        public 行动力恢复(): base()
        {
            type = PropertyType.行动力恢复;
        }
    }
}