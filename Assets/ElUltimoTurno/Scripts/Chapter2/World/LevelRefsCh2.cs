using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    /// <summary>Referencias a todo lo construido por LevelBuilderCh2 (Pabellón C).</summary>
    public class LevelRefsCh2 : LevelRefs
    {
        public NurseAI nurse;
        public Patient017 p017;

        public Door doorEntrance, doorGate, doorIso, doorCellA, doorCellB, doorCell017, doorObs, doorCtrl, doorRestricted, doorFinal, doorSecret, doorPB;
        public OrderLockCabinet cabinet;
        public ElectricPanel panel;
        public PasswordTerminal terminal;
        public SurveillanceSystem cams;

        public readonly List<DoorBolt> bolts = new List<DoorBolt>();
        public readonly List<LightSwitch> switches = new List<LightSwitch>();
        /// <summary>Mensajes en las paredes que aparecen durante la partida (el 017 deja mensajes).</summary>
        public readonly Dictionary<string, GameObject> messages = new Dictionary<string, GameObject>();
        /// <summary>Luces que solo funcionan con la energía restablecida.</summary>
        public readonly List<LightFlicker> powerLights = new List<LightFlicker>();
        /// <summary>Luces rojas de emergencia.</summary>
        public readonly List<LightFlicker> emergencyLights = new List<LightFlicker>();
        /// <summary>Luces de alarma de la zona restringida (se encienden en el final).</summary>
        public readonly List<LightFlicker> alarmLights = new List<LightFlicker>();
        public readonly List<Renderer> powerScreens = new List<Renderer>();

        public MovingProp bed02, chair04;
        public GameObject room04Before, room04After;
        public GameObject frag2, tape017b;
        public Transform speaker;
        public LightFlicker entranceLamp;
        public Transform cellBed017;
        public readonly List<Vector3> roomCenters = new List<Vector3>();
        public readonly List<AudioSource> ambience = new List<AudioSource>();
        public AudioSource alarm, vent;
    }
}
