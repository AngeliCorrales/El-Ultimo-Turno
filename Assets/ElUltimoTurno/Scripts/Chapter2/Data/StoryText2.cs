using System.Collections.Generic;

namespace ElUltimoTurno
{
    /// <summary>Todo el texto narrativo del Capítulo 2: LOS PACIENTES.</summary>
    public static class StoryText2
    {
        public const string Title = "EL ÚLTIMO TURNO";
        public const string Subtitle = "CAPÍTULO 2: LOS PACIENTES";
        public const string ChapterCard = "CAPÍTULO 2 – LOS PACIENTES";
        public const string EndingQuote = "«Los pacientes nunca abandonaron el sanatorio».";
        public const string FinalVoice = "Ahora ya sabes dónde están.";

        // ---- soluciones de los acertijos
        /// <summary>Puzle 1: habitaciones en el orden del dibujo (pacientes 016, 008, 011, 013).</summary>
        public static readonly int[] RoundOrder = { 5, 2, 1, 4 };
        /// <summary>Caja del archivo: horas de vigilia del sujeto 017.</summary>
        public const string BoxCode = "096";
        /// <summary>Puzle 3: contraseña de la zona restringida (fragmentos I + II + III).</summary>
        public const string Password = "VIGILIA";
        public static readonly string[] PasswordParts = { "VI", "GI", "LIA" };

        // ---- pacientes del pabellón (habitación -> paciente)
        public static readonly string[] RoomPatient = { "", "011", "008", "004", "013", "016" };
        public static readonly string[] RoomPatientName = { "", "Elena Vidal", "Tomás Aranda", "Lucía Ferrer", "Martín Ochoa", "Inés Castaño" };

        // ---- grabación final del Capítulo 1 (introducción) ·  audio "tape_intro", 14 s
        public static readonly TimedLine[] IntroTape =
        {
            new TimedLine(0.2f, 1.8f, "", "[Grabación sin fecha — encontrada en el vestíbulo de salida]", false),
            new TimedLine(2.0f, 5.0f, "Voz", "El paciente 017 no fue el primero.", true),
            new TimedLine(5.3f, 9.4f, "Voz", "Todos los pacientes del pabellón participaron en el experimento.", true),
            new TimedLine(9.7f, 13.4f, "Voz", "Si estás escuchando esto, no abras las habitaciones.", true),
        };

        // ---- altavoz de la puerta del pabellón (introducción) · audio "pa_voice", 9 s
        public static readonly TimedLine[] Speaker =
        {
            new TimedLine(0.1f, 1.4f, "", "[El altavoz chisporrotea]", false),
            new TimedLine(1.6f, 4.6f, "Altavoz", "Atención. Pabellón C. Cierre de habitaciones a las doce.", true),
            new TimedLine(4.9f, 8.6f, "Altavoz", "Ningún paciente debe salir de su cama durante la ronda.", true),
        };

        // ---- EVIDENCIA 3: grabación de la enfermería · audio "tape_nurse", 30 s
        public static readonly TimedLine[] NurseTape =
        {
            new TimedLine(0.3f, 2.8f, "", "[Grabación — Enfermería, Pabellón C. 2 de noviembre de 2001, 03:10]", false),
            new TimedLine(3.0f, 5.6f, "Dr. Valdivia", "¿Cuántas horas lleva despierto el 017?", true),
            new TimedLine(5.9f, 9.2f, "Enfermera", "Noventa y seis. Los demás no pasan de cuarenta.", true),
            new TimedLine(9.5f, 13.6f, "Dr. Valdivia", "Entonces seguimos. El experimento no se detiene por unas pesadillas.", true),
            new TimedLine(13.9f, 18.8f, "Enfermera", "Doctor... los pacientes dicen que me ven de noche junto a sus camas.", true),
            new TimedLine(19.0f, 21.6f, "Enfermera", "Y yo esas noches no estaba de turno.", true),
            new TimedLine(21.9f, 24.6f, "Dr. Valdivia", "Haga la ronda. En el orden de siempre.", true),
            new TimedLine(24.8f, 26.2f, "", "[Se abre una puerta. Silencio]", false),
            new TimedLine(26.4f, 28.2f, "Enfermera", "¿Quién está ahí...?", true),
            new TimedLine(28.4f, 29.8f, "", "[Fin de la grabación]", false),
        };

        // ---- grabación del sujeto 017 (sala de observación) · audio "tape_017a", 24 s
        public static readonly TimedLine[] Tape017A =
        {
            new TimedLine(0.3f, 2.4f, "", "[Cinta: «SUJETO 017 — SESIÓN 9». Sala de observación]", false),
            new TimedLine(2.6f, 5.4f, "Sujeto 017", "No voy a hablar en voz alta. Ella escucha.", true),
            new TimedLine(5.8f, 9.6f, "Sujeto 017", "Cada noche hace la ronda. Siempre en el mismo orden.", true),
            new TimedLine(10.0f, 13.8f, "Sujeto 017", "Si te escondes, no enciendas la luz. La luz la llama.", true),
            new TimedLine(14.2f, 18.4f, "Sujeto 017", "Pero a veces... si la miras con la luz cuando aparece, se va.", true),
            new TimedLine(18.8f, 21.8f, "Sujeto 017", "No sé qué es. Sé que no es una enfermera.", true),
            new TimedLine(22.0f, 23.6f, "", "[Fin de la cinta]", false),
        };

        // ---- grabación que deja el sujeto 017 tras el suceso del aislamiento · audio "tape_017b", 20 s
        public static readonly TimedLine[] Tape017B =
        {
            new TimedLine(0.3f, 2.2f, "", "[Cinta sin etiqueta. Alguien la dejó sobre la cama]", false),
            new TimedLine(2.4f, 5.6f, "Sujeto 017", "Te he dejado lo que guardaba. La segunda parte.", true),
            new TimedLine(5.9f, 9.8f, "Sujeto 017", "La palabra es lo que nos obligaron a mantener. Noche tras noche.", true),
            new TimedLine(10.2f, 14.6f, "Sujeto 017", "La primera está en la caja del archivo. La tercera, donde se controla todo.", true),
            new TimedLine(15.0f, 18.4f, "Sujeto 017", "Y no te quedes quieto cuando ella cante.", true),
            new TimedLine(18.6f, 19.8f, "", "[Fin de la cinta]", false),
        };

        // ---- aviso por megafonía al restablecer la energía · audio "pa_power", 7 s
        public static readonly TimedLine[] PowerPA =
        {
            new TimedLine(0.1f, 1.2f, "", "[Megafonía]", false),
            new TimedLine(1.3f, 4.2f, "Megafonía", "Suministro restablecido. Cierres de aislamiento liberados.", true),
            new TimedLine(4.5f, 6.8f, "Megafonía", "Comienza la ronda de noche.", true),
        };

        public static readonly Dictionary<string, DocData> Docs = new Dictionary<string, DocData>
        {
            // ================================================================ EVIDENCIAS OBLIGATORIAS
            { "c2_ev_lista", new DocData("c2_ev_lista", "Lista de pacientes", "Pasillo de ingreso", DocType.Paper, 1,
                "SANATORIO SANTA AMALIA — PABELLÓN C (PACIENTES)\nRelación de pacientes a 01/11/2001\n\n" +
                "Hab. 01 · Paciente 011 · Elena Vidal ............ DESAPARECIDA\n" +
                "Hab. 02 · Paciente 008 · Tomás Aranda ........... DESAPARECIDO\n" +
                "Hab. 03 · Paciente 004 · Lucía Ferrer (11 años) . DESAPARECIDA\n" +
                "Hab. 04 · Paciente 013 · Martín Ochoa ........... DESAPARECIDO\n" +
                "Hab. 05 · Paciente 016 · Inés Castaño ........... DESAPARECIDA\n" +
                "Aislamiento · Paciente 017 · identidad reservada\n\n" +
                "Alguien tachó la palabra «DESAPARECIDO» en todas las filas y escribió encima, a lápiz: «trasladado».\n\n" +
                "Nota grapada: «La llave del pabellón está en el cajón del mostrador de admisión. Cerrad la reja al salir».",
                "Cinco pacientes desaparecidos (habitaciones 01 a 05) y el 017 en aislamiento. Pacientes por habitación: 01→011, 02→008, 03→004, 04→013, 05→016.") },

            { "c2_ev_dibujo", new DocData("c2_ev_dibujo", "Dibujo infantil", "Habitación 03", DocType.Drawing, 2,
                "Un dibujo con ceras, hecho por la paciente 004, Lucía, de 11 años.\n\n" +
                "Una figura alta vestida de blanco, con cofia, está de pie junto a cuatro camas puestas en fila. " +
                "Encima de cada cama hay un número de paciente, de izquierda a derecha:\n\n" +
                "        016   ·   008   ·   011   ·   013\n\n" +
                "La figura señala la primera. Debajo, con letra infantil: «LA SEÑORA DE BLANCO SE LOS LLEVÓ ASÍ, UNO DETRÁS DE OTRO».\n\n" +
                "En la esquina, un número enorme repasado muchas veces: «4».",
                "La «señora de blanco» se llevó a cuatro pacientes en este orden: 016, 008, 011, 013 (números de paciente, no de habitación).") { drawing = 0 } },

            { "c2_ev_grabacion", new DocData("c2_ev_grabacion", "Grabación de la enfermera", "Enfermería", DocType.Audio, 3,
                "Grabadora de la supervisora R. Valcárcel. Cinta del 02/11/2001, 03:10.\n\n" +
                "TRANSCRIPCIÓN:\n" +
                "Dr. Valdivia: «¿Cuántas horas lleva despierto el 017?»\n" +
                "Enfermera: «Noventa y seis. Los demás no pasan de cuarenta.»\n" +
                "Dr. Valdivia: «Entonces seguimos. El experimento no se detiene por unas pesadillas.»\n" +
                "Enfermera: «Doctor... los pacientes dicen que me ven de noche junto a sus camas. Y yo esas noches no estaba de turno.»\n" +
                "Dr. Valdivia: «Haga la ronda. En el orden de siempre.»\n" +
                "[Se abre una puerta]\n" +
                "Enfermera: «¿Quién está ahí...?»",
                "El Dr. Valdivia dirigía un «experimento» con los pacientes. Algo con forma de enfermera los visitaba de noche.")
                { clip = "tape_nurse", tape = NurseTape } },

            { "c2_ev_exp017", new DocData("c2_ev_exp017", "Expediente del paciente 017", "Sala de aislamiento", DocType.Paper, 4,
                "EXPEDIENTE CLÍNICO Nº 742 — ANEXO DEL PABELLÓN C\n" +
                "Sujeto: 017 (identidad reservada)\n\n" +
                "ANTECEDENTES: Antes de su ingreso, y antes de cualquier tratamiento, el sujeto ya oía voces. " +
                "Afirma que «dicen su nombre desde el final del pasillo» y que lo hacen «con la voz de alguien que conoce».\n\n" +
                "VIGILIA: Récord de la Fase 1: 096 horas consecutivas sin dormir. Ningún otro sujeto superó las 40.\n\n" +
                "CONDUCTA: Se niega a hablar en voz alta. Se comunica con el personal mediante grabaciones. " +
                "Repite: «la de blanco no es enfermera».\n\n" +
                "10/11/2001: Traslado a aislamiento por orden del Dr. Valdivia. Puerta reforzada. Sin luz después de medianoche.",
                "El 017 oía voces antes del experimento. Récord de vigilia: 096 horas. Se comunica con grabaciones.") },

            { "c2_ev_observacion", new DocData("c2_ev_observacion", "Informe de observación", "Sala de observación", DocType.Paper, 5,
                "INFORME DE OBSERVACIÓN NOCTURNA — PABELLÓN C\nTurno 00:00 – 06:00 · Cámaras 1 a 4 grabando\n\n" +
                "Los sujetos 004, 008, 011, 013 y 016 permanecen vigilados toda la noche desde esta sala a través de los cristales y de las cámaras. " +
                "Queda prohibido apagar la luz de las habitaciones.\n\n" +
                "Cada 40 minutos la enfermera de guardia despierta a los sujetos que se duermen. Registrar la hora en la hoja de ronda.\n\n" +
                "03:12 — Cámara 3: figura junto a la cama de la habitación 03. La enfermera de guardia está en esta sala conmigo.\n" +
                "03:13 — La figura mira a la cámara.\n\n" +
                "Nota para el turno de mañana: los registros originales de la Fase 1 están en la caja del archivo. " +
                "La combinación son las horas de vigilia que alcanzó el sujeto 017 (tres cifras).",
                "Los pacientes eran vigilados de noche sin dormir. La caja del archivo se abre con las horas de vigilia del 017 (3 cifras).") },

            { "c2_ev_experimento", new DocData("c2_ev_experimento", "Informe del experimento", "Zona restringida", DocType.Paper, 6,
                "PROYECTO VIGILIA — INFORME FINAL DE LA PRIMERA FASE\nCLASIFICADO · Solo dirección médica\n\n" +
                "Entre septiembre y noviembre de 2001, el Sanatorio Santa Amalia sometió a los pacientes del Pabellón C a pruebas clandestinas " +
                "de privación de sueño, combinadas con dosis crecientes de Somnalina, sin conocimiento de sus familias.\n\n" +
                "Objetivo: comprobar qué «percibe» un paciente después de 72 horas sin dormir.\n\n" +
                "Todos los sujetos describieron la misma presencia: una mujer vestida de enfermera que los visita durante la ronda.\n\n" +
                "RESULTADO:\n«El sujeto 017 fue el único que sobrevivió a la primera fase. Los demás pacientes fueron trasladados al nivel inferior».\n\n" +
                "Segunda fase: aprobada.\n\nFirmado: Dr. E. Valdivia · Supervisora R. Valcárcel",
                "El 017 fue el único superviviente de la primera fase. Los demás pacientes fueron trasladados al nivel inferior.") },

            // ================================================================ FRAGMENTOS DE LA CONTRASEÑA (PUZLE 3)
            { "c2_clave1", new DocData("c2_clave1", "Hoja de claves (I)", "Archivo clínico (caja cerrada)", DocType.Paper, 0,
                "ACCESO RESTRINGIDO — FRAGMENTO I DE III\n\n" +
                "             « V I »\n\n" +
                "Por seguridad, la contraseña del acceso restringido se ha dividido en tres fragmentos numerados. " +
                "Cada responsable guarda uno. La contraseña completa se forma uniendo los fragmentos en orden: I, II y III.",
                "Fragmento I de la contraseña: «VI».") },

            { "c2_clave2", new DocData("c2_clave2", "Hoja de claves (II)", "Sala de aislamiento (la dejó el 017)", DocType.Paper, 0,
                "ACCESO RESTRINGIDO — FRAGMENTO II DE III\n\n" +
                "             « G I »\n\n" +
                "La hoja está arrugada y húmeda. En el reverso, con lápiz y letra temblorosa: «Para quien venga después. No respondas a tu nombre».",
                "Fragmento II de la contraseña: «GI».") },

            { "c2_clave3", new DocData("c2_clave3", "Hoja de claves (III)", "Sala de control", DocType.Paper, 0,
                "ACCESO RESTRINGIDO — FRAGMENTO III DE III\n\n" +
                "             « L I A »\n\n" +
                "Sello de la dirección médica. Una nota a bolígrafo: «Introducir en el terminal de la puerta norte de la sala de control».",
                "Fragmento III de la contraseña: «LIA».") },

            // ================================================================ GRABACIONES DEL 017
            { "c2_cinta017a", new DocData("c2_cinta017a", "Cinta: sujeto 017 (sesión 9)", "Sala de observación", DocType.Audio, 0,
                "Cinta etiquetada «SUJETO 017 — SESIÓN 9».\n\n" +
                "«No voy a hablar en voz alta. Ella escucha. Cada noche hace la ronda. Siempre en el mismo orden. " +
                "Si te escondes, no enciendas la luz. La luz la llama. Pero a veces... si la miras con la luz cuando aparece, se va. " +
                "No sé qué es. Sé que no es una enfermera.»",
                "Escondido, apaga la linterna. En algunas apariciones, iluminarla la hace desaparecer.")
                { clip = "tape_017a", tape = Tape017A } },

            { "c2_cinta017b", new DocData("c2_cinta017b", "Cinta sin etiqueta", "Sala de aislamiento", DocType.Audio, 0,
                "Una cinta sin etiqueta que apareció sobre la cama del 017.\n\n" +
                "«Te he dejado lo que guardaba. La segunda parte. La palabra es lo que nos obligaron a mantener. Noche tras noche. " +
                "La primera está en la caja del archivo. La tercera, donde se controla todo. Y no te quedes quieto cuando ella cante.»",
                "La contraseña es «lo que les obligaron a mantener noche tras noche». Fragmento I: caja del archivo. Fragmento III: sala de control.")
                { clip = "tape_017b", tape = Tape017B } },

            // ================================================================ DOCUMENTOS DE AMBIENTACIÓN Y PISTAS
            { "c2_doc_exp01", new DocData("c2_doc_exp01", "Ficha de la habitación 01", "Habitación 01", DocType.Paper, 0,
                "Paciente 011 · Elena Vidal · 34 años\nHabitación 01\n\nHoras sin dormir: 38.\n\n" +
                "Observaciones: «Pide que no apaguen la luz. Dice que la enfermera nueva canta una nana muy bajito antes de entrar».", "") },
            { "c2_doc_exp02", new DocData("c2_doc_exp02", "Ficha de la habitación 02", "Habitación 02", DocType.Paper, 0,
                "Paciente 008 · Tomás Aranda · 52 años\nHabitación 02\n\nHoras sin dormir: 31.\n\n" +
                "Observaciones: «Ha cubierto el espejo con la sábana. Dice que en el reflejo hay alguien más en la habitación».", "") },
            { "c2_doc_exp03", new DocData("c2_doc_exp03", "Ficha de la habitación 03", "Habitación 03", DocType.Paper, 0,
                "Paciente 004 · Lucía Ferrer · 11 años\nHabitación 03\n\nHoras sin dormir: 27.\n\n" +
                "Observaciones: «Dibuja sin parar. Se esconde debajo de la cama durante la ronda. Dice que allí la «señora de blanco» no mira».", "") },
            { "c2_doc_exp04", new DocData("c2_doc_exp04", "Ficha de la habitación 04", "Habitación 04", DocType.Paper, 0,
                "Paciente 013 · Martín Ochoa · 47 años\nHabitación 04\n\nHoras sin dormir: 40.\n\n" +
                "Observaciones: «Cuenta las noches con rayas en la pared. Ha dejado de contar».", "") },
            { "c2_doc_exp05", new DocData("c2_doc_exp05", "Ficha de la habitación 05", "Habitación 05", DocType.Paper, 0,
                "Paciente 016 · Inés Castaño · 29 años\nHabitación 05\n\nHoras sin dormir: 36.\n\n" +
                "Observaciones: «Habla con alguien por las noches. Cuando entramos, la habitación está vacía salvo ella. Pide a gritos que no la llamen por su nombre».", "") },
            { "c2_doc_mantenimiento", new DocData("c2_doc_mantenimiento", "Parte de mantenimiento", "Sala de observación", DocType.Paper, 0,
                "PARTE DE MANTENIMIENTO — 12/11/2001\n\n" +
                "Corte general en el Pabellón C. El panel eléctrico de la sala de control está sin fusibles (los quemó la sobrecarga de la ventilación).\n\n" +
                "Hay fusibles de repuesto en el cajón de esta sala y en la taquilla de la lavandería.\n\n" +
                "Para el arranque, seguid el protocolo pegado en el propio panel. NO activéis la ventilación: está averiada y vuelve a quemarlo todo.",
                "Hacen falta 2 fusibles: uno en el cajón de la sala de observación y otro en la taquilla de la lavandería.") },
            { "c2_doc_protocolo", new DocData("c2_doc_protocolo", "Protocolo de arranque", "Sala de control (panel eléctrico)", DocType.Paper, 0,
                "PROTOCOLO DE ARRANQUE TRAS UN CORTE\n\n" +
                "0. Colocar los dos fusibles.\n" +
                "1. La VENTILACIÓN está averiada: déjala APAGADA o el sistema se sobrecargará.\n" +
                "2. Las CÁMARAS necesitan ILUMINACIÓN: actívalas después de la iluminación.\n" +
                "3. Las PUERTAS no se activan sin CÁMARAS (protocolo de seguridad).\n" +
                "4. El interruptor PRINCIPAL, siempre el último.\n\n" +
                "Si el sistema se sobrecarga, los interruptores vuelven a su posición inicial.",
                "Orden: ILUMINACIÓN → CÁMARAS → PUERTAS → PRINCIPAL. La ventilación, apagada.") },
            { "c2_doc_admision", new DocData("c2_doc_admision", "Hoja de admisión", "Pasillo de ingreso", DocType.Paper, 0,
                "ADMISIÓN — PABELLÓN C\n\nVisitas suspendidas hasta nuevo aviso por orden de la dirección médica.\n\n" +
                "Los pacientes de este pabellón no reciben correo ni llamadas. Las familias han sido informadas de que «están en tratamiento».\n\n" +
                "A bolígrafo rojo: «¿Por qué las camas siguen calientes si ya no queda nadie?»", "") },
            { "c2_doc_memo", new DocData("c2_doc_memo", "Memorándum de seguridad", "Archivo clínico", DocType.Paper, 0,
                "MEMORÁNDUM INTERNO — Dirección médica\n\n" +
                "A partir de hoy, la puerta de la zona restringida (sala de control, puerta norte) solo se abre con contraseña.\n\n" +
                "La contraseña se ha dividido en tres fragmentos numerados (I, II y III). La supervisora guarda el primero en la caja del archivo, " +
                "el responsable de aislamiento el segundo y el tercero queda en la sala de control.\n\n" +
                "La palabra elegida es el nombre del proyecto.",
                "La contraseña se forma uniendo los fragmentos I + II + III, y es el nombre del proyecto.") },
            { "c2_doc_lavanderia", new DocData("c2_doc_lavanderia", "Nota de la lavandería", "Lavandería", DocType.Paper, 0,
                "Lavandería — turno de noche\n\nHay un uniforme que vuelve todas las mañanas al cesto, mojado, aunque nadie lo haya usado. " +
                "Lleva el nombre bordado: «R. Valcárcel». La supervisora lleva tres semanas de baja.\n\nHe guardado un fusible de repuesto en la taquilla 2.", "") },
            { "c2_doc_marcas", new DocData("c2_doc_marcas", "Marcas en la pared", "Sala de aislamiento", DocType.Drawing, 0,
                "Cientos de rayas agrupadas de cinco en cinco cubren la pared de la celda. Un calendario hecho a uñas.\n\n" +
                "Al final, una frase repetida hasta el techo: «SI DUERMES, TE CUENTA. SI TE CUENTA, TE LLEVA».", "") { drawing = 2 } },
        };

        public static DocData Get(string id)
        {
            DocData d;
            return id != null && Docs.TryGetValue(id, out d) ? d : null;
        }

        public static readonly string[] ObjectiveTitles =
        {
            "Entrar al pabellón de pacientes",
            "Encontrar la lista de pacientes",
            "Investigar las habitaciones",
            "Descubrir el dibujo infantil",
            "Encontrar la grabación de enfermería",
            "Investigar la sala de observación",
            "Recuperar la energía",
            "Descubrir el secreto del paciente 017",
            "Escapar de La Enfermera",
            "Conseguir la contraseña del archivo",
            "Entrar en la zona restringida",
            "Encontrar el informe del experimento",
            "Sobrevivir y completar el capítulo",
        };

        public static readonly string[] ObjectiveHints =
        {
            "Cruza la puerta metálica del Pabellón C.",
            "Hay una carpeta con la relación de pacientes en el pasillo de ingreso.",
            "Las habitaciones 01 a 05 están al otro lado de la reja. Necesitas la llave del pabellón (mostrador de admisión).",
            "Uno de los pacientes era una niña. Su habitación es la 03.",
            "El armario de la enfermería (al oeste) se abre con el orden de la ronda: habitaciones, no pacientes.",
            "La sala de observación está al norte, tras la galería. Necesitas una tarjeta de acceso.",
            "Coloca 2 fusibles en el panel de la sala de control y sigue el protocolo de arranque.",
            "Con la energía, el aislamiento (al este del pasillo principal) se abre. Busca la celda del 017.",
            "Rompe su línea de visión, escóndete en una taquilla o debajo de una cama, o echa el cerrojo de una habitación.",
            "Reúne los tres fragmentos: caja del archivo (I), aislamiento (II) y sala de control (III).",
            "Introduce la contraseña en el terminal de la puerta norte de la sala de control.",
            "La zona restringida termina en una habitación secreta.",
            "¡Corre hasta la puerta de seguridad del fondo del pasillo!",
        };

        public const string Credits =
            "EL ÚLTIMO TURNO\nCapítulo 2: Los pacientes\n\n" +
            "Diseño, niveles y programación\nEstudio El Último Turno\n\n" +
            "Inteligencia artificial de La Enfermera\nPatrulla, observación, investigación, persecución, búsqueda en escondites y retirada\n\n" +
            "Audio\nSonido, voces y música sintetizados en tiempo real\n\n" +
            "Motor\nUnity 6 · C#";
    }
}
