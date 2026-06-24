using BalanceSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

/// <summary>
/// 主菜单关卡选择界面视图。
/// </summary>
public class LevelSelectorView : BasePanel
{
    private static readonly string _name = "LevelSelectorView";
    private static readonly string _path = "Prefabs/Panels/MainMenuScene/LevelSelectorView/LevelSelectorView";
    public static readonly new UIType uiType = new UIType(_name, _path);

    public GameInitData initData;

    private Image _raceIcon;
    private TextMeshProUGUI _raceName;
    private TextMeshProUGUI _lvName;
    private TextMeshProUGUI _lvTurnNum;

    public LevelSelectorView(UIType uiType, GameInitData initData) : base(uiType)
    {
        this.initData = initData;
    }

    public override void OnStart()
    {
        base.OnStart();
        _raceIcon = UIMethods.Instance.GetComponentInChildren<Image>(activeObj, "RaceIcon");
        _raceName = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "RaceName");
        UIMethods.Instance.GetComponentInChildren<Image>(activeObj, "LvImg");
        _lvName = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "LvName");
        _lvTurnNum = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "LvTurnNum");

        if (_raceIcon != null)
        {
            _raceIcon.sprite = Resources.Load<Sprite>($"Art/Races/{initData.race}/icon");
        }

        if (_raceName != null)
        {
            _raceName.text = initData.race.ToString();
        }
    }

    public void UpdateView(LevelSelectorModel model)
    {
        int stage = Mathf.Clamp(model.initData.lv, 1, BalanceTables.MaxStage);
        _lvName.text = $"Lv.{stage}";
        _lvTurnNum.text = $"回合数：{BalanceTables.GetTargetTurns(stage)}";
    }
}
