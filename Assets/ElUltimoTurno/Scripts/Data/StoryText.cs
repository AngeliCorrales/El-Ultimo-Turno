using System.Collections.Generic;

namespace ElUltimoTurno
{
    public enum DocType { Paper, Photo, Audio, Drawing }

    public class DocData
    {
        public string id, title, location, body, keyInfo;
        public DocType type;
        public int evidence; // 1..N = evidencia obligatoria, 0 = documento adicional
        public string clip;          // grabaciones: nombre del sonido (por defecto "tape")
        public TimedLine[] tape;     // grabaciones: subtítulos sincronizados (por defecto StoryText.Tape)
        public int drawing = -1;     // dibujos: textura a mostrar (por defecto los tres dibujos del paciente 017)

        public DocData(string id, string title, string location, DocType type, int evidence, string body, string keyInfo)
        {
            this.id = id; this.title = title; this.location = location; this.type = type;
            this.evidence = evidence; this.body = body; this.keyInfo = keyInfo;
        }
    }

    public struct TimedLine
    {
        public float t0, t1; public string speaker, text; public bool voice;
        public TimedLine(float t0, float t1, string speaker, string text, bool voice)
        { this.t0 = t0; this.t1 = t1; this.speaker = speaker; this.text = text; this.voice = voice; }
    }

    /// <summary>Todo el texto narrativo del Capítulo 1.</summary>
    public static class StoryText
    {
        public const string Title = "EL ÚLTIMO TURNO";
        public const string Subtitle = "CAPÍTULO 1: EL ÚLTIMO INGRESO";

        public const string EnvelopeNote =
            "«Si quieres saber qué ocurrió aquella noche, entra al pabellón.\nPero no respondas cuando escuches tu nombre».";

        public const string EndingQuote = "«El paciente 017 no fue el único que desapareció aquella noche».";

        // Código del cajón (número de expediente del último ingreso) y código de salida (DDMM de la clausura).
        public const string DrawerCode = "742";
        public const string ExitCode = "1411";

        public static readonly Dictionary<string, DocData> Docs = new Dictionary<string, DocData>
        {
            { "ev_foto", new DocData("ev_foto", "Fotografía del personal", "Recepción", DocType.Photo, 1,
                "Una fotografía en blanco y negro, doblada por las esquinas.\n\n" +
                "Siete trabajadores del turno nocturno posan frente al mostrador de recepción: tres enfermeras, dos celadores, " +
                "un médico de bata larga y la recepcionista. En el extremo derecho hay un paciente con bata de hospital. " +
                "Su rostro ha sido tachado con tinta, una y otra vez, hasta romper el papel.\n\n" +
                "En el reverso, a lápiz: «Último turno completo. Noviembre de 2001. Que nadie falte a su puesto».\n\n" +
                "Debajo, con otra letra: «Él también estaba en la foto. Ya no».",
                "El paciente tachado posó junto al personal del último turno, en noviembre de 2001.") },

            { "ev_registro", new DocData("ev_registro", "Registro de ingresos", "Recepción (mostrador)", DocType.Paper, 2,
                "LIBRO DE REGISTRO DE INGRESOS — PABELLÓN B\n\n" +
                "24/10/2001 · Paciente 014 · Exp. 736 · Traslado a otro centro.\n" +
                "28/10/2001 · Paciente 015 · Exp. 738 · Alta voluntaria.\n" +
                "29/10/2001 · Paciente 016 · Exp. 740 · Alta.\n" +
                "31/10/2001 · PACIENTE 017 · Exp. 742 · Ingreso nocturno.\n" +
                "      Habitación 017, Pabellón B.\n" +
                "      Motivo de ingreso: «oye que lo llaman por su nombre».\n\n" +
                "No hay más entradas después de esa fecha. El paciente 017 fue el último ingreso del sanatorio.\n\n" +
                "Alguien subrayó el número de expediente con tanta fuerza que el bolígrafo atravesó la hoja.",
                "Último ingreso: paciente 017, el 31/10/2001. Número de expediente: 742.") },

            { "ev_nota", new DocData("ev_nota", "Nota del médico", "Oficina administrativa", DocType.Paper, 5,
                "Dr. Ernesto Valdivia — Dirección médica\n\n" +
                "A todo el personal del turno nocturno:\n\n" +
                "A partir de esta noche queda terminantemente prohibido responder si alguien pronuncia vuestro nombre " +
                "en el pabellón después de medianoche. Aunque la voz os resulte conocida. Aunque sea la mía.\n\n" +
                "No contestéis. No os giréis. Seguid caminando.\n\n" +
                "He guardado la llave del archivo en el cajón de mi escritorio. Para el candado usé el número de expediente " +
                "del último paciente ingresado. Así no lo olvidaré... aunque olvide todo lo demás.\n\n" +
                "— E. V., 12/11/2001",
                "Nadie debía responder al oír su nombre. La combinación del cajón es el número de expediente del último ingreso.") },

            { "ev_grabacion", new DocData("ev_grabacion", "Grabación de enfermería", "Enfermería", DocType.Audio, 3,
                "Cinta de una grabadora de bolsillo. Etiqueta: «Enf. R. Medina — 13/11/2001».\n\n" +
                "TRANSCRIPCIÓN:\n" +
                "«Dejo constancia para el turno de mañana.\n" +
                "El paciente 017 no debe permanecer en el pabellón después de medianoche. La última vez que abrimos esa puerta, algo salió.\n" +
                "...Hay alguien en el pasillo. Está diciendo mi nombre.\n" +
                "No voy a responder. No voy a—»\n\n" +
                "[La cinta se corta]",
                "El paciente 017 no podía seguir en el pabellón después de medianoche. Algo salió de su habitación.") },

            { "ev_expediente", new DocData("ev_expediente", "Expediente del paciente 017", "Habitación 017", DocType.Paper, 4,
                "EXPEDIENTE CLÍNICO Nº 742\n" +
                "Paciente: 017 (identidad reservada por orden de la dirección)\n" +
                "Ingreso: 31/10/2001\n\n" +
                "COMPORTAMIENTO: Insomnio severo. Afirma que «algo largo y delgado» lo observa desde el final del pasillo. " +
                "Dibuja la misma figura cada noche y la llama «el que mira». Se niega a dormir con la luz apagada. " +
                "Repite que «si contestas, te lleva en tu lugar».\n\n" +
                "TRATAMIENTO: Somnalina 40 mg por la noche. Aislamiento en la habitación 017 desde las 23:30, puerta cerrada con llave.\n\n" +
                "DESAPARICIÓN: Madrugada del 14/11/2001. La puerta fue encontrada cerrada por dentro. " +
                "Hora del último control: 00:17. La cama seguía caliente.\n\n" +
                "Nota al margen: «Esa misma madrugada, la dirección ordenó el cierre definitivo del sanatorio».",
                "El paciente 017 desapareció la madrugada del 14/11/2001 (00:17). Esa misma madrugada se ordenó el cierre.") },

            { "doc_clasificado", new DocData("doc_clasificado", "Documento clasificado: orden de clausura", "Archivo", DocType.Paper, 0,
                "CONFIDENCIAL — Junta Directiva del Sanatorio Santa Amalia\n\n" +
                "Tras los hechos ocurridos durante el último turno nocturno, se ordena el cierre definitivo del Pabellón B y de todo el sanatorio. " +
                "La clausura se ejecutó la misma madrugada en que desapareció el paciente 017.\n\n" +
                "La puerta principal del pabellón queda sellada con un bloqueo electromagnético. Por protocolo, el código de apertura " +
                "corresponde al DÍA y al MES de la clausura, en formato DDMM.\n\n" +
                "Desaparecidos: 1 paciente y 4 miembros del personal.\n\n" +
                "Nadie debe volver a entrar. Si alguien lee esto desde dentro: no respondas.",
                "Código de salida = día y mes de la clausura (DDMM). La clausura fue la madrugada en que desapareció el paciente 017.") },

            // ---- Documentos de ambientación (no obligatorios) ----
            { "doc_tablon", new DocData("doc_tablon", "Tablón de avisos", "Recepción", DocType.Paper, 0,
                "AVISOS AL PERSONAL\n\n" +
                "· Horario de visitas: de 10:00 a 20:00.\n" +
                "· Queda prohibido permanecer en el Pabellón B después de medianoche sin autorización de dirección.\n" +
                "· La habitación 017 permanecerá cerrada con llave. La llave maestra se guarda en el cajón de recepción.\n" +
                "· Las pilas de repuesto para las linternas están en recepción, en la enfermería y en el cuarto de limpieza.\n\n" +
                "Alguien escribió encima, en rojo: «NO CONTESTÉIS».",
                "") },

            { "doc_plano", new DocData("doc_plano", "Plano de evacuación", "Pasillo principal", DocType.Paper, 0,
                "PLANO DE EVACUACIÓN — PLANTA BAJA, PABELLÓN B\n\n" +
                "Lado sur del pasillo (de oeste a este): Sala de espera · Recepción · Dirección (oficina) · Archivo.\n" +
                "Lado norte del pasillo (de oeste a este): Enfermería · Habitación 017 · Cuarto de limpieza · Vestíbulo de salida.\n\n" +
                "Salida principal: al fondo del vestíbulo norte. En caso de bloqueo, utilice el panel de código.\n\n" +
                "Taquillas del personal en el pasillo y en la enfermería.",
                "") },

            { "doc_turnos", new DocData("doc_turnos", "Hoja de turnos de enfermería", "Enfermería", DocType.Paper, 0,
                "TURNO NOCHE 13/11/2001\n\n" +
                "Enf. R. Medina — presente.\nEnf. L. Paredes — presente.\nEnf. C. Ibarra — presente.\nCelador M. Rojas — presente.\nCelador J. Andrade — presente.\n\n" +
                "Incidencias: 23:41 — El 017 golpea la puerta. Dice que «ya viene». Se le administra Somnalina.\n" +
                "23:55 — Se oyen pasos en el pasillo. No hay nadie.\n\n" +
                "La última línea está escrita con una letra temblorosa: «Me ha llamado Rosa. Rosa está aquí, a mi lado. No ha sido ella».",
                "") },

            { "doc_dibujo", new DocData("doc_dibujo", "Dibujos del paciente 017", "Habitación 017", DocType.Drawing, 0,
                "Decenas de dibujos con cera negra cubren la pared. Todos muestran lo mismo: una figura altísima y delgada, " +
                "de brazos que le llegan por debajo de las rodillas, de pie al final de un pasillo. Sus ojos son dos puntos claros.\n\n" +
                "Debajo de cada dibujo, la misma palabra: «EL OBSERVADOR».\n\n" +
                "En uno de ellos hay una figura pequeña junto a una puerta abierta. Encima, escrito con letra infantil: «00:17».",
                "") },

            { "doc_farmacia", new DocData("doc_farmacia", "Inventario de farmacia", "Enfermería", DocType.Paper, 0,
                "Somnalina 40 mg ........ 3 cajas (1 abierta)\n" +
                "Clorodexa 10 ml ........ 6 ampollas\n" +
                "Velarina 5 mg .......... AGOTADA\n" +
                "Pilas de linterna ...... 2 (cajón inferior del armario)\n\n" +
                "Nota: «La Somnalina no le hace efecto. Dice que no puede dormir porque, si duerme, no lo verá venir».",
                "") },
        };

        public static DocData Get(string id)
        {
            DocData d;
            if (id == null) return null;
            if (Docs.TryGetValue(id, out d)) return d;
            return StoryText2.Docs.TryGetValue(id, out d) ? d : null;
        }

        // Grabación de la enfermería (sincronizada con el audio "tape", 21.5 s).
        public static readonly TimedLine[] Tape =
        {
            new TimedLine(0.3f, 2.8f, "", "[Grabación — Enfermería, Pabellón B. 13 de noviembre de 2001, 23:52]", false),
            new TimedLine(3.0f, 5.6f, "Enfermera", "Dejo constancia para el turno de mañana.", true),
            new TimedLine(5.9f, 10.2f, "Enfermera", "El paciente 017 no debe permanecer en el pabellón después de medianoche.", true),
            new TimedLine(10.5f, 14.0f, "Enfermera", "La última vez que abrimos esa puerta, algo salió.", true),
            new TimedLine(14.6f, 18.2f, "Enfermera", "...Hay alguien en el pasillo. Está diciendo mi nombre.", true),
            new TimedLine(18.4f, 19.6f, "Enfermera", "No voy a responder. No voy a—", true),
            new TimedLine(19.7f, 21.3f, "", "[La cinta se corta]", false),
        };

        // Llamada telefónica en recepción (audio "phone_voice", 11.8 s).
        public static readonly TimedLine[] Phone =
        {
            new TimedLine(0.2f, 2.0f, "", "[Estática]", false),
            new TimedLine(2.2f, 4.6f, "Voz", "¿Hola...? Sé que has entrado.", true),
            new TimedLine(4.9f, 7.2f, "Voz", "Yo también entré aquella noche.", true),
            new TimedLine(7.5f, 9.8f, "Voz", "Te está llamando. Escucha... ¿oyes tu nombre?", true),
            new TimedLine(10.0f, 11.6f, "", "[La línea se corta]", false),
        };

        public static readonly string[] ObjectiveTitles =
        {
            "Ingresar al Sanatorio Santa Amalia",
            "Investigar la recepción",
            "Encontrar el registro de ingresos",
            "Abrir el cajón del médico",
            "Encontrar la llave del archivo",
            "Investigar la grabación de enfermería",
            "Encontrar el expediente del paciente 017",
            "Sobrevivir al encuentro con El Observador",
            "Encontrar el código de salida",
            "Escapar del sanatorio",
        };

        public static readonly string[] ObjectiveHints =
        {
            "Cruza la reja y entra por la puerta principal.",
            "Busca en el mostrador y en los cajones detrás de él.",
            "Hay un libro abierto sobre el mostrador de recepción.",
            "El escritorio de la oficina tiene un candado de tres dígitos. Lee la nota del médico.",
            "Abre el cajón del escritorio y coge la llave.",
            "La enfermería está al oeste del pasillo, lado norte.",
            "La habitación 017 está cerrada. La llave maestra estaba en recepción.",
            "No respondas. Escóndete en una taquilla o huye y rompe su línea de visión.",
            "El archivo (al este) guarda la orden de clausura. Necesitas la llave del archivo.",
            "Introduce el código en el panel del vestíbulo norte (DDMM de la clausura).",
        };

        public const string Credits =
            "EL ÚLTIMO TURNO\nCapítulo 1: El último ingreso\n\n" +
            "Dirección, diseño de niveles y programación\nEstudio El Último Turno\n\n" +
            "Inteligencia artificial de El Observador\nSistema de percepción, búsqueda y persecución propio\n\n" +
            "Audio\nTodo el sonido y la música se sintetizan en tiempo real (audio procedural original)\n\n" +
            "Arte\nGeometría, texturas y tipografía de señalética generadas por código\n\n" +
            "Motor\nUnity 6 · C#\n\n" +
            "Gracias por jugar. No respondas cuando escuches tu nombre.";
    }
}
