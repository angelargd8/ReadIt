# ReadIt

ReadIt es un prototipo de lectura interactiva en Unity. El jugador explora episodios de *Frankenstein* a través de objetos y diálogos, aparta los pensamientos de Víctor en el laboratorio y ordena acontecimientos de la vida de Mary Shelley en una línea de tiempo. [Vídeo del primer prototipo](https://youtu.be/L7YjCh1OZjM)

## Recorridos del prototipo

### El laboratorio de Víctor

**`LaboratoryC3 → Dialogue → VictorThoughts → LaboratoryC3 → Window`**

1. El libro *Frankenstein* abre el laboratorio con una narración de Víctor. Al terminar, el jugador puede tocar la ventana y a Frankenstina en cualquier orden. Cada toque abre directamente el texto del objeto.
2. La silla se habilita después de explorar ambos objetos. Al tocarla aparece una reflexión breve. Cuando termina, la escena `Dialogue` presenta la conversación `CH3_RememberingThePast` y después abre `VictorThoughts`.
3. Los diez pensamientos aparecen en nubes que llegan desde las esquinas y flotan hacia `FaceAnchor`, en la cara de Víctor. Si el jugador suelta una nube despacio, regresa. Un lanzamiento rápido la expulsa. A medida que despeja nubes, pueden coincidir más en pantalla. La última pregunta aparece sola.
4. Al salir la última nube, `PlayFinale()` sacude el fondo y hace entrar veinte nubes decorativas que cubren la pantalla. Cuando llega la última, `On Screen Covered` solicita el regreso al laboratorio. Al regresar se omite la introducción. Toca la ventana para leer «Temblando y sin ánimo, levanté mi vista a la ventana». Al cerrar esa frase se abre `Window`. La conversación larga de la silla queda registrada como completada durante la sesión de juego.

5. En `Window`, arrastra sobre el vidrio para descubrir al personaje. Al limpiar el último tramo, puedes soltar el mouse o levantar el dedo. El temblor, los parpadeos y la reaparición del personaje ocurren automáticamente.

### Mary Shelley y la línea de tiempo

En `MaryIntro`, el jugador explora la habitación, recoge la llave y abre el cofre. Al volver a tocar el cofre abierto descubre las cartas. La sacudida y la narración de las cartas esparcidas dan paso a `Timeline`. Allí se arrastran las tarjetas a sus posiciones y se comprueba el orden cronológico. En la escena actual, **Continuar** al completar la línea de tiempo lleva a `MaryIntro`.

### La creación de Frankenstina

La escena `Cap3` combina la introducción, la selección de prendas, la creación del personaje y la reflexión posterior. Al finalizar la narración de cierre, el controlador solicita el regreso a `StudentHub`.

## Sistemas y para qué sirven

| Sistema | Función | Dónde encontrarlo |
| --- | --- | --- |
| Sesión y acceso | Gestiona la autenticación con Supabase, restaura la sesión guardada y dirige a estudiantes y docentes a su espacio. | [Sesión](Assets/Scripts/Core/Session) |
| Navegación | `AppEventChannelsSO` comunica solicitudes, `AppStateMachine` decide las transiciones y `SceneFlowManager` carga el destino pasando por `Loading`. | [Navegación y estados](Assets/Scripts/Core) |
| Interacción con objetos | `InteractiveSO` guarda los textos y acciones de observar y usar. `InteractiveObject` comprueba los requisitos y `InteractiveScene` ejecuta la acción al tocar. También admite un menú `ButtonsChoices` en las escenas que lo tengan configurado. | [Controlador de interacción](Assets/Scripts/InteractiveScene.cs) · [Datos de los objetos](Assets/ScriptableObjects/Interactives) |
| Diálogo | `DialogueData` describe nodos, personajes y opciones. `DialogueService` gestiona el avance y `DialogueView` presenta el texto. La escena reutilizable `Dialogue` recibe un `DialogueSO` con páginas e imágenes y un destino al que continuar. | [Motor de diálogo](Assets/Dialogue) · [Controlador de la escena](Assets/Scripts/NarrativeSceneController.cs) |
| Exploración de Mary | Las interacciones directas notifican cuándo termina la lectura de un objeto. El controlador usa ese momento para recoger la llave, cambiar el cofre o mostrar las cartas. | [Interacciones directas](Assets/Scripts/DirectInteractions) · [Controlador de MaryIntro](Assets/Scripts/Chapters/MaryIntro/MaryIntroController.cs) |
| Minijuego de pensamientos | `VictorThoughtsGame` regula las apariciones, `VictorThoughtCloud` responde al arrastre y al lanzamiento, y `VictorCloudFinale` coordina la sacudida, la cobertura de pantalla y el evento de salida. | [Scripts de VictorThoughts](Assets/Scripts/Minigames/VictorThoughts) |
| Minijuego cronológico | Genera y mezcla las tarjetas de una colección, permite colocarlas en casillas y valida el orden antes de mostrar el cierre. | [Scripts de Timeline](Assets/Scripts/Minigames/Timeline) · [Tarjetas y colección](Assets/ScriptableObjects/Minigames/Timeline) |
| Sonido y lectura | `AudioManager` controla música por escena, ambiente, efectos y volúmenes. `GameTypography` guarda la fuente elegida y la aplica a los textos de la interfaz. | [Audio](Assets/Scripts/AudioManager.cs) · [Tipografía](Assets/Scripts/Presentation/GameTypography.cs) |

## Cómo probar y reutilizar el flujo

- Abre el proyecto con **Unity 6000.3.9f1**. Inicia Play desde [Bootstrap](Assets/Scenes/Core/Bootstrap.unity) para probar el acceso y la navegación completa, o desde [LaboratoryC3](Assets/Scenes/LaboratoryC3.unity) para probar la ruta de la silla.
- Para recorrer el final de Víctor, comprueba en **File → Build Profiles → Scene List** que estén habilitadas `Loading`, `LaboratoryC3`, `Dialogue`, `VictorThoughts` y `Window`. La lista global del proyecto incluye [la escena del minijuego](Assets/Scenes/VictorThoughts.unity).
- Para abrir una conversación desde otra escena de juego, llama a `appEvents.RequestNarrative(conversacion, escenaSiguiente)`. Pasa un `DialogueSO` con páginas y el nombre de una escena habilitada. En un objeto con la acción `StartDialogue`, configura **Scene After Dialogue** en su `InteractiveSO`. Si dejas el campo vacío, vuelve a la escena de origen. [Ejemplo de la silla](Assets/ScriptableObjects/Interactives/Chair.asset)

## Guía del Inspector

Haz los ajustes fuera de **Play Mode** y guarda la escena o el prefab. Los valores siguientes corresponden a las escenas guardadas. Si un valor del Inspector difiere del inicializador del script, Unity usa el del Inspector.

### LaboratoryC3 · diálogos, orden y pistas visuales

| Qué quieres cambiar | Dónde y cómo |
| --- | --- |
| Narración de entrada | Selecciona **Canvas → Interactive Scene → Opening Dialogue**. Abre el asset asignado y edita **Nodes → OPENING → Dialogue Text**. [Diálogo de apertura](Assets/ScriptableObjects/Content/Dialogue/Conversations/cap3/LaboratoryC3_Opening.asset) |
| Texto o sonido al tocar | En el objeto de la jerarquía, abre el asset de **Interactive Object → Data**. **Observe Text** contiene la observación y **Use Text** la acción. Arrastra un `AudioClip` a **Touch Sound** para que suene al tocar. [Objetos interactivos](Assets/ScriptableObjects/Interactives) |
| Desbloquear la silla | Selecciona **Chair → Interactive Object → Required Objects**. Sus dos referencias son la ventana y Frankenstina. El jugador puede explorarlas en cualquier orden. |
| Conversación y destino de la silla | En el asset **Chair**, **Use Action** está en **Start Dialogue**, **Use Dialogue** apunta a la conversación y **Scene After Dialogue** contiene `VictorThoughts`. Para reutilizar `Dialogue`, asigna una conversación con páginas y una escena de destino habilitada en el build. [Conversación de la silla](Assets/ScriptableObjects/Dialogue/CH3_RememberingThePast.asset) |
| Observación al volver | En **Canvas → Interactive Scene**, **Return From Scene** identifica `VictorThoughts` y la ventana es el primer elemento de **Return Order**. En **window → Interactive Object**, edita **Return Observation** y **Scene After Return Observation** para cambiar la frase y el destino `Window`. |
| Temblor y contorno | En **Canvas → Interactive Scene**, **Idle Seconds** regula la espera entre pistas y **Shake** contiene el clip de rotación. En cada objeto, **Outline → Width Pixels / Pulse Seconds** regula el grosor y el pulso del borde marfil `#E8DFC5`. También encontrarás **Outline** en los objetos interactivos de `MaryIntro`. [Clip de temblor](Assets/Anims/shake.anim) |

**Prueba rápida.** Abre `LaboratoryC3` y cierra la introducción. La silla debe habilitarse después de explorar ambos objetos. Para probar la frase de regreso, completa `VictorThoughts` y toca la ventana al volver al laboratorio.

### VictorThoughts · nubes que se pueden lanzar y nubes del final

1. **Textos y ritmo.** En la jerarquía selecciona **ThoghtLayer → Victor Thoughts Game**. Edita **Thoughts** en el orden de aparición. **First Delay** controla la espera inicial, **Initial Interval / Final Interval** controlan el ritmo y **Max Clouds** limita cuántas nubes pueden coincidir.
2. **Movimiento.** Coloca el `RectTransform` **FaceAnchor** sobre la cara y comprueba su referencia en **Victor Thoughts Game**. En la nube referenciada por **Cloud Prefab**, **Approach Speed** regula el regreso a la cara y **Throw Speed** fija la velocidad mínima para expulsarla.
3. **Pantalla cubierta.** **On Completed** llama a **NubesFinales → Victor Cloud Finale → PlayFinale()**. Ajusta **Travel Seconds** para cambiar cuánto tarda cada nube decorativa en llegar, **Spawn Interval** para espaciarlas y **Columns / Rows** para cubrir la pantalla. **On Screen Covered** solicita `LaboratoryC3`. [Escena VictorThoughts](Assets/Scenes/VictorThoughts.unity)

**Prueba rápida.** Suelta despacio una nube y observa cómo regresa. Lanza la siguiente con rapidez. Tras expulsar la última, las nubes decorativas deben entrar desde las esquinas y cubrir la escena por sí solas.

### Window · vidrio, temblores y parpadeos

En **Canvas → Background**, conserva este orden de hijos en la jerarquía de Unity: `Character`, `Glass`, `WindowFrame`. El vidrio recibe el arrastre y el marco se dibuja encima. [Escena Window](Assets/Scenes/Window.unity)

| Qué quieres cambiar | Ajuste del Inspector |
| --- | --- |
| Grosor del trazo y porcentaje de limpieza | **Glass → Window Scratch Surface → Brush Radius / Reveal At**. Los valores actuales son `42` y `1` (100 %). En **Image**, el vidrio usa `MAT_FoggedGlass` con **Raycast Target** activo. En **WindowFrame → Image**, deja **Raycast Target** desactivado. |
| Sustos mientras se raspa | **Canvas → Window Disturbances → Min Interval / Max Interval** establece la pausa aleatoria (1–3 s). **Blink Duration** regula el tiempo a oscuras de un parpadeo breve (0,15 s). El movimiento normal se ajusta en **Background → Screen Shake → Duration / Intensity**. |
| Temblor y parpadeos del final | En **Canvas → Window Disturbances → Final Sequence**, **Final Shake Duration / Intensity** controla el temblor creciente (3 s, intensidad 45). **Final Blink Count / Gap** controla el número de parpadeos y la pausa visible entre ellos (2 y 0,28 s). **Final Blackout Duration / Final Fade Duration** controla el último apagón y cuánto tarda en reaparecer el personaje (0,8 s y 0,7 s). |

**Si el final no se activa**, revisa **Glass → Window Scratch Surface → On Revealed**. Debe apuntar al **Canvas** y llamar a **WindowDisturbances.PlayFinale()**. En ese componente, **Shake** debe apuntar a `Background` y **Black Background** a la imagen negra de pantalla completa. Para probarlo, limpia también las esquinas, suelta el vidrio y espera a que vuelva la imagen.

### Timeline · años, pistas e idioma

- **Editar una carta.** Abre un asset de la carpeta **Cards**. Escribe el contenido en inglés en **Title / Description** y la traducción en **Spanish Title / Spanish Description**. **Spanish Hint / English Hint** contiene la pista que se muestra al seleccionar esa carta y que orienta hacia la siguiente. Marca **Is Final Memory** en la última para mostrar «Recuerdo final». El tono café de las pistas (`#72533D`) está en `TimelinePreviewUI`. [Cartas](Assets/ScriptableObjects/Minigames/Timeline/Cards) · [Vista previa](Assets/Scripts/Minigames/Timeline/Presentation/TimelinePreviewUI.cs)
- **Editar la cronología.** **Historical Year** es el año y **Chronological Order** indica la posición correcta. Las tres cartas de 1816 llevan posiciones distintas. Los rótulos de los años están visibles desde el inicio en las casillas de la escena. Si cambias una fecha, revisa también el texto de su casilla. [Colección de Mary Shelley](Assets/ScriptableObjects/Minigames/Timeline/Collection/MaryShelleyTimelineCollection.asset)
- **Probar.** En **Perfil → Cambiar idioma**, selecciona inglés, abre `Timeline` y pulsa una carta. Comprueba el evento y «Hint for the next card». Vuelve a español y comprueba «Pista para la siguiente carta».

### Menús, tipografías y pantalla de carga

- **Idioma.** Los menús y `Timeline` comparten la preferencia guardada por `GameLanguage`. Para traducir un rótulo nuevo de menú, añade su texto español y su traducción al diccionario de `MenuLocalization` y coloca el componente en el Canvas del menú. [Localización de menús](Assets/Scripts/Presentation/MenuLocalization.cs)
- **Fuentes.** En **Perfil → Cambiar tipografía**, la opción de fuentes predeterminadas aplica **Mercy Christole** a los títulos marcados con `TypographyTitle` y **Avigea** al texto de cuerpo. Para cambiar la pareja, edita **Default Title Font / Default Body Font** en el asset compartido. [Configuración tipográfica](Assets/Resources/GameTypography.asset)
- **Loading.** En **Canvas → Loading Screen Animation**, **Frames** contiene los cuatro sprites `MShelly-KF-1` a `MShelly-KF-4` en ese orden. **Seconds Per Frame** cambia la velocidad del personaje (0,4 s) y **Seconds Per Dot** cambia la de los puntos (0,2 s). Abre la escena directamente en Play para ver varios ciclos de `Cargando.` a `Cargando...`, o de `Loading.` a `Loading...` en inglés. En una transición breve puede verse solo parte del ciclo. [Escena Loading](Assets/Scenes/Menus/Loading.unity)

## Cómo usar la mano de Víctor en una escena nueva

La mano se carga automáticamente en las escenas de contenido con un `EventSystem` activo. En una escena nueva con interfaz, comprueba que el `Canvas` tenga **Graphic Raycaster** y que el `EventSystem` use **Input System UI Input Module**. El prefab del cursor se comparte entre escenas. Durante `Bootstrap` y `Loading` se oculta.

- **Con mouse:** la mano abierta (`hands2`) sigue al puntero por toda la vista de juego, incluido el fondo. Al presionar el botón izquierdo aparece la mano cerrada (`hands1`) y al soltarlo vuelve la abierta.
- **Con pantalla táctil:** la mano cerrada aparece en el punto de contacto, acompaña al dedo si se arrastra y desaparece al levantarlo. Para probarlo en móvil, toca también un espacio vacío.
- **Objetos bloqueados:** el cursor indica el gesto del jugador. El botón o el script del objeto sigue decidiendo cuándo acepta la interacción.

Para cambiar el aspecto en todo el juego, selecciona el prefab **VictorHandCursor** en Project. En el Inspector, **Hover Hand** corresponde a `victorFrankenstein-personaje-hands2.png`, **Pressed Hand** a `victorFrankenstein-personaje-hands1.png` y **Height Pixels** controla la altura de ambas manos (168 en el prefab actual). Puedes mover o renombrar el prefab desde la ventana Project de Unity. El recurso DesktopCursorSettings guarda la referencia al prefab y se carga desde Resources. [Prefab del cursor](Assets/Assets/prefabs/VictorHandCursor.prefab) · [Configuración del cursor](Assets/Scripts/Presentation/Effects/Resources/DesktopCursorSettings.asset)
