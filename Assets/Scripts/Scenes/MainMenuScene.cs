using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WMGame.WMScript.SceneFrame;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：主菜单场景
 * 作者：sine5RAD
 */
public class MainMenuScene : SceneBase
{
    public override void EnterScene(Scene scene, LoadSceneMode loadSceneMode)
    {
        base.EnterScene(scene, loadSceneMode);
        UIManager.Instance.Push(new MainMenuView(MainMenuView.uiType));
        Debug.Log("进入主菜单场景");
    }
    public override void ExitScene()
    {
        Debug.Log("退出主菜单场景");
    }
}
