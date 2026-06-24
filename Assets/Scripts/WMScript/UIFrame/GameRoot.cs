using UnityEngine;

namespace WMGame.WMScript.UIFrame
{
    public class GameRoot : Singleton.MonoSingleton<GameRoot>
    {

        private void Start()
        {
            DontDestroyOnLoad(gameObject);
            UIManager.Instance.canvasObj = UIMethods.Instance.FindCanvas();

            #region 推入开始游戏界面
            UIManager.Instance.Push(new MainMenuView(MainMenuView.uiType));
            #endregion
            SceneFrame.SceneController.Instance.dictScene.TryAdd("MainMenuScene", new MainMenuScene());
        }

        private void Update()
        {
            UIManager.Instance.CurrentPanel?.OnUpdate();
        }
        [ContextMenu("打印UI栈")]
        public void DebugLogAllUI()
        {
            Debug.Log("当前UI栈：");
            foreach (var panel in UIManager.Instance.stackUI)
            {
                Debug.Log(panel.uiType.Name);
            }
        }
    }

}