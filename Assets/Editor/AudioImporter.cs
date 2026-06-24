using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;

namespace WMGame.AudioFrame
{
    public class AudioImporter : AssetPostprocessor
    {
        private enum AudioFolderType
        {
            Music,
            SFX
        }

        private static readonly string MusicJsonFilePath = Path.Combine(Application.dataPath, "Resources/Audio/Music", "music_list.json");
        private static readonly string SfxJsonFilePath = Path.Combine(Application.dataPath, "Resources/Audio/SFX", "sfx_list.json");

        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            ProcessImportedAssets(importedAssets);
            ProcessImportedAssets(movedAssets);
            ProcessDeletedAssets(deletedAssets);
            ProcessDeletedAssets(movedFromAssetPaths);
        }

        private static void ProcessImportedAssets(string[] assetPaths)
        {
            foreach (string path in assetPaths)
            {
                if (!IsAudioFile(path) || !TryGetAudioFolderType(path, out AudioFolderType audioFolderType))
                {
                    continue;
                }

                string jsonFilePath = GetJsonFilePath(audioFolderType);
                AudioTypeList audioTypeList = LoadAudioList(jsonFilePath);
                string resourcePath = GetResourcePath(path);

                if (audioTypeList.audios.All(audio => audio.Path != resourcePath))
                {
                    AudioType newAudio = new AudioType(Path.GetFileNameWithoutExtension(path), resourcePath);
                    audioTypeList.audios.Add(newAudio);
                    SaveAudioList(jsonFilePath, audioTypeList);
                    Debug.Log($"检测到新音频文件: {newAudio.Name}，已添加到{GetJsonFileName(audioFolderType)}。");
                }
            }
        }

        private static void ProcessDeletedAssets(string[] assetPaths)
        {
            foreach (string path in assetPaths)
            {
                if (!IsAudioFile(path) || !TryGetAudioFolderType(path, out AudioFolderType audioFolderType))
                {
                    continue;
                }

                string jsonFilePath = GetJsonFilePath(audioFolderType);
                AudioTypeList audioTypeList = LoadAudioList(jsonFilePath);
                string resourcePath = GetResourcePath(path);
                int removedCount = audioTypeList.audios.RemoveAll(audio => audio.Path == resourcePath);

                if (removedCount > 0)
                {
                    SaveAudioList(jsonFilePath, audioTypeList);
                    Debug.Log($"检测到音频文件被删除: {path}，已从{GetJsonFileName(audioFolderType)}中移除。");
                }
            }
        }

        private static AudioTypeList LoadAudioList(string jsonFilePath)
        {
            if (File.Exists(jsonFilePath))
            {
                string json = File.ReadAllText(jsonFilePath);
                return JsonUtility.FromJson<AudioTypeList>(json) ?? new AudioTypeList();
            }

            return new AudioTypeList();
        }

        private static void SaveAudioList(string jsonFilePath, AudioTypeList list)
        {
            string directoryPath = Path.GetDirectoryName(jsonFilePath);
            if (!string.IsNullOrEmpty(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            string json = JsonUtility.ToJson(list, true);
            File.WriteAllText(jsonFilePath, json);
            AssetDatabase.Refresh();
            Debug.Log($"{Path.GetFileName(jsonFilePath)} 文件已成功更新！");
        }

        private static bool IsAudioFile(string path)
        {
            string extension = Path.GetExtension(path).ToLower();
            return extension == ".mp3" || extension == ".ogg" || extension == ".wav" || extension == ".aif"
            || extension == ".aiff";
        }

        private static bool TryGetAudioFolderType(string assetPath, out AudioFolderType audioFolderType)
        {
            if (assetPath.Contains("/Resources/Audio/Music/"))
            {
                audioFolderType = AudioFolderType.Music;
                return true;
            }

            if (assetPath.Contains("/Resources/Audio/SFX/"))
            {
                audioFolderType = AudioFolderType.SFX;
                return true;
            }

            audioFolderType = AudioFolderType.Music;
            return false;
        }

        private static string GetJsonFilePath(AudioFolderType audioFolderType)
        {
            return audioFolderType == AudioFolderType.Music ? MusicJsonFilePath : SfxJsonFilePath;
        }

        private static string GetJsonFileName(AudioFolderType audioFolderType)
        {
            return audioFolderType == AudioFolderType.Music ? "music_list.json" : "sfx_list.json";
        }

        // 将完整的资源路径 (Assets/Resources/Music/song.mp3) 转换为Resources.Load所需的相对路径 (Music/song)
        private static string GetResourcePath(string assetPath)
        {
            string path = assetPath.Substring(assetPath.IndexOf("/Resources/") +
            "/Resources/".Length);
            path = path.Substring(0, path.LastIndexOf('.'));
            return path;
        }
    }
}