using System;
using MonsterRush.Application;
using UnityEngine;

namespace MonsterRush.Infrastructure
{
    /// <summary>Short vibrations on Android (GAME_DESIGN.md §6). Silently does nothing elsewhere.</summary>
    public sealed class HapticsService
    {
        private readonly GameSettings _settings;

#if UNITY_ANDROID && !UNITY_EDITOR
        private readonly AndroidJavaObject _vibrator;
        private readonly int _sdk;
#endif

        public HapticsService(GameSettings settings)
        {
            _settings = settings;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                _sdk = new AndroidJavaClass("android.os.Build$VERSION").GetStatic<int>("SDK_INT");
                _vibrator = UnityEngine.Android.AndroidApplication.currentContext.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Haptics] Vibrator unavailable: {exception.Message}");
            }
#endif
        }

        public void Play(HapticStrength strength)
        {
            if (!_settings.VibrationEnabled)
            {
                return;
            }

            long milliseconds;
            int amplitude;
            switch (strength)
            {
                case HapticStrength.Light:
                    milliseconds = 12;
                    amplitude = 60;
                    break;
                case HapticStrength.Medium:
                    milliseconds = 30;
                    amplitude = 150;
                    break;
                default:
                    milliseconds = 70;
                    amplitude = 255;
                    break;
            }

            Vibrate(milliseconds, amplitude);
        }

        private void Vibrate(long milliseconds, int amplitude)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (_vibrator == null)
                {
                    // Also makes Unity add the VIBRATE permission to the manifest.
                    Handheld.Vibrate();
                    return;
                }

                if (_sdk >= 26)
                {
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (AndroidJavaObject effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                    {
                        _vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    _vibrator.Call("vibrate", milliseconds);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Haptics] Vibrate failed: {exception.Message}");
            }
#endif
        }
    }
}
