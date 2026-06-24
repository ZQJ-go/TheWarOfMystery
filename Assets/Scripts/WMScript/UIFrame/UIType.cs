namespace WMGame.WMScript.UIFrame
{
    public class UIType
    {
        private readonly string _name;
        public string Name
        {
            get => _name;
        }

        private readonly string _path;
        public string Path
        {
            get => _path;
        }

        /// <summary>
        /// 获取UI类的信息
        /// </summary>
        /// <param name="UIName">UI名称</param>
        /// <param name="UIPath">UI路径</param>
        public UIType(string UIName, string UIPath)
        {
            _name = UIName;
            _path = UIPath;
        }
    }

}