using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ElUltimoTurno
{
    [System.Serializable]
    public class SaveData
    {
        public int version = 1;
        public int chapter = 1;                 // las partidas antiguas (sin este campo) se leen como Capítulo 1
        public bool[] objectives = new bool[10];
        public List<string> docs = new List<string>();
        public List<string> items = new List<string>();
        public List<int> counts = new List<int>();
        public List<string> flags = new List<string>();
        public float px, py, pz, yaw;
        public float battery = 85f;
        public bool flashOn;
        public float playTime;
        public int timesDetected;
        public int timesChased;
        public string checkpoint = "";
        public string savedAt = "";
    }

    /// <summary>
    /// Guardado en JSON dentro de Application.persistentDataPath. Un archivo por capítulo:
    /// Capítulo 1: el_ultimo_turno_nivel1.json (el mismo de siempre) · Capítulo 2: el_ultimo_turno_capitulo2.json.
    /// Las llamadas sin número de capítulo se refieren al Capítulo 1 (compatibilidad).
    /// </summary>
    public static class SaveSystem
    {
        public static string FileName(int chapter)
        {
            return chapter <= 1 ? "el_ultimo_turno_nivel1.json" : "el_ultimo_turno_capitulo" + chapter + ".json";
        }

        static string FilePath(int chapter) { return Path.Combine(Application.persistentDataPath, FileName(chapter)); }

        public static bool HasSave() { return HasSave(1); }
        public static bool HasSave(int chapter)
        {
            try { return File.Exists(FilePath(chapter)); } catch { return false; }
        }

        public static void Write(SaveData d)
        {
            try
            {
                d.savedAt = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                File.WriteAllText(FilePath(Mathf.Max(1, d.chapter)), JsonUtility.ToJson(d, true));
            }
            catch (System.Exception e) { Debug.LogWarning("[El Último Turno] No se pudo guardar: " + e.Message); }
        }

        public static SaveData Read() { return Read(1, 10); }
        public static SaveData Read(int chapter, int objectiveCount)
        {
            try
            {
                if (!HasSave(chapter)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath(chapter)));
                if (d == null) return null;
                if (d.objectives == null || d.objectives.Length != objectiveCount)
                {
                    var o = new bool[objectiveCount];
                    if (d.objectives != null) for (int i = 0; i < Mathf.Min(objectiveCount, d.objectives.Length); i++) o[i] = d.objectives[i];
                    d.objectives = o;
                }
                if (d.docs == null) d.docs = new List<string>();
                if (d.items == null) d.items = new List<string>();
                if (d.counts == null) d.counts = new List<int>();
                if (d.flags == null) d.flags = new List<string>();
                d.chapter = chapter;
                return d;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[El Último Turno] Guardado dañado, se ignora: " + e.Message);
                return null;
            }
        }

        public static void Delete() { Delete(1); }
        public static void Delete(int chapter)
        {
            try { if (File.Exists(FilePath(chapter))) File.Delete(FilePath(chapter)); } catch { }
        }

        public static string Info() { return Info(1); }
        public static string Info(int chapter)
        {
            try
            {
                if (!HasSave(chapter)) return "";
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath(chapter)));
                return d == null ? "" : d.savedAt;
            }
            catch { return ""; }
        }

        /// <summary>Fecha de escritura del archivo (para saber qué capítulo se jugó por última vez).</summary>
        public static System.DateTime WrittenAt(int chapter)
        {
            try { return HasSave(chapter) ? File.GetLastWriteTimeUtc(FilePath(chapter)) : System.DateTime.MinValue; }
            catch { return System.DateTime.MinValue; }
        }
    }
}
