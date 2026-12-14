using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>Opciones del jugador, persistidas en PlayerPrefs.</summary>
    public static class Settings
    {
        public static float Master = 0.9f;
        public static float Music = 0.65f;
        public static float Sfx = 0.9f;
        public static float Sensitivity = 2f;
        public static bool InvertY = false;

        public static void Load()
        {
            Master = PlayerPrefs.GetFloat("eut_master", 0.9f);
            Music = PlayerPrefs.GetFloat("eut_music", 0.65f);
            Sfx = PlayerPrefs.GetFloat("eut_sfx", 0.9f);
            Sensitivity = PlayerPrefs.GetFloat("eut_sens", 2f);
            InvertY = PlayerPrefs.GetInt("eut_invy", 0) == 1;
            Apply();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("eut_master", Master);
            PlayerPrefs.SetFloat("eut_music", Music);
            PlayerPrefs.SetFloat("eut_sfx", Sfx);
            PlayerPrefs.SetFloat("eut_sens", Sensitivity);
            PlayerPrefs.SetInt("eut_invy", InvertY ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }

        public static void ResetDefaults()
        {
            Master = 0.9f; Music = 0.65f; Sfx = 0.9f; Sensitivity = 2f; InvertY = false;
            Save();
        }

        public static void Apply()
        {
            AudioListener.volume = Mathf.Clamp01(Master);
        }
    }
}
