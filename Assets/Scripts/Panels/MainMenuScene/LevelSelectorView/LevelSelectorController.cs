using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WMGame.WMScript.SceneFrame;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class LevelSelectorController : MonoBehaviour
{
    private LevelSelectorModel _model;
    private LevelSelectorView _view;
    public Button prev, next;
    public Button start, cancel;
    private void Start()
    {
        if(UIManager.Instance.CurrentPanel is LevelSelectorView view)
        {
            _view = view;
            _model = new LevelSelectorModel(view.initData);
            _model.AddListener(_view.UpdateView);
            _model.SetLv(1);
            prev.onClick.AddListener(() =>
            {
                _model.SubLv();
            });
            next.onClick.AddListener(() =>
            {
                _model.AddLv();
            });
            start.onClick.AddListener(() =>
            {
                SceneController.Instance.LoadScene("GameScene", new GameScene(_model.initData));
            });
            cancel.onClick.AddListener(() =>
            {
                UIManager.Instance.Pop();
            });
        }
        else
        {
            Debug.LogError("当前panel不是LevelSelectorView");
        }
    }
}
