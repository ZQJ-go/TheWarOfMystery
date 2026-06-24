using System.Collections.Generic;
using CampSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

public class RaceSelectorView : BasePanel
{
    private static readonly string _name = "RaceSelectorView";
    private static readonly string _path = "Prefabs/Panels/MainMenuScene/RaceSelectorView/RaceSelectorView";
    public static readonly new UIType uiType = new UIType(_name, _path);
    public GameInitData initData;
    public RaceSelectorView(UIType uIType, GameInitData initData) : base(uIType)
    {
        this.initData = initData;
    }

    private Image _raceImg;
    private TextMeshProUGUI _raceName, _raceDescription, _raceEffect;
    private GameObject _raceButtonMask;
    private Dictionary<CampType, GameObject> _raceButtonMasks = new Dictionary<CampType, GameObject>();
    private List<GameObject> _activeMasks = new List<GameObject>();
    private GameObject _raceContant;
    private RaceSelectorController _controller;
    public override void OnStart()
    {
        base.OnStart();
        _raceImg = UIMethods.Instance.GetComponentInChildren<Image>(activeObj, "RaceImg");
        _raceName = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "RaceName");
        // _raceDescription = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "RaceDescription");
        _raceEffect = UIMethods.Instance.GetComponentInChildren<TextMeshProUGUI>(activeObj, "RaceEfficient");
        _raceButtonMask = Resources.Load<GameObject>("Prefabs/Panels/MainMenuScene/RaceSelectorView/ButtonMask");
        _raceContant = UIMethods.Instance.FindObjectInChildren(activeObj, "RaceContent");
        _controller = UIMethods.Instance.GetComponent<RaceSelectorController>(activeObj);
    }
    public void UpdateView(RaceSelectorModel model)
    {
        foreach (var mask in _activeMasks)
        {
            mask.SetActive(false);
        }
        _activeMasks.Clear();
        _activeMasks.Add(InitRaceButtonMask(GetSelectableCampType(model.initData.race, -1)));
        _activeMasks.Add(InitRaceButtonMask(GetSelectableCampType(model.initData.race, 0)));
        _activeMasks.Add(InitRaceButtonMask(GetSelectableCampType(model.initData.race, 1)));
        for(int index = 0; index < _activeMasks.Count; index++)
        {
            var mask = _activeMasks[index];
            mask.transform.SetSiblingIndex(index);
        }
        _raceName.text = model.initData.race.ToString();
        if (model.TryGetRaceInfo(model.initData.race, out var raceInfo))
        {
            // _raceDescription.text = raceInfo.description;
            _raceEffect.text = raceInfo.effect;
        }
        else
        {
            // _raceDescription.text = "暂无种族描述";
            _raceEffect.text = "暂无种族效果";
        }
        _raceImg.sprite = Resources.Load<Sprite>($"Art/Races/{model.initData.race}/img");
    }
    private GameObject InitRaceButtonMask(CampType type)
    {
        if (type == CampType.无)
        {
            return null;
        }
        Debug.Log("InitRaceButtonMask: " + type);
        if(! _raceButtonMasks.ContainsKey(type))
        {
            var mask = GameObject.Instantiate(_raceButtonMask, _raceContant.transform);
            mask.name = type.ToString() + "BtnMask";
            _raceButtonMasks[type] = mask;
            UIMethods.Instance.GetComponentInChildren<Button>(mask, "RaceBtn").onClick.AddListener(() =>
            {
                _controller.SetRace(type);
            });
            UIMethods.Instance.GetComponentInChildren<Image>(mask, "RaceIcon").sprite = Resources.Load<Sprite>($"Art/Races/{type}/Icon");
        }
        _raceButtonMasks[type].SetActive(true);
        return _raceButtonMasks[type];
    }
    private static CampType GetSelectableCampType(CampType current, int offset)
    {
        CampType[] selectableCampTypes = GetSelectableCampTypes();
        int currentIndex = System.Array.IndexOf(selectableCampTypes, current);
        if (currentIndex < 0)
        {
            currentIndex = 0;
        }

        int count = selectableCampTypes.Length;
        return selectableCampTypes[(currentIndex + offset + count) % count];
    }

    private static CampType[] GetSelectableCampTypes()
    {
        CampType[] campTypes = (CampType[])System.Enum.GetValues(typeof(CampType));
        List<CampType> selectableCampTypes = new List<CampType>(campTypes.Length);
        foreach (CampType campType in campTypes)
        {
            if (campType == CampType.无)
            {
                continue;
            }

            selectableCampTypes.Add(campType);
        }

        return selectableCampTypes.ToArray();
    }
}