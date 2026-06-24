using System.Collections;
using System.Collections.Generic;
using CampSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using WMGame.AudioFrame;
using WMGame.WMScript.SceneFrame;
using WMGame.WMScript.UIFrame;

/* 
 * 描述：
 * 作者：sine5RAD
 */
public class GameScene : SceneBase
{
    private GameInitData _initData;
    public GameScene(GameInitData initData)
    {
        this._initData = initData;
        Debug.Log(initData.race);
    }
    public override void EnterScene(Scene scene, LoadSceneMode loadSceneMode)
    {
        // Debug.Log($"加载{_initData.race}");
        base.EnterScene(scene, loadSceneMode);
        MapGenerator.Instance.playerCampType = _initData.race;
        MapGenerator.Instance.lv = _initData.lv;
        CampDb.Instance.ResetCamps();
        UIManager.Instance.Push(new GameView(GameView.uiType));
        switch(_initData.race)
        {
            case CampSystem.CampType.人类:
                AudioManager.Instance.PlayAudio("DeAthY");
                break;
            case CampSystem.CampType.兽人:
                AudioManager.Instance.PlayAudio("Nature");
                break;
            case CampSystem.CampType.半神:
                AudioManager.Instance.PlayAudio("Back To");
                break;
        }
        Debug.Log("进入游戏场景");
    }
    public override void ExitScene()
    {
        ClearGeneratedContent();
    }

    private void ClearGeneratedContent()
    {
        MapGenerator mapGenerator = MapGenerator.Instance;
        if (mapGenerator != null)
        {
            Object.Destroy(mapGenerator.gameObject);
        }
        CampDb.Instance.ResetCamps();
        UIManager.Instance.Clear();
    }
}
