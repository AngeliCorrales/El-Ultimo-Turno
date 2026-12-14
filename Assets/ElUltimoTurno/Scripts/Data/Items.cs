using System.Collections.Generic;
using UnityEngine;

namespace ElUltimoTurno
{
    public enum ItemKind { Tool, Key, Evidence, Document, Consumable }
    public enum IconKind { Flashlight, Battery, Key, Photo, Doc, Tape, Folder, Card, Fuse, Drawing }

    public class ItemDef
    {
        public string id, name, desc, docId;
        public ItemKind kind;
        public IconKind icon;
        public bool stack;
        public ItemDef(string id, string name, ItemKind kind, IconKind icon, bool stack, string docId, string desc)
        { this.id = id; this.name = name; this.kind = kind; this.icon = icon; this.stack = stack; this.docId = docId; this.desc = desc; }
    }

    public static class ItemDB
    {
        static readonly Dictionary<string, ItemDef> defs = new Dictionary<string, ItemDef>
        {
            { "linterna", new ItemDef("linterna", "Linterna", ItemKind.Tool, IconKind.Flashlight, false, null,
                "Linterna de mano. Pulsa F para encenderla o apagarla. Su batería se agota con el uso.") },
            { "pilas", new ItemDef("pilas", "Pilas", ItemKind.Consumable, IconKind.Battery, true, null,
                "Pilas de repuesto. Recargan un 40% la batería de la linterna. Se usan solas si la batería se agota.") },
            { "llave_recepcion", new ItemDef("llave_recepcion", "Llave de recepción", ItemKind.Key, IconKind.Key, false, null,
                "Llave maestra de las habitaciones. Etiqueta: «HAB. 017 – PABELLÓN B». Se usa al interactuar con la puerta.") },
            { "llave_archivo", new ItemDef("llave_archivo", "Llave del archivo", ItemKind.Key, IconKind.Key, false, null,
                "Llave de latón con una chapa: «ARCHIVO». Se usa al interactuar con la puerta del archivo.") },
            { "grabadora", new ItemDef("grabadora", "Grabadora", ItemKind.Evidence, IconKind.Tape, false, "ev_grabacion",
                "Grabadora de bolsillo de la enfermera R. Medina. Contiene una cinta del 13/11/2001.") },
            { "ev_foto", new ItemDef("ev_foto", "Fotografía del personal", ItemKind.Evidence, IconKind.Photo, false, "ev_foto",
                "Foto del último turno completo. El rostro del paciente está tachado.") },
            { "ev_registro", new ItemDef("ev_registro", "Registro de ingresos", ItemKind.Evidence, IconKind.Doc, false, "ev_registro",
                "Libro de registro del Pabellón B. El último ingreso fue el paciente 017.") },
            { "ev_nota", new ItemDef("ev_nota", "Nota del médico", ItemKind.Evidence, IconKind.Doc, false, "ev_nota",
                "Instrucciones del Dr. Valdivia al turno nocturno.") },
            { "ev_expediente", new ItemDef("ev_expediente", "Expediente 742", ItemKind.Evidence, IconKind.Folder, false, "ev_expediente",
                "Expediente clínico del paciente 017.") },
            { "doc_clasificado", new ItemDef("doc_clasificado", "Orden de clausura", ItemKind.Document, IconKind.Folder, false, "doc_clasificado",
                "Documento clasificado de la junta directiva. Explica el código de la salida.") },
        };

        public static ItemDef Get(string id)
        {
            ItemDef d;
            if (id == null) return null;
            if (defs.TryGetValue(id, out d)) return d;
            return ItemsCh2.Get(id);
        }

        public static string Name(string id)
        {
            var d = Get(id);
            return d != null ? d.name : id;
        }
    }

    /// <summary>Inventario con espacios limitados.</summary>
    public class Inventory
    {
        /// <summary>Capítulo 1: 10 espacios (como siempre). Capítulo 2: 15 (más documentos y grabaciones).</summary>
        public static int Slots { get { return Game.I != null && Game.I.chapter == 2 ? 15 : 10; } }
        public readonly List<string> ids = new List<string>();
        public readonly List<int> counts = new List<int>();

        public void Clear() { ids.Clear(); counts.Clear(); }

        public bool Has(string id) { return ids.IndexOf(id) >= 0; }

        public int Count(string id)
        {
            int i = ids.IndexOf(id);
            return i < 0 ? 0 : counts[i];
        }

        public bool Add(string id, int n = 1)
        {
            int i = ids.IndexOf(id);
            var def = ItemDB.Get(id);
            if (i >= 0 && def != null && def.stack) { counts[i] += n; return true; }
            if (i >= 0) return true;
            if (ids.Count >= Slots) return false;
            ids.Add(id); counts.Add(Mathf.Max(1, n));
            return true;
        }

        public void Remove(string id, int n = 1)
        {
            int i = ids.IndexOf(id);
            if (i < 0) return;
            counts[i] -= n;
            if (counts[i] <= 0) { ids.RemoveAt(i); counts.RemoveAt(i); }
        }

        public void Load(List<string> savedIds, List<int> savedCounts)
        {
            Clear();
            for (int i = 0; i < savedIds.Count; i++)
            {
                ids.Add(savedIds[i]);
                counts.Add(i < savedCounts.Count ? savedCounts[i] : 1);
            }
        }
    }

    /// <summary>Objetivos de la misión y diario de evidencias.</summary>
    public class Mission
    {
        public bool[] done = new bool[10];
        public readonly List<string> docs = new List<string>();

        /// <summary>Ajusta el número de objetivos al capítulo (10 en el Capítulo 1, 13 en el Capítulo 2).</summary>
        public void Configure(int count)
        {
            if (count < 1) count = 1;
            if (done.Length != count) done = new bool[count];
        }

        public void Reset()
        {
            for (int i = 0; i < done.Length; i++) done[i] = false;
            docs.Clear();
        }

        public int CompletedCount
        {
            get { int c = 0; for (int i = 0; i < done.Length; i++) if (done[i]) c++; return c; }
        }

        public int EvidenceCount
        {
            get
            {
                int c = 0;
                foreach (var id in docs) { var d = StoryText.Get(id); if (d != null && d.evidence > 0) c++; }
                return c;
            }
        }

        public bool HasDoc(string id) { return docs.Contains(id); }

        /// <summary>Índice del objetivo actual (primer objetivo sin completar), o -1 si todo está hecho.</summary>
        public int CurrentIndex
        {
            get { for (int i = 0; i < done.Length; i++) if (!done[i]) return i; return -1; }
        }

        public bool Complete(int i)
        {
            if (i < 0 || i >= done.Length || done[i]) return false;
            done[i] = true;
            if (Game.I != null && Game.I.ui != null) Game.I.ui.ObjectiveCompleted(Chapters.Title(i));
            if (Game.I != null && Game.I.audioMgr != null) Game.I.audioMgr.PlayUI("success", 0.5f);
            return true;
        }

        public bool AddDoc(string id)
        {
            if (string.IsNullOrEmpty(id) || docs.Contains(id)) return false;
            var d = StoryText.Get(id);
            if (d == null) return false;
            docs.Add(id);
            if (Game.I != null && Game.I.ui != null)
            {
                if (d.evidence > 0) Game.I.ui.Toast("Evidencia " + d.evidence + "/" + Chapters.EvidenceTotal() + " registrada en el diario (J): " + d.title, true);
                else Game.I.ui.Toast("Documento registrado en el diario (J): " + d.title, true);
            }
            return true;
        }
    }
}
