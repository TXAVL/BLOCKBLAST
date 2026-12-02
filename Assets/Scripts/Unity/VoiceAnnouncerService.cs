using System;
using UnityEngine;

namespace BlockBlast.Unity
{
    public sealed class VoiceAnnouncerService : IDisposable
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _tts;
        private bool _ready;

        private sealed class InitListener : AndroidJavaProxy
        {
            private readonly Action<int> _onInit;

            public InitListener(Action<int> onInit) : base("android.speech.tts.TextToSpeech$OnInitListener")
            {
                _onInit = onInit;
            }

            public void onInit(int status)
            {
                _onInit?.Invoke(status);
            }
        }
#endif

        public VoiceAnnouncerService()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    if (activity != null)
                    {
                        var listener = new InitListener(status =>
                        {
                            if (status == 0) // TextToSpeech.SUCCESS
                            {
                                _ready = true;
                                ConfigureEnglishVoice();
                            }
                        });
                        _tts = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, listener);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[BlockBlast] VoiceAnnouncer init skipped: " + ex.Message);
            }
#endif
        }

        public void Speak(string phrase, float pitch = 1.08f, float rate = 1.05f)
        {
            if (!SettingsService.VoiceEnabled || string.IsNullOrWhiteSpace(phrase))
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!_ready || _tts == null)
            {
                return;
            }

            try
            {
                _tts.Call<int>("setPitch", pitch);
                _tts.Call<int>("setSpeechRate", rate);
                // QUEUE_FLUSH = 0
                _tts.Call<int>("speak", phrase, 0, null, "bb_callout");
            }
            catch (Exception)
            {
                // Ignore transient TTS engine errors
            }
#else
            Debug.Log("[VoiceAnnouncer] " + phrase);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void ConfigureEnglishVoice()
        {
            try
            {
                using (var localeClass = new AndroidJavaClass("java.util.Locale"))
                using (var usLocale = localeClass.GetStatic<AndroidJavaObject>("US"))
                {
                    _tts?.Call<int>("setLanguage", usLocale);
                }
            }
            catch (Exception)
            {
                // Use device default locale if US locale unavailable
            }
        }
#endif

        public void Dispose()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_tts != null)
            {
                try
                {
                    _tts.Call<int>("stop");
                    _tts.Call("shutdown");
                }
                catch (Exception)
                {
                }
                _tts.Dispose();
                _tts = null;
            }
            _ready = false;
#endif
        }
    }
}
