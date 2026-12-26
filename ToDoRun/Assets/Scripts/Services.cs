using System;
using UnityEngine;

namespace ToDoRun
{
    /// <summary>Звук: эффекты и музыка из стемов (3 слоя на трек).</summary>
    public class AudioManager : MonoBehaviour
    {
        AudioSource[] sfx;
        int sfxNext;
        AudioSource[] music = new AudioSource[3];
        float[] layerTarget = new float[3];
        int currentTrack = -1;
        const float LayerVolume = 0.55f;

        public bool MusicOn { get; set; } = true;
        public bool SfxOn { get; set; } = true;

        void Awake()
        {
            sfx = new AudioSource[10];
            for (int i = 0; i < sfx.Length; i++)
            {
                sfx[i] = gameObject.AddComponent<AudioSource>();
                sfx[i].playOnAwake = false;
            }
            for (int i = 0; i < 3; i++)
            {
                music[i] = gameObject.AddComponent<AudioSource>();
                music[i].playOnAwake = false;
                music[i].loop = true;
                music[i].volume = 0;
            }
        }

        public void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (!SfxOn) return;
            var clip = Art.Clip(name);
            if (clip == null) return;
            var s = sfx[sfxNext];
            sfxNext = (sfxNext + 1) % sfx.Length;
            s.pitch = pitch;
            s.volume = volume;
            s.clip = clip;
            s.Play();
        }

        /// <summary>track: 1 или 2. layers: 0..3 — сколько слоёв звучит.</summary>
        public void PlayTrack(int track, int layers)
        {
            if (track != currentTrack)
            {
                currentTrack = track;
                for (int i = 0; i < 3; i++)
                {
                    music[i].Stop();
                    music[i].clip = Art.Clip($"music{track}_l{i + 1}");
                    music[i].volume = 0;
                }
#if UNITY_WEBGL && !UNITY_EDITOR
                for (int i = 0; i < 3; i++) if (music[i].clip != null) music[i].Play();
#else
                double start = AudioSettings.dspTime + 0.1;
                for (int i = 0; i < 3; i++) if (music[i].clip != null) music[i].PlayScheduled(start);
#endif
            }
            SetLayers(layers);
        }

        public void SetLayers(int layers)
        {
            for (int i = 0; i < 3; i++) layerTarget[i] = i < layers ? LayerVolume : 0f;
        }

        public void StopMusic()
        {
            SetLayers(0);
        }

        void Update()
        {
            float k = Time.unscaledDeltaTime * 1.5f;
            for (int i = 0; i < 3; i++)
            {
                float target = MusicOn ? layerTarget[i] : 0f;
                music[i].volume = Mathf.MoveTowards(music[i].volume, target, k);
            }
        }
    }

    public static class Haptics
    {
        public static bool Enabled = true;

        public static void Vibrate(int ms)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vib = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    vib.Call("vibrate", (long)ms);
                }
            }
            catch (Exception)
            {
                Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        public static bool Supported => Application.isMobilePlatform;
    }

    /// <summary>Задел под рекламу (спека, раздел 2). Сейчас — пустая реализация.</summary>
    public interface IAdsService
    {
        bool RewardedReady { get; }
        void OnRunFinished(int runsPlayed);
        void ShowRewarded(Action<bool> done);
    }

    public class NoAdsService : IAdsService
    {
        public bool RewardedReady => false;
        public void OnRunFinished(int runsPlayed) { }
        public void ShowRewarded(Action<bool> done) { done?.Invoke(false); }
    }

    public static class Ads
    {
        public static IAdsService Service = new NoAdsService();
    }
}
