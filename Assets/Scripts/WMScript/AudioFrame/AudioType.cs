using UnityEngine;

namespace WMGame.AudioFrame
{
    /* 
     * 描述：音频类型，存储音频名称与路径
     * 作者：sine5RAD
     */
    [System.Serializable]
    public class AudioType
    {
        [SerializeField] private string _name;
        public string Name { get { return _name; } }
        [SerializeField] private string _path;
        public string Path { get { return _path; } }

        public AudioType(string name, string path)
        {
            this._name = name;
            this._path = path;
        }
    }
}
