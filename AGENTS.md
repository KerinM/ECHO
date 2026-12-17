# ECHO: El Santuario del Tiempo (Unity 6000.6.2f1, URP)

Videojuego 3D de exploración en tercera persona. Proyecto universitario de Computación Gráfica.
Responde en español. Los identificadores de código van en inglés.
Objetivo actual: ampliar el prototipo con los desafíos aprobados por el usuario y conservar los pendientes de pulido.

## Reglas inviolables
- Una sola escena: Assets/Scenes/SantuarioPrincipal.unity. No crear otras.
- Un solo personaje (objeto Player con PlayerController). No crear otro controlador.
- Input System nuevo (UnityEngine.InputSystem). No usar UnityEngine.Input clásico. Sin Cinemachine.
- URP: shader "Universal Render Pipeline/Lit". Nunca Standard.
- Sin multijugador, inventario, guardado ni paquetes nuevos sin pedir permiso.
- El 2026-11-28 el usuario autorizó ejecutar obstáculos, salto con Espacio, vida y estamina,
  combate cuerpo a cuerpo con clic izquierdo y dos guardianes con persecución y ataques sencillos.
  Vida 100, regeneración automática tras 2 s sin daño (actualización autorizada posteriormente), con bonificación junto al núcleo; correr, saltar y atacar consumen estamina, que se regenera
  al descansar. Derrota: reaparecer al inicio de la región conservando fragmentos. Fragmento 1 con
  obstáculos y fragmentos 2/3 bloqueados hasta derrotar a su guardián. Esta autorización permite
  esa IA limitada y modificar el comportamiento necesario de las APIs, conservando sus firmas y usos.
  Se puede avanzar en esta ampliación mientras siguen abiertas las pruebas finales del pulido.
  No añadir otras mecánicas ni paquetes nuevos por iniciativa propia.
- NO editar a mano archivos .unity ni .prefab (YAML). NO tocar Library/, Temp/, Logs/,
  UserSettings/ ni ProjectSettings/ sin permiso. NO borrar ni editar archivos .meta.
  Para mover o borrar assets, usar AssetDatabase desde un script de Editor.
- NO ejecutes git commit, push, reset ni checkout, ni borres archivos con comandos de shell:
  lo hace el usuario.
- Comunica un plan corto y continúa sin esperar aprobación. El usuario autoriza el trabajo autónomo
  dentro del alcance de pulido y cierre, incluidos los bloques marcados HUMANO y sus descargas de
  recursos. No solicites confirmaciones rutinarias ni aprobación por cada bloque o archivo.
  Pide intervención solo si falta un acceso o dato imprescindible, existe un bloqueo real o una
  acción requiere autorización fuera de este alcance. Las demás restricciones siguen vigentes.
- Namespaces Echo.*; el nombre del archivo debe coincidir con el de la clase.
- Referencias por [SerializeField] con comprobaciones y Debug.LogError claros.
  Sin FindObjectOfType en Update. Eventos para comunicar sistemas.
- Solo añadir a las APIs existentes (eventos, métodos); no renombrar ni cambiar comportamiento.
- Respuestas concisas: no releas el proyecto entero ni reescribas archivos completos para cambios
  pequeños (los créditos de uso son limitados).

## Estructura real (carpetas directamente bajo Assets/; NO existe Assets/_Project)
Scenes, Scripts (Player, Camera, Environment, Portals, Interactions, Mission, UI, Editor),
Materials, Prefabs, Models (Kenney_NatureKit, Kenney_CastleKit, Player), Animations,
Textures, Audio, VFX. Documentos en docs/ (raíz del repositorio).
Los scripts de Editor van en Assets/Scripts/Editor (namespace Echo.EditorTools).

## Scripts existentes (no cambiar su API sin actualizar todos los usos)
- Echo.Player.PlayerController: SetControlEnabled(bool), Teleport(Vector3, Quaternion)
- Echo.Player.PlayerAnimator: lee el CharacterController y alimenta el Animator del modelo
  (parámetros Speed float, Grounded bool, Interact trigger, Victory trigger). PlayInteract(), PlayVictory().
- Echo.CameraSystem.ThirdPersonCamera: SnapTo(float yaw), SetInputEnabled(bool)
- Echo.World.TimeOfDayController: NightFactor, SetTimeOfDay(float); DayPhase con niebla.
  Teclas de prueba: 1-4 (hora), F (acelerar), P (pausa).
- Echo.World.CrystalNightGlow: brillo de cristales según NightFactor
- Echo.Interactions: Interactable (abstracta), InteractionController (capa "Interactable")
- Echo.Portals: PortalController, PortalTraveler
- Echo.Mission: MissionManager (eventos FragmentCollected, StageChanged, MissionCompleted),
  EnergyFragment, AncestralCore, VictoryController
- Echo.UI: ScreenFader, InteractionPromptUI, GameUIController, IntroPanelUI
- ForestScatter: ayudante de dispersión usado por BuildRegionA/B (revisar su ubicación y namespace).

## Herramientas de Editor existentes (menú Tools/ECHO/...)
Build Region A, Build Region B, Setup Crystal Glow, Setup Region B Volume, Optimize Static,
Build Windows, Setup Fragment Pickup VFX, Setup Portal VFX, Setup Player Character.
- Antes de crear una herramienta nueva, comprueba que no exista ya una equivalente.
- Build Region A y Build Region B VACÍAN y regeneran sus contenedores (Decor_*, Path_*, Lanterns_*,
  Cliffs_*, etc.). No volver a ejecutarlos sin acordarlo con el usuario: borrarían ajustes manuales
  y podrían deshacer el pulido posterior.
- Toda herramienta nueva: idempotente (recrear su contenedor por nombre, sin duplicar), con Undo,
  marcando la escena como modificada, SIN guardarla.

## Mundo
- Región A centro (0,0,0); Región B centro (200,0,0). Cada suelo mide 80x80 m.
- Los hijos usan posición LOCAL: local = mundo - posición del padre.
- Posiciones actuales tras redistribución autorizada: PlayerSpawn (-2,0.1,-29); Portal_A (27,0,24); llegada A (27,0.1,18);
  Fragment_1 (-19,0,15); AncestralCore (0,0,30); Portal_B (173,0,-21); llegada B (173,0.1,-27);
  Fragment_2 (220,1,17); Fragment_3 (190,2.5,32) sobre la plataforma de las escaleras
  (local de la región B: (-10,2.5,32)). Verificar en la escena.
- Mantén libre un radio de 3 m alrededor de esos puntos.
- Capa "Interactable" para zonas de interacción. Tag "Player" en el jugador.
- Muros de acantilado (Cliffs_A/B) de 84x14x4 en los bordes de cada región; actúan como colliders.
- Región A: verde cálida y luminosa (santuario del amanecer). Región B: violeta y nocturna
  (ruinas del crepúsculo), con un Volume local de post-procesado.

## Personaje
Mixamo, Humanoid. PlayerModel (prefab) hijo de Player, con Animator y AC_Player (Assets/Animations).
Hay clips Idle, Walk y Run. Aún NO existen los clips Interact ni Victory (los descarga una persona).
PlayerAnimator solo lee el estado: no mueve al personaje. Apply Root Motion desactivado.

## Criterios de aceptación del enunciado (no deben romperse)
- Un único personaje controlable al ejecutar. Camina y corre (W A S D, Shift); cámara con ratón;
  E interactúa; Esc libera el cursor.
- Cielo e iluminación cambian gradualmente con el tiempo (ciclo de 120 a 180 s, configurable,
  con forma de probarlo rápido).
- Dos regiones en la misma escena, conectadas por dos portales (ida y vuelta) sin bucles de activación.
- Tres fragmentos recogibles una sola vez; contador 0/3 a 3/3.
- El núcleo solo se activa con los tres fragmentos; misión termina con el panel "Santuario restaurado".
- Interfaz: título, instrucciones, contador, mensajes contextuales, estado de misión, victoria, reinicio.
- Sin errores de compilación ni referencias sin asignar. Funciona en una compilación para Windows.
- No se carga otra escena para completar la misión.
- Rendimiento estable en un computador de gama media.

## Cómo trabajar
- Haz cambios pequeños, un tema a la vez, y lista los archivos que tocaste.
- Los modelos de Kenney se buscan con AssetDatabase.FindAssets. Nunca supongas nombres:
  consulta docs/ModelCatalog.md.
- Puedes ejecutar Unity y operar su interfaz cuando las herramientas y el acceso disponibles lo
  permitan, sin pedir aprobación adicional. Si no hay acceso, indica el bloqueo concreto.
  Solo afirma funcionamiento o mediciones cuando exista evidencia de pruebas realizadas.
  Termina cada tarea con "Qué verificar en Unity" (pasos concretos) y "Errores probables".
- Efectos de partículas moderados y pocas luces dinámicas. Los objetos decorativos fijos van con
  Batching Static; no marcar como estático lo que se mueve o cambia de material.

## Colaboración (dos personas)
- Solo una persona modifica la escena a la vez (SantuarioPrincipal.unity no se fusiona bien en Git).
- Rama de trabajo "pulido"; la etiqueta v1-jugable marca la última versión estable jugable.
- git pull antes de abrir Unity y un commit por bloque verificado (lo hace el usuario).

## Lecciones aprendidas (errores que ya ocurrieron)
- Las posiciones locales confundieron varias veces: objetos que quedaron flotando en el vacío.
- Hubo dos VictoryController en el mismo objeto; revisar duplicados de componentes.
- Los prefabs no guardan referencias a objetos de la escena: se asignan en cada instancia.
- Un objeto PlayerController suelto en la raíz creó un segundo "jugador": nunca crear scripts
  sueltos en la Hierarchy.
- El Canvas del fundido (FadeCanvas) se ve enorme en la ventana Scene: es normal.
- El nombre del script y de la clase deben coincidir (hubo un EnergyFragment..cs).
- Los avisos "Identifier uniqueness violation" de los FBX de Kenney son inofensivos.
- Controller.AddLayer no garantiza que la AnimatorStateMachine de la capa nueva quede como sub-asset
  del .controller: el build falla con "Statemachine for layer 'X' is missing". Comprobar con
  AssetDatabase.GetAssetPath y usar AddObjectToAsset; RemoveLayer tampoco borra esa sub-asset
  (limpiar huérfanas con LoadAllAssetsAtPath).
- Si el proyecto muestra "Default Render Pipeline: None" en Graphics, asignar PC_RPAsset ahí.

## Estado (actualizar al terminar cada bloque)
Verificado en Unity por el usuario:
- Mecánicas completas: movimiento, cámara, ciclo de día y noche, portales en ambos sentidos,
  fragmentos, núcleo, victoria, reinicio e interfaz.
- Regiones A y B construidas con Build Region A/B (escala y densidad ajustadas) y Volume de B.
- Personaje Mixamo con Idle, Walk y Run funcionando.
Escrito pero sin verificar en Unity (verificar antes de depender de ello):
- CrystalNightGlow / Setup Crystal Glow, Optimize Static, niebla por fase, Setup Fragment Pickup VFX,
  Setup Portal VFX, Build Windows, ForestScatter, BuildCliffDressing (Bloque 1),
  StarField / AmbientParticles / Setup Ambience (Bloque 3),
  Setup Player Character etapa 2 (Bloque 5: gestos, máscara, PlayerReactions),
  ObjectiveBeacon / Setup Objective Beacon / Setup Credits / reloj F1 (Bloque 7). Si TimeOfDayController no refleja los campos
  de niebla, usar "Restaurar fases por defecto" en su menú contextual.
Pendiente: los bloques 2, 4, 6 y 8 de la fase de pulido y la Fase 8.

Avance técnico del 2026-11-28 (no equivale a pruebas jugables):
- Escritos PlayerFootsteps, AmbientAudio, SfxOnEvents, Setup Audio y Setup Final Visuals.
- Añadidos eventos TravelStarted/TravelCompleted y RestartRequested sin cambiar el flujo existente.
- Setup Final Visuals prepara el Volume global y M_Ground_B usando Rock012 ya existente; no configura SSAO.
- Actualización posterior del mismo día: acceso a Unity recuperado. Diez clips importados desde
  descargas del navegador; Setup Audio ejecutado dos veces y escena guardada desde Unity.
  Un componente de cada sistema de audio y seis AudioSource en la escena guardada, sin referencias
  requeridas vacías. Arranque observado en Play Mode sin errores; un AmbientAudio en DontDestroyOnLoad.
  Pendientes la escucha, prueba de eventos, continuidad al reiniciar, SSAO y mediciones.
- Verificación de compilación fuera del Editor; no constituye build Windows ni prueba de la escena.
- Procedencias en docs/Creditos.md y Assets/Audio/Licenses. Detalles en docs/PulidoPendiente.md.
  Bloques 2, 4, 6 y 8 siguen abiertos. No se ha confirmado una partida completa con este pulido.

# FASE DE PULIDO PARA LA ENTREGA FINAL

## Redistribución y dirección artística - pruebas recuperadas
- Autorizado mover laberinto, portales y componer el mundo para exploración más misteriosa.
- Art Direction Pass aplicado y distribución guardada en SantuarioPrincipal.
  Ver posiciones actuales arriba y docs/DireccionArtistica.md.
- Mapas corregidos y tangentes de 26 mallas persistidos como assets. SanctuaryAmbientFill
  recupera su luz al arrancar si falta la referencia en la escena guardada.
- Proyecto reabierto y probado en Unity: Test Presentation PASS 20 (21:29:05) y
  Run Challenge Smoke Tests PASS 46 (21:29:56). Total: 66 comprobaciones de integración.
- Build Windows x64 completado (21:34:09): 0 errores, 2 advertencias, 178 MB, 117.7 s.
  Ejecutable nuevo abierto y arranque observado con la distribución actual. Advertencias de
  TextMeshPro (pragma obsoleto) y pre-bake en dos MeshCollider. Ayuda H no confirmada manualmente.
- Pendientes: recorrido manual completo, escucha y medición de rendimiento. No afirmar FPS.
## Presentación renovada - 2026-11-28
- Usuario autorizó mejorar recogida, fondo, panel, portales y presentación general teniendo en cuenta GTX 1650.
- Upgrade Presentation conserva colliders y destinos: fondo continuo, portales circulares animados,
  panel alineado, 86 árboles orgánicos y 91 rocas. No ejecutar Build Region A/B para reaplicarlo.
- InteractionStarted inicia el gesto de recogida; PreparationSeconds de EnergyFragment es 0.14 s,
  con cancelación al bloquear interacción y protección frente a pulsaciones repetidas.
- Test Presentation en Unity pasó 14 comprobaciones, incluida pose IK y viajes A/B.
- Regresión posterior: PASS 46 comprobaciones. Build Windows completado y ejecutable renovado abierto.
  Reapertura de ayuda con H pendiente de confirmación manual en el ejecutable.
- Detalles, archivos y mediciones puntuales (sin garantía de FPS): docs/MejoraPresentacion.md.

## Revisión de jugabilidad y arte — 2026-11-28
- Solicitud del usuario: regeneración tras 2 s sin daño, animar ataques de jugador y guardianes,
  suavizar pasos y mejorar visualmente las zonas de obstáculos.
- Polish Gameplay aplicado: PlayerAttackAnimation (IK humanoide), GuardianAttackAnimation,
  pasos suaves, temporizador de regeneración, ruinas en RefinedArt y marcos/pinchos de trampas.
  No se regeneraron regiones ni se cambiaron los colliders de los recorridos.
- Prueba actualizada de integración en Unity: PASS, 46 comprobaciones observadas por el agente.
  Faltan validación manual, valoración de jugadores, escucha y mediciones. No afirmar una nota 9/10.
- Si se reconstruye Setup Challenges, volver a aplicar Polish Gameplay. Si se reconfigura el
  personaje, revisar IK Pass y AvatarMask. Procedimiento y archivos: docs/PulidoJugabilidad.md.
- Build Windows x64 actualizado tras el pulido y ejecutable abierto. Arranque, HUD y piedra clara
  observados; faltan partida manual, escucha y rendimiento. Fondo de acantilados aún fragmentado.

## Ampliación aprobada — estado 2026-11-28
- Implementados y montados salto, PlayerVitals, PlayerRecovery, PlayerCombat, GuardianEnemy,
  InteractionLock, DamageZone, HealingZone y PlayerVitalsUI. Setup Challenges ejecutado dos veces
  y escena guardada desde Unity. No se regeneraron regiones.
- Run Challenge Smoke Tests (Play Mode): PASS, 39 comprobaciones de integración observadas por
  el agente, incluidas derrota/reaparición A y B, sellos, combate, victoria, reinicio y música persistente.
- Esto no equivale a un recorrido manual ni confirma equilibrio, navegación, escucha o rendimiento.
  No completar Resultado real sin confirmación del usuario. Detalles: docs/AmpliacionDesafios.md.
- Build Windows completado y ejecutable abierto: arranque, personaje, contador y HUD observados.
  No se ha completado la misión manualmente en ese ejecutable ni se han medido FPS.
- El pulido posterior sustituyó el ataque Interact por IK humanoide; los guardianes tienen pivotes animados. Sigue pendiente un clip dedicado de salto.
- Setup Challenges reconstruye su contenedor ChallengeExpansion y su arco en ChallengeAttack.
  No volver a ejecutarlo para ajustes manuales sin considerar que reemplaza sus objetos generados.

Cómo se usa: el usuario puede solicitar una auditoría, un bloque o completar el pulido. Lee solo
lo necesario, comunica un plan corto y continúa con la implementación y verificación sin esperar
aprobación. Termina con "Qué verificar en Unity" y "Errores probables".
Los bloques marcados (HUMANO) también están autorizados para el agente cuando disponga de acceso
y herramientas. Esa marca no exige aprobación ni intervención humana por sí sola. Solicita al
usuario únicamente los accesos o pasos que no puedas resolver con las herramientas disponibles.

## Auditoría (solo lectura, antes del Bloque 1)
No modifiques nada. Lista scripts por carpeta (namespace y clase), herramientas de Editor con su
menú y prefabs. Compara con "Scripts existentes", "Herramientas" y "Estado" y señala lo que no
coincida (faltantes, nombres distintos, tareas dadas por hechas que no lo parecen). Resumen corto.

## Bloque 0 (HUMANO) — Seguridad
Borrar Test_Wall, Test_Step y Test_Tall si siguen en la escena. Compilar con Tools/ECHO/Build Windows,
abrir el .exe y completar la misión. Commit.

## Bloque 1 — Acantilados y escenario lejano
Cliffs_A y Cliffs_B son cubos grises. Herramienta Tools/ECHO/Build Cliff Dressing que, SIN eliminar
los cubos, desactive su MeshRenderer (quedan como colliders) y añada, en contenedores Dressing_A y
Dressing_B, una fila continua de modelos cliff_block* (ver docs/ModelCatalog.md) a lo largo de los
cuatro lados de cada región, muy escalados (aprox. 6 a 10x), con rotación y escala aleatorias
deterministas (semilla fija). Segunda fila apilada hasta unos 16-18 m. En la región B usar
M_StoneDark o un tinte violáceo. Añadir 3 o 4 formaciones tipo montaña detrás de los muros, sin
colliders. Batching Static. No tocar gameplay, portales ni fragmentos. Imprimir conteos.
Verificar: los muros no parecen cajas, no se puede salir de las regiones, FPS estables.

## Bloque 2 (HUMANO) — Ajustes globales de render
En Global Volume: Tonemapping (ACES o Neutral), Bloom (Threshold 1, Intensity 0.6), Color Adjustments
suave. SSAO como Renderer Feature en el renderer URP; medir FPS con y sin él.

## Bloque 3 — Atmósfera viva
1. Verificar que la niebla de TimeOfDayController (ExponentialSquared, densidad máxima 0.02) cambie
   con las fases; corregir solo si falla.
2. StarField (Echo.World) y menú para añadirlo: Particle System de unos 500 puntos en un cascarón
   esférico grande que siga a la cámara; opacidad según NightFactor (invisible de día); que la
   niebla no lo oculte.
3. Partículas ambientales moderadas: luciérnagas en A solo de noche (máx. 80 partículas) y esporas
   violetas flotantes en B (máx. 120), con material URP Particles/Unlit.
Verificar: de día no hay estrellas ni luciérnagas; de noche sí, sin coste notable de FPS.

## Bloque 4 (HUMANO) — Textura del suelo de B
Material PBR de ambientCG (1K-JPG, CC0) en M_Ground_B con Tiling aprox. (20,20) y tinte violeta.

## Bloque 5 — Personaje, etapa 2 (requiere que un HUMANO descargue de Mixamo Interact.fbx y Victory.fbx
##            en Assets/Models/Player/Animations: FBX for Unity, Without Skin, In Place)
1. Importar ambos como Humanoid copiando el Avatar de Character.fbx; Bake Into Pose para el root.
2. En AC_Player: capa "UpperBody" (peso 1, Override) con un AvatarMask humanoide solo de torso, brazos
   y cabeza (sin piernas ni root); estado vacío por defecto y estado Interact (trigger Interact) que
   vuelve al vacío. En la capa base: Any State a Victory con el trigger Victory, sin salida de vuelta.
3. Evento aditivo Interacted (Action<Interactable>) en InteractionController, sin cambiar su comportamiento.
4. Assets/Scripts/Mission/PlayerReactions.cs (namespace Echo.Mission) que escuche
   InteractionController.Interacted y MissionManager.MissionCompleted y llame a PlayInteract() y
   PlayVictory(). Sin referencias circulares entre namespaces ni búsquedas en Update.
Verificar: al recoger o usar un portal hace un gesto sin frenar al caminar; al ganar queda en
pose de victoria mientras aparece el panel.

## Bloque 6 — Audio (un HUMANO descarga y elige 6 a 10 sonidos en Assets/Audio/Music, Ambience, SFX;
##            fuentes: Kenney RPG Audio, Interface Sounds e Impact Sounds, todas CC0)
Sin singletons estáticos.
1. PlayerFootsteps (en Player): pasos con AudioSource según la velocidad real del CharacterController,
   intervalos distintos al caminar y al correr, variación de clip y pitch.
2. SfxOnEvents: sonidos al recoger fragmento, activar núcleo, viajar por portal y ganar. Eventos mínimos
   y aditivos en PortalTraveler (TravelStarted, TravelCompleted).
3. AmbientAudio: música y ambiente en loop a volumen suave; el ambiente puede variar con NightFactor.
4. Sonido de clic en el botón de reinicio.
Herramienta de Editor idempotente. Verificar: pasos al caminar y correr, sin saturar, la música no se
corta al reiniciar.

## Bloque 7 — Baliza, reloj y créditos
1. ObjectiveBeacon: haz de luz vertical emisivo, sin colliders, que se mueve al objetivo según
   MissionManager: etapa 1 sobre Fragment_1; etapa 2 sobre Portal_A si el jugador está en la región A
   (X menor que 100) o sobre el fragmento pendiente más cercano si está en B; etapa 3 sobre Portal_B si
   está en B o sobre el núcleo si está en A. Se oculta al ganar. Sin FindObjectOfType en Update.
2. El indicador de hora (OnGUI) de TimeOfDayController se muestra u oculta con F1 y empieza oculto.
   Las teclas 1-4, F y P siguen activas.
3. Texto de créditos pequeño en el panel de título: Modelos Kenney (CC0), personaje y animaciones
   Mixamo, texturas ambientCG (CC0), audio Kenney (CC0).
Verificar: la baliza siempre indica el siguiente paso, F1 alterna el reloj, los créditos son legibles.

## Bloque 8 — Fase 8 (cierre)
Completar la columna "Resultado real" de docs/PlanDePruebas.md solo con resultados que el usuario
confirme. Compilar con Build Windows y probar el .exe. Medir Stats (FPS, Batches, Triangles) y anotar
solo valores medidos. Cotejar con los criterios de aceptación de este archivo y cerrar la documentación
académica sin afirmar pruebas ni mediciones que no se hayan hecho. Mantener docs/Creditos.md al día.

## Interfaz y controles - 2026-11-30 (aplicado y compilado)
- Usuario autorizó HUD inspirado en GTA VI, iconos propios, mando, suavizar movimiento,
  haces de luz sin ray tracing y texturas; permite esos ajustes conservando APIs.
- PlayerInputReader, SanctuaryHud/Graphic, SanctuaryLightShafts y shader transparente
  Echo/Soft Light Shafts aplicados. Superficies URP/Lit; sin paquetes nuevos.
- Setup Neon Experience prepara HUD, ayuda, movimiento, texturas y haces, con Undo, sin guardar.
- NeonRequestedExecution consumió la solicitud explícita de montaje: preservó escenas con
  cambios pendientes, abrió SantuarioPrincipal y aplicó/guardó desde Unity. Request APPLIED;
  las recargas normales no vuelven a montar. No rearmar la solicitud sin intención de regenerarlo.
- Montaje final guardado a las 15:14:19. Captura real docs/NeonPreview.png revisada: mapa,
  corazón, barras, misión y haces visibles. Se corrigió CanvasRenderer ausente y se probó.
- Pruebas finales: Neon PASS 15 (15:14:33), Presentation PASS 20 (15:14:41), Challenge PASS 46
  (15:15:08). Total 81 comprobaciones; mando virtual, sin verificación de hardware físico ni FPS.
- Build Windows final: 0 errores, 2 advertencias, 180.7 MB, 15.9 s. DLL 15:15:20.
  Advertencias: TextMeshPro pragma obsoleto y pre-bake de dos MeshCollider.
- Acceso visual directo desconectado, resuelto para montaje/pruebas mediante APIs de Editor.
  No se observó arranque del exe ni se completó manualmente la misión de esta versión.
- Detalles, controles y limitaciones: docs/InterfazYControles.md; ejecución: docs/NeonExecution.log.
## Expansión de aventura autorizada - 2026-11-30
- Usuario pidió carrera más rápida, HUD de controles, energía al derrotar enemigos, dificultad,
  arco/flechas recuperables, vistas primera/tercera persona, trepa, vida recogible y barras de enemigos.
  Estas mecánicas y cambios de comportamiento quedan explícitamente autorizados; sin paquetes nuevos.
- SetupAdventure y componentes PlayerBow, SanctuaryArrow, AdventurePickup, PlayerMantle,
  AdventureOptions y GuardianRewards aplicados y guardados mediante flujo solicitado de Editor.
- Carrera configurada 9.5 m/s, caminar 4, consumo 9/s. Shift izquierdo/derecho o LB/L3.
- Dificultad inicial y F2/View; Q/Y arco; LT/clic derecho apuntar; clic/RT/RB disparar;
  V/R3 vista; R/B trepa baja (0.3–1.45 m). Barras sin números en guardianes y tres tipos de recogida.
- Montaje 15:29:34. Neon PASS15, Adventure PASS14, Presentation PASS20, Challenge PASS46:
  95 comprobaciones observadas. Carrera con desplazamiento real y mando virtual, sin hardware físico.
- Falta prueba positiva de trepa y valoración manual de animaciones/mando/rendimiento. Arco geométrico
  y trepa sin clips dedicados. No afirmar réplica exacta de GTA ni acabado profesional terminado.
- Build de esta expansión completado: 0 errores, 2 advertencias, 180.7 MB, 21.2 s; DLL 15:30:42.
  No se observó arranque del exe. docs/ExpansionAventura.md contiene detalles.
## Corrección de mando, arco y trepa - 2026-11-30
- Stick activo tiene prioridad sobre teclado retenido y a fondo solicita carrera automáticamente.
  Sigue habiendo marcha analógica suave y botones LB/L1/L3, con estamina.
- PlayerBow ahora está en espacio de mundo al agarre, cuerda/flecha preparada animadas y ambas
  manos controladas por PlayerAttackAnimation IK. Apuntar se muestrea en Update. Flecha sale
  del arco hacia la mira, no de la cámara detrás del jugador. Retorno a locomoción probado.
- PlayerMantle eleva, avanza y apoya con CharacterController; filtra su propio collider en
  espacio libre, rechaza techo y bordes altos. Brazos acompañan por IK. Trepa positiva comprobada.
- InputTestScope aísla entradas físicas durante simulación y restaura dispositivos y comportamiento
  de foco al salir. NeonRequestedExecution importa antes de aplicar para no probar código anterior.
- Última pasada: montaje 15:47:27; Neon PASS15, Refinement PASS20, Adventure PASS14,
  Presentation PASS20 y Challenge PASS46 (15:48:25). Total final: 115 comprobaciones.
- Refinement incluye subida real a bloque de 1 m, techo, mano desplazada por IK, tensión/liberación,
  cooldown, daño por flecha y muro que bloquea el proyectil. Capturas revisadas BowPoseProof.png
  y MantleProof.png en docs. No afirmar prueba manual de todos los bordes ni clips importados.
- Unity detectó XInputControllerWindows/Xbox Controller; pruebas con mando virtual, sin confirmar
  pulsaciones físicas del usuario. Se conservan logs de intentos fallidos anteriores como historial.
- Build Windows final: 0 errores, 2 advertencias, 180.7 MB, 17.9 s; DLL 15:48:39.
  No se observó el arranque del exe ni se midieron FPS. docs/RevisionControlesArcoTrepa.md.
## Sprint por botón, cámara de arco y munición - 2026-11-30 (preferencia actual)
- Usuario rechazó la carrera automática: stick a fondo camina, mantener LB/L1 o L3 esprinta;
  soltar vuelve a marcha. Teclado Shift. Esta decisión sustituye las secciones previas de auto-sprint.
- Cámara de hombro al apuntar: offset 0.7 m, distancia 3.1 m, FOV 48, sensibilidad al 65%,
  transición suave y comprobación de colisiones lateral/trasera. Primera persona se conserva.
- PlayerBow compensa caída hacia objetivo bajo mira con el proyectil existente; impactos/muro probados.
- BowRelease.wav sintetizado propio: 0.32 s mono 44.1 kHz. BowAudio independiente: una llamada
  PlayOneShot por disparo aceptado, ninguna durante cooldown. Clip y fuente asignados y probados;
  no afirmar escucha o balance perceptivo verificados.
- AmmoPanel inferior derecho muestra FLECHAS disponibles / 40 incluso sin arco equipado.
  Actualización tras disparar comprobada. Captura docs/BowPoseProof.png revisada.
- Montaje 15:59:42. Pruebas finales: Neon 15, Refinement 30, Adventure 14, Presentation 20,
  Challenge 46 (16:00:40): total 125. Incluye caminar/sprint/soltar/L3, cámara, audio, contador,
  trayectoria, trepa, daño, misión y reinicio. Entradas de mando simuladas.
- Build Windows: 0 errores, 2 advertencias, 180.7 MB, 18.5 s; DLL 16:00:55. No se observó
  arranque del exe ni se midieron FPS. Detalles: docs/SprintArcoMunicion.md.