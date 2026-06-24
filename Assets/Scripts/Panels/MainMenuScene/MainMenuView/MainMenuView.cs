using System.Collections;
using System.Collections.Generic;
using CampSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WMGame.WMScript.SceneFrame;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class MainMenuView : BasePanel
{
    private static readonly string _name = "MainMenuView";
    private static readonly string _path = "Prefabs/Panels/MainMenuScene/MainMenuView/MainMenuView";
    public static readonly new UIType uiType = new UIType(_name, _path);

    private Button _startButton, _continueButton, _settingButton, _exitButton;
    public MainMenuView(UIType uIType) : base(uIType)
    {
    }
    public override void OnStart()
    {
        _startButton = UIMethods.Instance.GetComponentInChildren<Button>(activeObj, "StartGame");
        _startButton.onClick.AddListener(() =>
        {
            UIManager.Instance.Push(new RaceSelectorView(RaceSelectorView.uiType, new GameInitData()));
        });
        _continueButton = UIMethods.Instance.GetComponentInChildren<Button>(activeObj, "ContinueGame");
        _settingButton = UIMethods.Instance.GetComponentInChildren<Button>(activeObj, "Setting");
        _settingButton.onClick.AddListener(() =>
        {
            UIManager.Instance.Push(new SettingView(SettingView.uiType));
        });
        _settingButton.transform.parent.gameObject.SetActive(false); // TODO: 设置界面尚未完成，先隐藏设置按钮
        _exitButton = UIMethods.Instance.GetComponentInChildren<Button>(activeObj, "Exit");
    }
}

public class GameInitData
{
    public int lv = 1;
    public CampType race;
}
