using UnityEngine;

namespace WMGame.WMScript.Singleton
{
    /* 
     * 描述：MonoBehaviour 单例模式基类
     * 作者：sine5RAD
     */
    public class MonoSingleton<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static readonly object _lock = new object();
        private static T _instance;
        public static T Instance
        {
            get
            {
                _instance = FindObjectOfType<T>();
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        GameObject singletonObject = new GameObject(typeof(T).Name);
                        _instance = singletonObject.AddComponent<T>();
                        DontDestroyOnLoad(singletonObject);
                    }
                }
                return _instance;
            }
        }

        public static InstanceType GetTypeInstance<InstanceType>() where InstanceType : MonoBehaviour
        {
            return Instance as InstanceType;
        }

        protected virtual void Awake()
        {
            if (_instance == null)
            {
                _instance = this as T;
                if (transform.parent == null)
                {
                    DontDestroyOnLoad(gameObject);
                }
            }
            else if (_instance != this)
            {
                Debug.LogWarning($"实例已存在，销毁多余的 {GetType().Name}");
                Destroy(gameObject);
                return;
            }

            Init();
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        protected virtual void Init() { }
    }

}