using UnityEngine.SceneManagement;

namespace WMGame.WMScript.SceneFrame
{
    /// <summary>
    /// 场景基类
    /// </summary>
    public abstract class SceneBase
    {
        /// <summary>
        /// 进入该场景时触发
        /// </summary>
        public virtual void EnterScene(Scene scene, LoadSceneMode loadSceneMode)
        {
            SceneManager.sceneLoaded -= EnterScene;
        }
        public virtual void EnterScene()
        {
            SceneManager.sceneLoaded -= EnterScene;
        }


        /// <summary>
        /// 退出该场景时触发
        /// </summary>
        public abstract void ExitScene();

    }
}
