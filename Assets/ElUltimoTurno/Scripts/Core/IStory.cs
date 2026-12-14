namespace ElUltimoTurno
{
    /// <summary>
    /// Flujo narrativo de un capítulo: objetivos, eventos guionizados y reacciones a lo que hace el jugador.
    /// Capítulo 1: StoryFlow · Capítulo 2: StoryFlowCh2.
    /// </summary>
    public interface IStory
    {
        bool EncounterActive { get; }
        float EncounterRemaining { get; }
        string EncounterLabel { get; }

        void Reset();
        void NewGame();
        void ApplyLoaded();
        void Tick(float dt);
        void OnZoneEnter(string zone);
        void OnPicked(string itemId);
        void OnDocRead(string docId);
        void OnPuzzleSolved(string id);
        void OnPuzzleFailed(string id);
        void OnDoorUnlocked(string id);
        void OnPhoneAnswered();
        void OnExitUnlocked();
    }
}
