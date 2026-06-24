using CampSystem;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.UIFrame;

public class RaceSelectorController: MonoBehaviour
{
    private RaceSelectorView _view;
    private RaceSelectorModel _model;
    public Button prev, next, cancel, randomlize, apply;
    private void Start()
    {
        if(UIManager.Instance.CurrentPanel is RaceSelectorView view)
        {
            _view = view;
            _model = new RaceSelectorModel();
            _model.initData = _view.initData;
            _model.AddListener(_view.UpdateView);
            prev.onClick.AddListener(() =>
            {
                _model.AddRaceIndex(-1);
            });
            next.onClick.AddListener(() =>
            {
                _model.AddRaceIndex(1);
            });
            cancel.onClick.AddListener(() =>
            {
                UIManager.Instance.Pop();
            });
            randomlize.onClick.AddListener(() =>
            {
                Debug.Log("Randomlize");
                _model.SetRace((CampType)Random.Range(1, System.Enum.GetValues(typeof(CampType)).Length));
            });
            apply.onClick.AddListener(() =>
            {
                UIManager.Instance.Push(new LevelSelectorView(LevelSelectorView.uiType, _model.initData));
            });
            randomlize.onClick.Invoke();
        }
        else
        {
            Debug.LogError("RaceSelectorController: CurrentPanel is not RaceSelectorView");
        }
    }
    public void SetRace(CampType type)
    {
        _model.SetRace(type);
    }
}