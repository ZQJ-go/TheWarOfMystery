using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class TipView : BasePanel
{
    private static readonly string _name = "TipView";
    private static readonly string _path = "Prefabs/Panels/GameScene/TipView/TipView";
    public static new UIType uiType = new UIType(_name, _path);
    public TipView(UIType uiType) : base(uiType)
    {
    }
    public override void OnUpdate()
    {
        base.OnUpdate();
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            UIManager.Instance.Pop();
        }
    }
}
