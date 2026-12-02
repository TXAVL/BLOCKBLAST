using System;
using UnityEngine;

namespace BlockBlast.Unity
{
    public sealed class HapticService : IDisposable
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _vibrationEffectClass;
        private bool _initialized;
#endif

        public HapticService()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity != null)
                    {
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                        _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                        _initialized = _vibrator != null && _vibrationEffectClass != null;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[BlockBlast] HapticService init skipped: " + ex.Message);
                _initialized = false;
            }
#endif
        }

        public void LightTap()
        {
            Vibrate(14, 70);
        }

        public void PlaceTick()
        {
            Vibrate(22, 125);
        }

        public void LineClearPunch(int intensityLevel)
        {
            int level = Mathf.Clamp(intensityLevel, 1, 5);
            long ms = 30 + level * 10;
            int amp = Mathf.Min(255, 160 + level * 20);
            Vibrate(ms, amp);
        }

        public void VictoryPulse()
        {
            Vibrate(75, 240);
        }

        public void GameOverThud()
        {
            Vibrate(110, 180);
        }

        private void Vibrate(long milliseconds, int amplitude)
        {
            if (!SettingsService.HapticsEnabled)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!_initialized)
            {
                return;
            }

            try
            {
                // API 26+ VibrationEffect.createOneShot
                using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>(
                    "createOneShot", milliseconds, Mathf.Clamp(amplitude, 1, 255)))
                {
                    _vibrator.Call("vibrate", effect);
                }
            }
            catch (Exception)
            {
                // Fallback safely ignored on devices without vibrator hardware
            }
#endif
        }

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _vibrator?.Dispose();
            _vibrationEffectClass?.Dispose();
            _vibrator = null;
            _vibrationEffectClass = null;
            _initialized = false;
#endif
        }
    }
}
