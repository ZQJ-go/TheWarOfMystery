using System.Collections;
using System.Collections.Generic;
using BuildingSystem;
using UnityEngine;
using UnityEngine.UI;
using WMGame.WMScript.Singleton;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class BuildingController : MonoSingleton<BuildingController>
{
    public Button back;
    private BuildingView _view;
    private BuildingModel _model;
    private BuildingTotalType _currentBuildingTotalType;
    private Dictionary<BuildingTotalType, List<BuildingBase>> _buildingsByType = new()
    {
        { BuildingTotalType.城市, new List<BuildingBase>() },
        { BuildingTotalType.军事, new List<BuildingBase>() },
        { BuildingTotalType.经济, new List<BuildingBase>() }
    };

    // Start is called before the first frame update
    void Start()
    {
        if(UIManager.Instance.CurrentPanel is BuildingView view)
        {
            _view = view;
            _model = new();
            _model.AddListener(_view.UpdateView);
            _model.SelectBuildingTotalType(BuildingTotalType.城市); // 默认显示城市建筑
            back.onClick.AddListener(() =>
            {
                UIManager.Instance.Pop(); // 关闭建筑面板
            });
        }
        else
        {
            Debug.LogError("当前面板不是BuildingView，无法初始化BuildingController");
        }
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Escape))
        {
            UIManager.Instance.Pop(); // 关闭建筑面板
        }
    }
    public void SetBuildingType(BuildingType type)
    {
        _model.SelectBuildingType(type);
    }
    public void SetBuildingTotalType(BuildingTotalType totalType)
    {
        _model.SelectBuildingTotalType(totalType);
    }
}
