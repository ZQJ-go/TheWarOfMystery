using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.SceneFrame;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class EndView : BasePanel
{
    private static readonly string _name = "EndView";
    private static readonly string _path = "Prefabs/Panels/GameScene/EndView/EndView";
    public static readonly new UIType uiType = new UIType(_name, _path);
    private bool _isWin;
    private int _totalTurns;
    private int _credit;
    private int _coin;
    private int _rank;

    private TextMeshProUGUI _turnText, _creditText, _coinText, _rankText;
    private Image _title;
    private Button _return2MainMenuBtn;
    public EndView(UIType uiType, bool isWin, int totalTurns, int credit, int coin, int rank) : base(uiType)
    {
        _isWin = isWin;
        _totalTurns = totalTurns;
        _credit = credit;
        _coin = coin;
        _rank = rank;
    }

    public override void OnStart()
    {
        base.OnStart();
        _turnText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "Turn");
        _turnText.text = _totalTurns.ToString();
        _creditText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "Credit");
        _creditText.text = _credit.ToString();
        _coinText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "Coin");
        _coinText.text = _coin.ToString();
        _rankText = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "Rank");
        _rankText.text = _rank.ToString();

        _title = UIMethods.Instance.GetComponentInChildren<Image>(activeObj, "Title");
        if (_isWin)
        {
            _title.sprite = Resources.Load<Sprite>("Art/UI/EndView/成功标题");
        }
        else
        {
            _title.sprite = Resources.Load<Sprite>("Art/UI/EndView/失败标题");
        }

        _return2MainMenuBtn = UIMethods.Instance.GetComponentInChildren<Button>(activeObj, "Return2MainMenu");
        _return2MainMenuBtn.onClick.AddListener(() =>
        {
            SceneController.Instance.LoadScene("MainMenuScene", new MainMenuScene());
        });
    }
}
