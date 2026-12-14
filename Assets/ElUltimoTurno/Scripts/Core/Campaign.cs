using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ElUltimoTurno
{
    [System.Serializable]
    public class CampaignData
    {
        public int version = 1;
        public bool chapter1Completed;
        public List<string> chapter1Docs = new List<string>();
        public float chapter1Time;
        public int chapter1Detected;
        public bool chapter2Completed;
        public float chapter2BestTime;
        public int chapter2BestEvidence;
    }

    /// <summary>
    /// Progreso de la campaña (independiente de las partidas de cada capítulo).
    /// Conserva las evidencias del Capítulo 1 para mostrarlas en el diario del Capítulo 2.
    /// Archivo: Application.persistentDataPath/el_ultimo_turno_campana.json
    /// </summary>
    public static class Campaign
    {
        static string FilePath { get { return Path.Combine(Application.persistentDataPath, "el_ultimo_turno_campana.json"); } }

        public static CampaignData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var d = JsonUtility.FromJson<CampaignData>(File.ReadAllText(FilePath));
                    if (d != null)
                    {
                        if (d.chapter1Docs == null) d.chapter1Docs = new List<string>();
                        return d;
                    }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[El Último Turno] Progreso de campaña dañado, se ignora: " + e.Message); }
            return new CampaignData();
        }

        static void Save(CampaignData d)
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(d, true)); }
            catch (System.Exception e) { Debug.LogWarning("[El Último Turno] No se pudo guardar la campaña: " + e.Message); }
        }

        static void Merge(List<string> into, IEnumerable<string> docs)
        {
            if (docs == null) return;
            foreach (var id in docs)
                if (!string.IsNullOrEmpty(id) && !into.Contains(id) && StoryText.Docs.ContainsKey(id)) into.Add(id);
        }

        /// <summary>Se llama en cada guardado del Capítulo 1: las evidencias encontradas nunca se pierden.</summary>
        public static void RememberChapter1Docs(IEnumerable<string> docs)
        {
            var d = Load();
            int before = d.chapter1Docs.Count;
            Merge(d.chapter1Docs, docs);
            if (d.chapter1Docs.Count != before) Save(d);
        }

        public static void CompleteChapter1(IEnumerable<string> docs, float time, int detected)
        {
            var d = Load();
            d.chapter1Completed = true;
            Merge(d.chapter1Docs, docs);
            d.chapter1Time = time;
            d.chapter1Detected = detected;
            Save(d);
        }

        public static void CompleteChapter2(float time, int evidence)
        {
            var d = Load();
            d.chapter2Completed = true;
            if (d.chapter2BestTime <= 0f || time < d.chapter2BestTime) d.chapter2BestTime = time;
            d.chapter2BestEvidence = Mathf.Max(d.chapter2BestEvidence, evidence);
            Save(d);
        }

        /// <summary>
        /// Evidencias del Capítulo 1 que se trasladan al Capítulo 2: las del progreso de campaña
        /// y, si existe, las de la partida guardada del Capítulo 1.
        /// </summary>
        public static List<string> Chapter1Evidence()
        {
            var d = Load();
            var list = new List<string>(d.chapter1Docs);
            var s = SaveSystem.Read(1, Chapters.ObjectiveCount(1));
            if (s != null) Merge(list, s.docs);
            return list;
        }

        public static void Delete()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); } catch { }
        }
    }
}
