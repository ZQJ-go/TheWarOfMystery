namespace WMGame.WMScript.Singleton
{
    /* 
     * 描述：单例模式基类
     * 作者：sine5RAD
     */
    public class Singleton<T> where T : new()
    {
        private static readonly object _lock = new object();
        private static T _instance;
        public static T Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        _instance = new T();
                        (_instance as Singleton<T>)?.OnCreated();
                    }
                }
                return _instance;
            }
        }

        protected Singleton() { }
        protected virtual void OnCreated() { }
    }
}
