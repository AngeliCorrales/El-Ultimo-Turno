namespace ElUltimoTurno
{
    /// <summary>Datos que dependen del capítulo en curso (objetivos, número de evidencias, títulos).</summary>
    public static class Chapters
    {
        static int Cur { get { return Game.I != null ? Game.I.chapter : 1; } }

        public static int ObjectiveCount(int chapter)
        {
            return chapter == 2 ? StoryText2.ObjectiveTitles.Length : StoryText.ObjectiveTitles.Length;
        }

        public static string[] Titles { get { return Cur == 2 ? StoryText2.ObjectiveTitles : StoryText.ObjectiveTitles; } }
        public static string[] Hints { get { return Cur == 2 ? StoryText2.ObjectiveHints : StoryText.ObjectiveHints; } }

        public static string Title(int i) { var t = Titles; return i >= 0 && i < t.Length ? t[i] : ""; }
        public static string Hint(int i)
        {
            if (Cur == 2 && Game.I != null && Game.I.Story2 != null)
            {
                var h = Game.I.Story2.DynamicHint(i);
                if (!string.IsNullOrEmpty(h)) return h;
            }
            var t = Hints;
            return i >= 0 && i < t.Length ? t[i] : "";
        }

        public static int EvidenceTotal() { return Cur == 2 ? 6 : 5; }

        public static string ShortName() { return Cur == 2 ? "Capítulo 2" : "Capítulo 1"; }
        public static string FullName() { return Cur == 2 ? StoryText2.Subtitle : StoryText.Subtitle; }
    }
}
