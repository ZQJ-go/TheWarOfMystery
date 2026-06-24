using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using WMGame.WMScript.Singleton;

namespace WMGame.AudioFrame
{
    public class AudioManager : Singleton<AudioManager>
    {
        private AudioSource _audioSource;
        private Dictionary<string, AudioClip> _audioClipDic;
        private Dictionary<string, AudioClip> _audioClipSFXDic;

        public bool isPlaying => _audioSource != null && _audioSource.isPlaying;

        public void Add(AudioType audio)
        {
            AudioClip clip = Resources.Load<AudioClip>(audio.Path);
            if (clip == null)
            {
                Debug.LogError($"Audio clip load failed: {audio.Path}");
                return;
            }

            if (!_audioClipDic.TryAdd(audio.Name, clip))
            {
                Debug.LogError($"Duplicate music key: {audio.Name}");
            }
        }

        public void PlayAudio(string name)
        {
            if (_audioSource == null)
            {
                Debug.LogError("AudioSource is null. Make sure AudioRoot exists in scene.");
                return;
            }

            if (!_audioClipDic.TryGetValue(name, out AudioClip clip) || clip == null)
            {
                Debug.LogError($"Music not found: {name}");
                return;
            }

            _audioSource.clip = clip;
            _audioSource.Play();
        }
        public void Repeat()
        {
            if (_audioSource == null)
            {
                Debug.LogError("AudioSource is null. Make sure AudioRoot exists in scene.");
                return;
            }

            if (_audioSource.clip == null)
            {
                Debug.LogError("No audio clip assigned to AudioSource. Cannot repeat.");
                return;
            }

            _audioSource.Stop();
            _audioSource.Play();
        }

        public void RandomPlay()
        {
            if (_audioSource == null)
            {
                Debug.LogError("AudioSource is null. Cannot play music.");
                return;
            }

            if (_audioClipDic == null || _audioClipDic.Count == 0)
            {
                Debug.LogError("Music list is empty. Check Resources/Audio/Music/music_list.json and clip paths.");
                return;
            }

            string randomName = _audioClipDic.Keys.ToList()[Random.Range(0, _audioClipDic.Count)];
            PlayAudio(randomName);
        }

        public void PlaySfx(string name)
        {
            if (_audioSource == null)
            {
                Debug.LogError("AudioSource is null. Cannot play sfx.");
                return;
            }

            if (!_audioClipSFXDic.TryGetValue(name, out AudioClip clip) || clip == null)
            {
                Debug.LogError($"Sfx not found: {name}");
                return;
            }

            _audioSource.PlayOneShot(clip);
        }

        public void SetAudioSource(AudioSource audioSource)
        {
            _audioSource = audioSource;
        }

        protected override void OnCreated()
        {
            _audioClipDic = new Dictionary<string, AudioClip>();
            _audioClipSFXDic = new Dictionary<string, AudioClip>();

            LoadMusicList();
            LoadSfxList();
        }

        private void LoadMusicList()
        {
            TextAsset musicJsonAsset = Resources.Load<TextAsset>("Audio/Music/music_list");
            if (musicJsonAsset == null)
            {
                Debug.LogError("Missing Resources asset: Audio/Music/music_list");
                return;
            }

            AudioTypeList musicTypeList = JsonUtility.FromJson<AudioTypeList>(musicJsonAsset.text) ?? new AudioTypeList();
            foreach (AudioType audioType in musicTypeList.audios)
            {
                Add(audioType);
            }
        }

        private void LoadSfxList()
        {
            TextAsset sfxJsonAsset = Resources.Load<TextAsset>("Audio/SFX/sfx_list");
            if (sfxJsonAsset == null)
            {
                Debug.LogWarning("Missing Resources asset: Audio/SFX/sfx_list");
                return;
            }

            AudioTypeList sfxTypeList = JsonUtility.FromJson<AudioTypeList>(sfxJsonAsset.text) ?? new AudioTypeList();
            foreach (AudioType audioType in sfxTypeList.audios)
            {
                AddSfx(audioType);
            }
        }

        private void AddSfx(AudioType audio)
        {
            AudioClip clip = Resources.Load<AudioClip>(audio.Path);
            if (clip == null)
            {
                Debug.LogError($"Sfx clip load failed: {audio.Path}");
                return;
            }

            if (!_audioClipSFXDic.TryAdd(audio.Name, clip))
            {
                Debug.LogError($"Duplicate sfx key: {audio.Name}");
            }
        }
    }
}
