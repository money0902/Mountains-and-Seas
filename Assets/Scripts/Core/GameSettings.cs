using System;
using System.IO;
using UnityEngine;

namespace Shanhai
{
    [Serializable]
    public class GameSettingsData
    {
        public float bgmVolume = 0.32f;
        public float sfxVolume = 0.75f;
        public bool fullscreen = true;
        public int textSpeed = 1;      // 0 慢 / 1 中 / 2 快
        public bool autoPlay = false;  // 文游自动播放
        public bool aiGiftLines = false; // AI 生成礼物台词（可选，默认关）
        public int battleDifficulty = 0; // 0 普通 / 1 轻松
    }

    /// <summary>玩家设置：音量、全屏、文本速度、自动播放等，存在 persistentDataPath/settings.json。</summary>
    public static class GameSettings
    {
        static GameSettingsData data;
        static bool loaded;

        public static string Path => System.IO.Path.Combine(Application.persistentDataPath, "settings.json");

        public static GameSettingsData Data
        {
            get
            {
                if (!loaded) Load();
                return data;
            }
        }

        public static void Load()
        {
            loaded = true;
            data = null;
            try
            {
                if (File.Exists(Path))
                    data = JsonUtility.FromJson<GameSettingsData>(File.ReadAllText(Path));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 读取设置失败: " + e.Message);
            }
            if (data == null) data = new GameSettingsData();
            data.bgmVolume = Mathf.Clamp01(data.bgmVolume <= 0f && !File.Exists(Path) ? 0.32f : data.bgmVolume);
            if (data.sfxVolume <= 0f) data.sfxVolume = 0.75f;
            data.textSpeed = Mathf.Clamp(data.textSpeed, 0, 2);
            data.battleDifficulty = Mathf.Clamp(data.battleDifficulty, 0, 1);
            ApplyAudio();
            ApplyDisplay();
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(Path, JsonUtility.ToJson(Data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 保存设置失败: " + e.Message);
            }
        }

        public static void ApplyAudio()
        {
            AudioService.BgmVolume = Data.bgmVolume;
            AudioService.SfxVolume = Data.sfxVolume;
        }

        public static void ApplyDisplay()
        {
            if (Application.isEditor) return;
            try { Screen.fullScreen = Data.fullscreen; }
            catch { }
        }

        public static float BgmVolume
        {
            get => Data.bgmVolume;
            set
            {
                Data.bgmVolume = Mathf.Clamp01(value);
                AudioService.BgmVolume = Data.bgmVolume;
            }
        }

        public static float SfxVolume
        {
            get => Data.sfxVolume;
            set
            {
                Data.sfxVolume = Mathf.Clamp01(value);
                AudioService.SfxVolume = Data.sfxVolume;
            }
        }

        public static int TextSpeed
        {
            get => Data.textSpeed;
            set { Data.textSpeed = Mathf.Clamp(value, 0, 2); Save(); }
        }

        /// <summary>文本播放速度倍数：慢 0.6 / 中 1 / 快 1.8。</summary>
        public static float TextSpeedFactor => Data.textSpeed <= 0 ? 0.6f : (Data.textSpeed >= 2 ? 1.8f : 1f);
        public static string TextSpeedName => Data.textSpeed <= 0 ? "慢" : (Data.textSpeed >= 2 ? "快" : "中");

        public static bool AutoPlay
        {
            get => Data.autoPlay;
            set { Data.autoPlay = value; Save(); }
        }

        public static bool AiGiftLines
        {
            get => Data.aiGiftLines;
            set { Data.aiGiftLines = value; Save(); }
        }

        public static int BattleDifficulty
        {
            get => Mathf.Clamp(Data.battleDifficulty, 0, 1);
            set { Data.battleDifficulty = Mathf.Clamp(value, 0, 1); Save(); }
        }

        /// <summary>轻松难度：异兽伤害 ×2/3，落败不散失铜钱且保留一半气血。</summary>
        public static bool IsEasy => BattleDifficulty == 1;
        public static string BattleDifficultyName => IsEasy ? "轻松" : "普通";
        public static float EnemyDamageMul => IsEasy ? 0.67f : 1f;
    }
}
