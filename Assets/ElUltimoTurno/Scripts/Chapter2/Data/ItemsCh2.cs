using System.Collections.Generic;

namespace ElUltimoTurno
{
    /// <summary>Objetos nuevos del Capítulo 2 (se consultan desde ItemDB.Get).</summary>
    public static class ItemsCh2
    {
        static readonly Dictionary<string, ItemDef> defs = new Dictionary<string, ItemDef>
        {
            { "llave_pabellon", new ItemDef("llave_pabellon", "Llave del pabellón", ItemKind.Key, IconKind.Key, false, null,
                "Llave de hierro con una chapa: «PABELLÓN C — REJA». Abre la reja del pasillo de ingreso.") },
            { "tarjeta_acceso", new ItemDef("tarjeta_acceso", "Tarjeta de acceso", ItemKind.Key, IconKind.Card, false, null,
                "Tarjeta magnética de la supervisora R. Valcárcel. Abre los lectores de la sala de observación y de la sala de control.") },
            { "fusible", new ItemDef("fusible", "Fusible", ItemKind.Consumable, IconKind.Fuse, true, null,
                "Fusible cerámico de 30 A. El panel eléctrico de la sala de control necesita dos.") },

            { "c2_ev_lista", new ItemDef("c2_ev_lista", "Lista de pacientes", ItemKind.Evidence, IconKind.Doc, false, "c2_ev_lista",
                "Relación de pacientes del Pabellón C con sus habitaciones.") },
            { "c2_ev_dibujo", new ItemDef("c2_ev_dibujo", "Dibujo infantil", ItemKind.Evidence, IconKind.Drawing, false, "c2_ev_dibujo",
                "Dibujo de la paciente 004: una figura de blanco junto a cuatro camas numeradas.") },
            { "grabadora_enf", new ItemDef("grabadora_enf", "Grabadora de enfermería", ItemKind.Evidence, IconKind.Tape, false, "c2_ev_grabacion",
                "Grabadora de la supervisora R. Valcárcel. Cinta del 02/11/2001.") },
            { "c2_ev_exp017", new ItemDef("c2_ev_exp017", "Expediente del 017 (anexo)", ItemKind.Evidence, IconKind.Folder, false, "c2_ev_exp017",
                "Anexo del expediente 742 del paciente 017, en la sala de aislamiento.") },
            { "c2_ev_observacion", new ItemDef("c2_ev_observacion", "Informe de observación", ItemKind.Evidence, IconKind.Doc, false, "c2_ev_observacion",
                "Informe del turno de noche de la sala de observación.") },
            { "c2_ev_experimento", new ItemDef("c2_ev_experimento", "Informe del experimento", ItemKind.Evidence, IconKind.Folder, false, "c2_ev_experimento",
                "PROYECTO VIGILIA — informe final de la primera fase.") },

            { "c2_clave1", new ItemDef("c2_clave1", "Hoja de claves (I)", ItemKind.Document, IconKind.Doc, false, "c2_clave1",
                "Fragmento I de III de la contraseña de la zona restringida.") },
            { "c2_clave2", new ItemDef("c2_clave2", "Hoja de claves (II)", ItemKind.Document, IconKind.Doc, false, "c2_clave2",
                "Fragmento II de III de la contraseña de la zona restringida.") },
            { "c2_clave3", new ItemDef("c2_clave3", "Hoja de claves (III)", ItemKind.Document, IconKind.Doc, false, "c2_clave3",
                "Fragmento III de III de la contraseña de la zona restringida.") },

            { "cinta_017a", new ItemDef("cinta_017a", "Cinta: sujeto 017", ItemKind.Document, IconKind.Tape, false, "c2_cinta017a",
                "Grabación del paciente 017 («sesión 9»).") },
            { "cinta_017b", new ItemDef("cinta_017b", "Cinta sin etiqueta", ItemKind.Document, IconKind.Tape, false, "c2_cinta017b",
                "Una cinta que el 017 dejó sobre su cama.") },
        };

        public static ItemDef Get(string id)
        {
            ItemDef d;
            return id != null && defs.TryGetValue(id, out d) ? d : null;
        }
    }
}
