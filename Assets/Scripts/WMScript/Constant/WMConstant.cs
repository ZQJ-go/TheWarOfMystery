using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WMGame.WMScript.Constant
{
    /* 
     * 描述：游戏常量定义
     * 作者：sine5RAD
     */
    public static class WMConstant
    {
        public readonly static int MAP_WIDTH = 20;
        public readonly static int MAP_HEIGHT = 20;
        public readonly static int 建筑物最高等级 = 5;
        public readonly static int 资源点最高等级 = 5;
        public readonly static int 荒地行动力花费 = 1;
        public readonly static int 草地行动力花费 = 1;

        #region 场景加载相关
        public static readonly string 过渡场景名称 = "LoadingScene";
        public static class LoadingConstant
        {
            public static string[] loadingTips = new string[]
            {
                "提示：合理利用地形可以获得战斗优势！",
                "提示：升级建筑物可以提高资源产量和防御能力！",
                "提示：资源点是获取资源的关键，务必保护好它们！",
                "提示：不同类型的建筑物有不同的功能，合理搭配可以事半功倍！",
                "提示：注意敌人的动向，及时调整战略！",
                "提示：利用地形优势可以有效抵御敌人的攻击！",
                "提示：合理分配资源可以加快发展速度！",
                "提示：升级科技可以解锁更强大的单位和建筑！",
                "提示：保持军队的多样性可以应对不同的战斗情况！",
                "提示：不要忽视防御，坚固的防线是胜利的保障！"
            };
        }

        public static readonly int 每回合最大使用道具数量 = 3;
        public static readonly int 道具最大数量 = 7;

        public static readonly int 每人口粮食消费 = 1;
        public static readonly int 阵营初始货币数量 = 100;
        public static readonly int 每人口税收 = 5;
        public static float 人口增长率 = 0.2f;
        #endregion
    }

}