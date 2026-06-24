using WMGame.WMScript.Singleton;
using UnityEngine;

namespace WMGame.AudioFrame
{
    /* 
    * 描述：挂载到场景里的AudioManager上面
    * 作者：sine5RAD
    */
    public class AudioRoot : MonoSingleton<AudioRoot>
    {
        private AudioSource _audioSource;
        private void OnEnable()
        {
            Debug.Log("AudioRoot OnEnable");
            _audioSource = GetComponent<AudioSource>();
            AudioManager.Instance.SetAudioSource(_audioSource);
        }

        private void Start()
        {
            DontDestroyOnLoad(gameObject);
            AudioManager.Instance.PlayAudio("野兽");
        }

        private void Update()
        {
            if(!AudioManager.Instance.isPlaying)
            {
                AudioManager.Instance.Repeat();
            }
            if(Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                AudioManager.Instance.PlaySfx("鼠标单击声");
            }
        }
    }
}