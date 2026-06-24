using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class SettingView : BasePanel
{
    private static readonly string _path = "Prefabs/Panels/GlobalUI/SettingView/SettingView";
    private static readonly string _name = "SettingView";
    public static new UIType uiType = new(_name, _path);
    public SettingView(UIType uiType): base(uiType)
    {
    }
}
