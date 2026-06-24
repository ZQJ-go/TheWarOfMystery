using System.Collections;
using System.Collections.Generic;
using BalanceSystem;
using Unity.VisualScripting;
using UnityEngine;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class LevelSelectorModel: ModelBase<LevelSelectorModel>
{
    public GameInitData initData;
    public LevelSelectorModel(GameInitData initData)
    {
        this.initData = initData;
        this.initData.lv = Mathf.Clamp(this.initData.lv <= 0 ? 1 : this.initData.lv, 1, BalanceTables.MaxStage);
    }

    public void AddLv()
    {
        initData.lv = Mathf.Clamp(initData.lv + 1, 1, BalanceTables.MaxStage);
        Update();
    }
    public void SubLv()
    {
        initData.lv = Mathf.Clamp(initData.lv - 1, 1, BalanceTables.MaxStage);
        Update();
    }
    public void SetLv(int lv)
    {
        initData.lv = Mathf.Clamp(lv, 1, BalanceTables.MaxStage);
        Update();
    }
}
