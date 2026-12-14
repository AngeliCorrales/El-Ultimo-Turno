# EL ÚLTIMO TURNO — Capítulo 1: El último ingreso

Nivel 1 completo para **Unity 6000.6.7f1** (Unity 6, C#). Un jugador · primera persona · Windows.

## Instalación (2 minutos)

1. Abre tu proyecto `EL_ULTIMO_TURNO_MVP` en Unity 6000.6.7f1.
2. Doble clic en `EL_ULTIMO_TURNO_Nivel1.unitypackage` (o *Assets › Import Package › Custom Package…*) e importa todo.
3. Cuando termine de compilar aparece un diálogo: **Crear y abrir la escena**.
   (Si no aparece: menú **El Último Turno › Crear o reparar la escena del Nivel 1**.)
4. Pulsa **Play**.

Todo vive en `Assets/ElUltimoTurno/`. No se toca ninguna escena ni script existente; la escena del Nivel 1 se añade como primera en Build Settings.

Funciona con URP o con el pipeline Built-in, y con el Input System nuevo, el clásico o ambos.

## Controles

| Tecla | Acción |
|---|---|
| WASD / flechas | Moverse |
| Ratón | Mirar |
| Shift | Correr (resistencia limitada) |
| Ctrl (o C) | Agacharse (más silencioso, más difícil de ver) |
| E | Interactuar / esconderse / salir del escondite |
| F | Linterna |
| I (o Tab) | Inventario |
| J | Diario |
| Esc | Pausa / cerrar ventana |
| Espacio | Omitir la introducción |

## Recorrido y soluciones (para pruebas)

1. Exterior → puerta principal → **Recepción** (la puerta se cierra sola).
2. Recepción: **Fotografía del personal** (mostrador), **Registro de ingresos** (mostrador), **Llave de recepción** (cajón superior detrás del mostrador). Pilas en el cajón central.
3. **Oficina** (Dirección): **Nota del médico** sobre el escritorio. Cajón con candado, por detrás del escritorio.
   - **Combinación del cajón: `742`** (número de expediente del último ingreso, en el registro).
   - Dentro: **Llave del archivo**.
4. **Enfermería**: **Grabadora** en el escritorio.
5. **Habitación 017** (se abre con la llave de recepción): **Expediente del paciente 017** sobre la cama → empieza el **encuentro con El Observador** (sobrevive 60 s: escóndete en una taquilla o rompe su línea de visión).
6. **Archivo** (llave del archivo): **Documento clasificado** (orden de clausura).
7. **Vestíbulo de salida**: panel junto a la puerta.
   - **Código de salida: `1411`** (día y mes de la clausura, DDMM: la madrugada del 14/11/2001 en que desapareció el paciente 017).

Escondites: taquillas en el pasillo (2), sala de espera, enfermería y armario del cuarto de limpieza.

## El Observador (IA)

Estados: Inactivo · Aparición · Patrullaje · Investigación · Persecución · Búsqueda · Retirada.
Se queda inmóvil mientras lo miras y avanza cuando apartas la vista. Oye correr, puertas y objetos que caen. La luz de la linterna lo atrae. No tiene collider: nunca empuja ni se queda pegado a la cámara.

Distancias configurables: selecciona `EL_ULTIMO_TURNO_Bootstrap` en la escena (Distancia Detección / Persecución). El resto de parámetros (velocidades, campo de visión, tiempos) están en el componente `ObserverAI` del objeto `El_Observador` en Play.

## Guardado

Automático en cada evidencia, objetivo y puzzle, y manual desde la pausa (salvo si te persigue o estás escondido).
Archivo: `Application.persistentDataPath/el_ultimo_turno_nivel1.json`. Para borrarlo: menú **El Último Turno › Borrar la partida guardada**.

## Audio

Todo el audio es original y se sintetiza en tiempo real. Para sustituir cualquier sonido por uno propio, lee `Resources/ElUltimoTurno/Audio/LEEME.txt`.


---

# CAPÍTULO 2 – LOS PACIENTES

El proyecto incluye ahora el Capítulo 2. La guía completa (cómo empezarlo, controles, recorrido con las
soluciones de los acertijos, IA de La Enfermera, eventos, guardado y lista de archivos) está en
`Documentacion_Capitulo2/CAPITULO_2_LEEME.md` (en la raíz del proyecto, junto al plano `Plano_Pabellon_C.png`).

Resumen rápido:
- **Menú principal → CAPÍTULO 2: LOS PACIENTES**, el botón del final del Capítulo 1, la escena
  `Scenes/EL_ULTIMO_TURNO_Capitulo2` o el menú **El Último Turno › Capítulo 2 › Jugar el Capítulo 2 (Play)**.
- Soluciones: armario **05-02-01-04** · panel **A → B → D → E con C apagada** (2 fusibles) · caja **096** · terminal **VIGILIA**.
- Guardado del Capítulo 2: `el_ultimo_turno_capitulo2.json`; evidencias del Capítulo 1: `el_ultimo_turno_campana.json`.
