# EL ÚLTIMO TURNO — Capítulo 2: LOS PACIENTES

Segundo capítulo de la campaña, construido dentro del mismo proyecto y con la misma arquitectura que el Capítulo 1
(todo se genera por código: escenario, materiales, texturas, sonido e interfaz; no hay referencias rotas).
El Capítulo 1 no se ha borrado ni cambiado de comportamiento.

![Plano](Plano_Pabellon_C.png)

## Cómo jugarlo

1. Abre el proyecto en Unity 6 (el tuyo es 6000.5.5f1). Al terminar de compilar, el configurador
   (`Editor/ElUltimoTurnoSetup.cs`) comprueba los recursos del Capítulo 2 y la lista de Build Settings.
2. Tres formas de empezar:
   - **Desde el menú**: escena `EL_ULTIMO_TURNO_Nivel1` → Play → **CAPÍTULO 2: LOS PACIENTES** → *Empezar capítulo 2*
     (o *Continuar capítulo 2* si hay partida guardada).
   - **Desde el final del Capítulo 1**: botón **CONTINUAR: CAPÍTULO 2 – LOS PACIENTES**.
   - **Directo (pruebas)**: menú del editor **El Último Turno › Capítulo 2 › Jugar el Capítulo 2 (Play)**,
     o abre la escena `EL_ULTIMO_TURNO_Capitulo2` y pulsa Play (continúa si hay partida del capítulo 2).
3. La introducción (~55 s) se omite con **Espacio** (también Enter, Esc o E).

## Controles

| Tecla | Acción |
|---|---|
| WASD / flechas | Moverse |
| Ratón | Mirar |
| Shift | Correr (resistencia limitada) |
| Ctrl o C | Agacharse (más silencioso y más difícil de ver) |
| E | Interactuar · esconderse/salir · echar o quitar un cerrojo · usar monitores, panel, terminal |
| F | Linterna |
| I o Tab | Inventario |
| J | Diario (pestañas *Evidencias*, *Objetivos* y *Capítulo 1*) |
| Esc | Pausa / cerrar ventana |
| Espacio | Omitir la introducción |
| **Acertijos** | Armario: teclas 1-5, Retroceso, Enter · Panel: clic o teclas 1-5 · Terminal: escribir, Retroceso, Enter |
| **Monitores** | Teclas 1-4 o flechas para cambiar de cámara (el juego NO se pausa mientras miras) |
| **Examinar** | Arrastrar con el ratón o WASD para girar el objeto, rueda para acercar |

## Recorrido y soluciones (para pruebas)

1. **Entrar al pabellón** — cruza la puerta metálica (se cierra sola a tu espalda).
2. **Lista de pacientes** (EVIDENCIA 1) — carpeta sobre la camilla del pasillo de ingreso.
   **Llave del pabellón**: cajón derecho del mostrador de admisión. Abre la reja del fondo.
3. **Investigar las habitaciones** — entra en 3 de las 5 habitaciones (01–05).
4. **Dibujo infantil** (EVIDENCIA 2) — pegado en la pared de la **habitación 03**.
5. **PUZLE 1 · Las habitaciones** — armario de medicación de la enfermería.
   El dibujo muestra los pacientes **016 · 008 · 011 · 013** en el orden de la ronda; la lista dice en qué
   habitación dormía cada uno. **Solución: 05 → 02 → 01 → 04.** Dentro: **grabadora** (EVIDENCIA 3) y
   **tarjeta de acceso**. Fallar hace ruido (puede atraer a La Enfermera).
6. **Sala de observación** (tarjeta) — **Informe de observación** (EVIDENCIA 5), monitores de vigilancia,
   cinta del 017 en el magnetófono y **fusible 1** en el cajón del escritorio.
   **Fusible 2**: taquilla 2 de la lavandería.
7. **PUZLE 2 · Recuperar la energía** — panel de la sala de control (tarjeta). Coloca los 2 fusibles y,
   según el protocolo pegado al lado: **A (Iluminación) → B (Cámaras) → D (Puertas) → E (Principal)**,
   con **C (Ventilación) apagada**. Cualquier otro orden provoca una sobrecarga (chispas, apagón, ruido) y
   los interruptores vuelven a su posición. **Fragmento III**: cajón del escritorio de la sala de control.
8. **Secreto del paciente 017** (EVIDENCIA 4) — expediente sobre la cama de la **celda 017** (aislamiento,
   se abre con la energía). Desencadena el suceso paranormal: la celda se cierra, se va la luz, aparece el 017,
   aparecen mensajes y deja el **fragmento II** y una cinta sobre la cama.
9. **Escapar de La Enfermera** — sobrevive 60 s (ella te caza activamente): rompe la línea de visión,
   escóndete (taquillas o debajo de las camas, **con la linterna apagada**) o echa el cerrojo de una habitación.
10. **Contraseña** — **fragmento I** en la caja cerrada del archivo: combinación **096**
    (horas de vigilia del 017: lo dicen el informe de observación y su expediente).
    Fragmentos: I «VI» + II «GI» + III «LIA».
11. **PUZLE 3 · Zona restringida** — terminal junto a la puerta norte de la sala de control: **VIGILIA**
    (no distingue mayúsculas ni tildes). Fallar activa una alarma local (ruido).
12. **Informe del experimento** (EVIDENCIA 6) — habitación secreta de la zona restringida.
13. **Sobrevivir** — suena la alarma, la puerta «NIVEL INFERIOR» se abre y La Enfermera aparece al final del
    pasillo. Corre hasta la puerta del fondo: al cruzarla se cierra, se oye «Ahora ya sabes dónde están» y
    aparece **CAPÍTULO 2 COMPLETADO** con las estadísticas. No se inicia el Capítulo 3.

## LA ENFERMERA (IA)

Estados: **Inactiva · Patrullaje · Observación · Investigación · Persecución · Búsqueda · Retirada**.

- Patrulla tarareando una nana; imita voces de pacientes («¿hola?», una niña que pide ayuda) y te llama por tu nombre.
- Al verte se queda **inmóvil observándote** con la cabeza ladeada; si sigue viéndote (o corres cerca), te persigue.
- Investiga ruidos: correr, puertas, objetos que caen, fallos en los acertijos, sobrecargas, alarmas.
- Si te escondes, **registra los escondites cercanos** (abre taquillas, se agacha a mirar bajo las camas).
  Te encuentra con más probabilidad si llevas la linterna encendida, si estás sin aliento o si te vio esconderte.
- Aparece **detrás de cristales**, al final de los pasillos y en eventos guionizados; en algunas apariciones
  **desaparece si la iluminas con la linterna**.
- **Golpea las puertas** con el cerrojo echado hasta que ceden (unos 7 s de golpes).
- No tiene collider: no empuja, no atraviesa paredes (va por una rejilla A*) y la captura se resuelve por distancia.
- Distancias configurables en el objeto `EL_ULTIMO_TURNO_Bootstrap` (*Enfermera Detección / Persecución*);
  el resto de parámetros en el componente `NurseAI` del objeto `La_Enfermera` en Play.

**Paciente 017**: no persigue. Aparece en lugares concretos (al final de un pasillo, tras un cristal, en un monitor,
entre las estanterías del archivo, en su celda), deja mensajes en las paredes, habla mediante grabaciones y,
como mucho dos veces, **distrae a La Enfermera** con un golpe lejano cuando te persigue y estás sin aliento.

## Mecánicas nuevas

Escondites en taquillas y **debajo de las camas** · **cerrojos** en las puertas (bloqueo temporal) ·
**monitores de vigilancia** con cámaras reales · **panel eléctrico** e interruptores · **sistema de energía**
(luces, cámaras de control, cierres electrónicos y terminal) · **grabaciones** reproducibles con subtítulos ·
**examinar** objetos de cerca · interruptores de luz en las habitaciones · eventos que dependen de lo que haces.

## Eventos de terror (con condiciones y tiempos de espera)

Puerta que se cierra al pasar (entrada + aleatoria cada ≥80 s) · cama que se mueve en la habitación 02 cuando no la
miras · voz desde la habitación 05 vacía · paciente tras el cristal de la habitación 04 (desde la galería) ·
silueta en la cámara 3 · La Enfermera te llama · luz que se apaga durante una persecución (≥25 s) ·
la habitación 04 cambia cuando sales de ella · mensajes del 017 · caja de música → nana en el pasillo ·
interruptor de la habitación 05 → voz en la oscuridad · eventos ambientales aleatorios cada 35–65 s.

## Guardado

Automático en cada evidencia/objetivo/acertijo y manual desde la pausa (no mientras te persiguen, buscan,
estás escondido o durante el suceso del aislamiento/final).

- Capítulo 1: `el_ultimo_turno_nivel1.json` (sin cambios).
- Capítulo 2: `el_ultimo_turno_capitulo2.json`.
- Campaña: `el_ultimo_turno_campana.json` — conserva las **evidencias del Capítulo 1** (se ven en el diario del 2).

Todo en `Application.persistentDataPath`. Menú del editor **El Último Turno**: borrar partida del capítulo 1,
del capítulo 2, o todo el progreso.

## Archivos

**Escena creada**: `Assets/ElUltimoTurno/Scenes/EL_ULTIMO_TURNO_Capitulo2.unity` (Bootstrap con `capituloInicial = 2`,
añadida a Build Settings). El Capítulo 2 también se juega desde la escena del Capítulo 1 (menú).

**Scripts nuevos** (`Assets/ElUltimoTurno/Scripts/Chapter2/` salvo indicación):
`AI/NurseAI.cs`, `AI/NurseBody.cs`, `AI/Patient017.cs`, `Core/Game.Ch2.cs`, `Core/StoryFlowCh2.cs` (incluye `ScareDirectorCh2`),
`Gameplay/InteractablesCh2.cs` (armario de secuencia, panel eléctrico, terminal, monitores, examinar, cerrojos, interruptores),
`World/LevelBuilderCh2.cs`, `World/LevelRefsCh2.cs`, `World/TexCh2.cs` (+ `MatLibCh2`), `UI/GameUI.Ch2.cs`,
`Audio/ProcAudio.Ch2.cs`, `Data/StoryText2.cs`, `Data/ItemsCh2.cs`;
y en las carpetas comunes `Core/IStory.cs`, `Core/Campaign.cs`, `Data/Chapters.cs`.

**Material nuevo**: `Resources/ElUltimoTurno/Materiales/EUT_Transparente.mat` (plantilla de cristales y manchas).

**Scripts del Capítulo 1 modificados (mínimo imprescindible para compartir sistemas)**:
`Game.cs` (partial, capítulo activo, guardado por capítulo), `GameUI.cs` (partial, contadores por capítulo, menú y
botón al Capítulo 2), `SaveSystem.cs` (un archivo por capítulo, compatible con partidas antiguas), `StoryFlow.cs`
(implementa `IStory`), `Items.cs` (objetivos e inventario por capítulo), `StoryText.cs` (docs del cap. 2, audio por documento),
`Interactables.cs` (tarjetas que no se gastan, candados configurables, texto de escondite), `PlayerController.cs`
(miedo según la amenaza activa), `ProcAudio.cs` (partial), `LevelBuilder.cs` (métodos `protected` para reutilizarlos),
`Bootstrap.cs` (campos de La Enfermera y capítulo inicial), `ElUltimoTurnoSetup.cs` (menú y recursos del Capítulo 2).

## Nota sobre el render

Tu `GraphicsSettings` apunta a un asset de URP que no está en el proyecto, así que Unity usa el pipeline
**Built-in** (los materiales del Capítulo 1 se crearon con el shader *Standard*). Todo funciona igual en Built-in y en
URP; si restauras URP, el configurador adapta la plantilla transparente automáticamente.
