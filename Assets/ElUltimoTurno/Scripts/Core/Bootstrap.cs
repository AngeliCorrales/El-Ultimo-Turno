using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>
    /// Punto de entrada. Está en la escena EL_ULTIMO_TURNO_Nivel1 (la crea el menú "El Último Turno" del editor).
    /// Al pulsar Play crea el juego completo: cámara, audio, interfaz y el nivel.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class Bootstrap : MonoBehaviour
    {
        [Header("Materiales de referencia (asignados por el configurador)")]
        [Tooltip("Material Lit del pipeline activo. Garantiza que el shader se incluye en las compilaciones.")]
        public Material litTemplate;
        [Tooltip("Material Lit con emisión activada (mantiene la variante de emisión en la build).")]
        public Material emissiveTemplate;
        [Tooltip("Material de partículas para la lluvia.")]
        public Material particleTemplate;

        [Header("El Observador · distancias configurables")]
        [Min(3f)] public float distanciaDeteccion = 13f;
        [Min(5f)] public float distanciaPersecucion = 22f;

        [Header("Capítulo 2 · La Enfermera")]
        [Min(3f)] public float enfermeraDeteccion = 14f;
        [Min(5f)] public float enfermeraPersecucion = 22f;

        [Header("Capítulo inicial")]
        [Tooltip("0 = menú principal. 2 = empezar directamente en el Capítulo 2 (continúa si hay partida guardada).")]
        public int capituloInicial = 0;

        void Awake()
        {
            if (Game.I != null) return;
            MatLib.Configure(litTemplate, particleTemplate);
            var go = new GameObject("EL_ULTIMO_TURNO_Juego");
            var g = go.AddComponent<Game>();
            g.observerDetection = distanciaDeteccion;
            g.observerChase = distanciaPersecucion;
            g.nurseDetection = enfermeraDeteccion;
            g.nurseChase = enfermeraPersecucion;
            g.startChapter = capituloInicial;
            if (g.observer != null)
            {
                g.observer.detectionDistance = distanciaDeteccion;
                g.observer.chaseDistance = distanciaPersecucion;
            }
        }
    }
}
