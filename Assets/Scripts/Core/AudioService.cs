using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 全局音频（D1）：音效与四季晨昏 BGM 全部来自 Resources/Audio 下由 Tools/generate_audio.py 合成的 WAV。
    /// 找不到音频文件时静默跳过，不影响游戏运行。
    /// </summary>
    public static class AudioService
    {
        static float sfxVolume = 0.75f;
        static float bgmVolume = 0.32f;

        public static float SfxVolume
        {
            get => sfxVolume;
            set => sfxVolume = Mathf.Clamp01(value);
        }

        public static float BgmVolume
        {
            get => bgmVolume;
            set
            {
                bgmVolume = Mathf.Clamp01(value);
                if (bgm != null) bgm.volume = bgmVolume;
            }
        }

        static AudioSource[] pool;
        static AudioSource bgm;
        static int cursor;
        static string currentBgm = "";
        static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        static AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (Cache.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            Cache[name] = c;
            return c;
        }

        static bool Ensure()
        {
            if (pool != null && pool.Length > 0 && pool[0] != null) return true;
            var go = new GameObject("AudioService");
            Object.DontDestroyOnLoad(go);
            pool = new AudioSource[6];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = go.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].spatialBlend = 0f;
            }
            bgm = go.AddComponent<AudioSource>();
            bgm.playOnAwake = false;
            bgm.loop = true;
            bgm.spatialBlend = 0f;
            bgm.volume = BgmVolume;
            return true;
        }

        public static void PlaySfx(string name, float volume = 1f)
        {
            if (string.IsNullOrEmpty(name)) return;
            Ensure();
            var clip = Clip(name);
            if (clip == null) return;
            var src = pool[cursor];
            cursor = (cursor + 1) % pool.Length;
            src.PlayOneShot(clip, Mathf.Clamp01(volume) * SfxVolume);
        }

        public static void PlayBgm(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            Ensure();
            if (currentBgm == name && bgm.isPlaying) return;
            currentBgm = name;
            var clip = Clip(name);
            bgm.Stop();
            if (clip == null) { bgm.clip = null; return; }
            bgm.clip = clip;
            bgm.loop = true;
            bgm.volume = BgmVolume;
            bgm.Play();
        }

        static readonly string[] SeasonTrack = { "spring", "summer", "autumn", "winter" };

        /// <summary>按当前季节与时段播放对应 BGM（四季 × 晨昏）。</summary>
        public static void RefreshBgm()
        {
            int season = Mathf.Clamp(SeasonWeatherService.SeasonIndex, 0, 3);
            bool night = TimeService.IsNight;
            PlayBgm("bgm_" + SeasonTrack[season] + (night ? "_night" : "_day"));
        }

        public static void StopBgm()
        {
            if (bgm != null) bgm.Stop();
            currentBgm = "";
        }
    }
}
