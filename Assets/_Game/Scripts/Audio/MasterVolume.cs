using UnityEngine;

namespace BullyingGame.Audio
{
    public static class MasterVolume
    {
        private const string PreferenceKey = "MasterVolume";
        private const float DefaultVolume = 0.8f;

        public static float Value => Mathf.Clamp01(PlayerPrefs.GetFloat(PreferenceKey, DefaultVolume));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedVolume() => AudioListener.volume = Value;

        public static void Set(float value)
        {
            float volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(PreferenceKey, volume);
        }
    }
}
